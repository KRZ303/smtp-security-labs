#!/bin/bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
sdk="$root/tools/dotnet"
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_CLI_HOME="$root/artifacts/baseline/cli" DOTNET_CLI_UI_LANGUAGE=en-US
version=10.0.404
digest=1c9a13f625d0c08f08ef5a53597bababe3d2473527e98db2199210940c69dd5fc599a39a4d7c30ebf297ca2334a81b2f64b9bf05ff99585de9af4a5d85215e96
metadata=https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json
evidence="$root/artifacts/baseline"

if [[ "$(uname -s):$(uname -m)" != Darwin:arm64 ]]; then
    echo 'This SDK installer requires macOS on Apple Silicon.' >&2
    exit 1
fi

if [[ -x "$sdk/dotnet" ]] && [[ "$("$sdk/dotnet" --version)" == "$version" ]]; then
    "$sdk/dotnet" --info
    exit 0
fi

if [[ -e "$sdk" ]]; then
    echo "Expected an empty installation path at $sdk." >&2
    exit 1
fi

mkdir -p "$evidence" "$root/tools"
working="$(mktemp -d "$root/tools/dotnet-install.XXXXXX")"
trap 'rm -rf "$working"' EXIT

curl --fail --silent --show-error --max-time 60 "$metadata" -o "$working/releases.json"
jq -e --arg version "$version" --arg digest "$digest" '
    .releases[]
    | select(.sdk.version == $version)
    | .sdk.files[]
    | select(.rid == "osx-arm64" and .name == "dotnet-sdk-osx-arm64.tar.gz" and .hash == $digest)
' "$working/releases.json" > "$evidence/dotnet-sdk-release.json"
url="$(jq -er .url "$evidence/dotnet-sdk-release.json")"

curl --fail --silent --show-error --max-time 900 "$url" -o "$working/sdk.tar.gz"
(
    cd "$working"
    printf '%s  sdk.tar.gz\n' "$digest" | shasum -a 512 -c
)

mkdir "$working/sdk"
tar -xzf "$working/sdk.tar.gz" -C "$working/sdk"
mv "$working/sdk" "$sdk"
"$sdk/dotnet" --info
