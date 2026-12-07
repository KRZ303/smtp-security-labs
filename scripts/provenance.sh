#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."
repo=repos/Nager.SmtpServerCore
output=artifacts/provenance
dotnet="${DOTNET_BIN:-$PWD/tools/dotnet/dotnet}"
package="$output/nager.smtpservercore.12.2.0.nupkg"
release_commit=9b7e63fb69bc37ae340a980b02256a451b981e7a
development_commit=f62c2ab686a8b0caf4fa0913502ae12ac37fba08
package_sha256=ad7c7a8ba7f46f4d6e24c5582c5ee23d5c04385cc27a9cfd22f0a940d0e84468
signer_sha256=1F4B311D9ACC115C8DC8018B5A49E00FCE6DA8E2855F9F014CA6F34570BC482D
nuget=https://api.nuget.org/v3-flatcontainer/nager.smtpservercore
github=https://api.github.com/repos/nager/Nager.SmtpServerCore
scorecard_archive=scorecard_5.7.0_darwin_arm64.tar.gz
scorecard_sha256=5b9d68508787a16edadabc9559743d0ef8388b730dbccaaf3052788947050202

test "$(git -C "$repo" rev-parse HEAD)" = "$release_commit"
test "$(git -C "$repo" rev-parse 'refs/tags/v12.2.0^{commit}')" = "$release_commit"
test -z "$(git -C "$repo" status --porcelain --untracked-files=all)"
git -C "$repo" cat-file -e "$development_commit^{commit}"
mkdir -p "$output"
export DOTNET_CLI_HOME="$PWD/$output/dotnet-home"
export DOTNET_CLI_UI_LANGUAGE=en-US
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false

fetch() {
    curl --fail --silent --show-error --location --max-time 120 "$1" --output "$2"
}

fetch "$nuget/index.json" "$output/nuget-versions.json"
fetch "$nuget/12.2.0/nager.smtpservercore.12.2.0.nupkg" "$package"
printf '%s  %s\n' "$package_sha256" "$package" | shasum -a 256 -c
shasum -a 256 "$package" > "$output/package.sha256"
shasum -a 512 "$package" > "$output/package.sha512"
unzip -l "$package" > "$output/package-contents.txt"
unzip -p "$package" Nager.SmtpServerCore.nuspec > "$output/package.nuspec"
fetch "https://api.nuget.org/v3/registration5-semver1/nager.smtpservercore/12.2.0.json" "$output/nuget-registration-item.json"
fetch "$(jq -er .catalogEntry "$output/nuget-registration-item.json")" "$output/nuget-catalog-entry.json"
package_catalog_hash="$(openssl dgst -sha512 -binary "$package" | openssl base64 -A)"
test "$package_catalog_hash" = "$(jq -er .packageHash "$output/nuget-catalog-entry.json")"

"$dotnet" nuget verify --certificate-fingerprint "$signer_sha256" --verbosity normal "$package" \
    > "$output/nuget-verify.log" 2>&1

fetch "$github" "$output/github-repository.json"
fetch "$github/releases" "$output/github-releases.json"
fetch "$github/commits/$release_commit" "$output/github-release-commit.json"
fetch "$github/branches/main" "$output/github-main-branch.json"
fetch "$github/rules/branches/main" "$output/github-main-rules.json"
fetch "$github/actions/workflows/build-release.yml/runs?head_sha=$release_commit&per_page=20" "$output/github-release-runs.json"
fetch "$github/actions/runs/27825884751/attempts/1/jobs" "$output/github-release-jobs-attempt1.json"
fetch "$github/actions/runs/27825884751/artifacts" "$output/github-release-artifacts.json"
fetch "https://api.github.com/repos/cosullivan/SmtpServer" "$output/github-upstream.json"
git -C "$repo" log --format='%H %as %s' --reverse "$release_commit..$development_commit" > "$output/main-commits.txt"
git -C "$repo" diff --stat "$release_commit...$development_commit" > "$output/main-diffstat.txt"
git -C "$repo" diff --name-status "$release_commit...$development_commit" > "$output/main-files.txt"

rebuild_source="$(mktemp -d "$PWD/$output/rebuild-source.XXXXXXXX")"
git -C "$repo" archive "$release_commit" | tar -xf - -C "$rebuild_source"
rebuild_project="$rebuild_source/src/Nager.SmtpServerCore"
rebuilt_package="$rebuild_project/bin/Release/Nager.SmtpServerCore.12.2.0.nupkg"
export NUGET_PACKAGES="$PWD/$output/rebuild/nuget"
"$dotnet" build "$rebuild_project/Nager.SmtpServerCore.csproj" --configuration Release -p:RestoreConfigFile="$PWD/tools/NuGet.Config" \
    -p:Version=12.2.0 -p:SourceRevisionId="$release_commit" -p:NuGetAuditMode=all \
    > "$output/rebuild-build.log" 2>&1
unzip -p "$rebuilt_package" Nager.SmtpServerCore.nuspec > "$output/rebuild-package.nuspec"
diff -u "$output/package.nuspec" "$output/rebuild-package.nuspec" > "$output/rebuild-nuspec.diff" || test "$?" -eq 1

for member in LICENSE lib/{net10.0,netstandard2.1}/Nager.SmtpServerCore.{xml,dll}; do
    shipped_hash="$(unzip -p "$package" "$member" | shasum -a 256 | cut -d ' ' -f1)"
    rebuilt_hash="$(unzip -p "$rebuilt_package" "$member" | shasum -a 256 | cut -d ' ' -f1)"
    printf '%s\t%s\t%s\n' "$member" "$shipped_hash" "$rebuilt_hash"
done > "$output/rebuild-package-file-hashes.tsv"
"$dotnet" run --file scripts/provenance-methods.cs -- "$PWD/$package" "$rebuilt_package" \
    > "$output/rebuild-method-comparison.log" 2>&1

if [[ "$(uname -sm)" != 'Darwin arm64' ]]; then
    printf '%s\n' 'The Scorecard binary in this script requires Darwin arm64.'
    exit 1
fi

fetch "https://github.com/ossf/scorecard/releases/download/v5.7.0/$scorecard_archive" "$output/$scorecard_archive"
printf '%s  %s\n' "$scorecard_sha256" "$output/$scorecard_archive" | shasum -a 256 -c
mkdir -p "$output/scorecard"
tar -xzf "$output/$scorecard_archive" -C "$output/scorecard"
scorecard="$output/scorecard/scorecard"
"$scorecard" version > "$output/scorecard-version.txt"
"$scorecard" --help > "$output/scorecard-help.txt"
env -u GH_TOKEN -u GITHUB_TOKEN -u GH_AUTH_TOKEN -u GITHUB_AUTH_TOKEN \
    "$scorecard" --local="$repo" --format=json --show-details --output="$output/scorecard-release.json" \
    > "$output/scorecard-release.log" 2>&1
