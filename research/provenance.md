# Release provenance and supply chain

## Assessment target

The latest stable release on 2026-12-07 was **Nager.SmtpServerCore 12.2.0**. NuGet published it at **2026-06-19 12:33:05.53 UTC**. The lightweight Git tag `v12.2.0` and the package's repository metadata identify commit `9b7e63fb69bc37ae340a980b02256a451b981e7a`. GitHub marks that commit unsigned. The local checkout was detached and clean. [NuGet versions](../artifacts/published/provenance/nuget-versions.json), [NuGet catalog](../artifacts/published/provenance/nuget-catalog-entry.json), [package manifest](../artifacts/published/provenance/package.nuspec), [GitHub release](https://github.com/nager/Nager.SmtpServerCore/releases/tag/v12.2.0), [GitHub commit verification](../artifacts/published/provenance/github-release-commit.json).

| Property | Verified value |
|---|---|
| Download | `nager.smtpservercore.12.2.0.nupkg`, 144,895 bytes |
| Archive SHA-256 | `ad7c7a8ba7f46f4d6e24c5582c5ee23d5c04385cc27a9cfd22f0a940d0e84468` |
| Archive SHA-512 | `71f62ff4d997c9ab4822dd95ef183d9b84dc0d6166eb914efc352b04e7651ccdbbd6f35b635208bd8abb3685fc2554f5ae768d455187633b5db47ce2e7d3033b` |
| NuGet package content hash | `HJH+PW7VSXXN56J/2zHdO+fQaH7uTtvFakUBA3ZyeWzvel1tda5AEcyIuciQeRcKKnoYVoVePGLvL7ziOQa8uw==` |
| NuGet signature | Valid NuGet.org repository signature and timestamp. Owner `nager`. |
| Signer certificate SHA-256 | `1F4B311D9ACC115C8DC8018B5A49E00FCE6DA8E2855F9F014CA6F34570BC482D` |
| License | MIT, with copyright notices for cosullivan and nager.at. |
| Shipped frameworks | `net10.0` and `netstandard2.1` |
| Shipped package dependencies | `net10.0` has an empty dependency group. `netstandard2.1` declares `System.IO.Pipelines` >= 10.0.8. |

The independent archive SHA-512 matched the NuGet catalog's Base64 value. The .NET SDK 10.0.404 verified the repository signature against the expected certificate fingerprint. NuGet reported a primary repository signature. An author signature and a signed build attestation would establish different claims. The package version requires license acceptance. The .NET 10 asset uses the platform implementation of `System.IO.Pipelines` and still depends on runtime servicing. [Archive SHA-256](../artifacts/published/provenance/package.sha256), [archive SHA-512](../artifacts/published/provenance/package.sha512), [signature log](../artifacts/published/provenance/nuget-verify.log), [package contents](../artifacts/published/provenance/package-contents.txt), [NuGet package](https://www.nuget.org/packages/Nager.SmtpServerCore/12.2.0), [Microsoft signature documentation](https://learn.microsoft.com/en-us/nuget/reference/signed-packages-reference).

## Source-to-package correspondence

GitHub logged successful restore, build, tests, pack, NuGet login and push for release workflow run `27825884751`, attempt 1. The tag-push run started at 12:32:23 UTC. The push ended at 12:33:05 UTC on the publication date. The exact commit and timing agree with the signed package metadata and NuGet catalog. The run lists zero downloadable artifacts. The public GitHub attestation query for the package digest returned HTTP 404. The workflow contains no attestation step. [Release run](https://github.com/nager/Nager.SmtpServerCore/actions/runs/27825884751/attempts/1), [job metadata](../artifacts/published/provenance/github-release-jobs-attempt1.json), [run artifacts](../artifacts/published/provenance/github-release-artifacts.json), [attestation query](../artifacts/published/provenance/github-package-attestation.txt), [release workflow](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/.github/workflows/build-release.yml).

A Release build from a clean Git archive produced byte-identical package manifests, licenses and XML documentation. A metadata reader compared 764 method definitions per framework. All method names and signature bytes matched. All 685 method bodies per framework also matched by SHA-256, including their exception sections. The reader did not load or execute either assembly. [Rebuild log](../artifacts/published/provenance/rebuild-build.log), [file comparisons](../artifacts/published/provenance/rebuild-package-file-hashes.tsv), [rebuilt manifest](../artifacts/published/provenance/rebuild-package.nuspec), [method comparison](../artifacts/published/provenance/rebuild-method-comparison.log), [comparison source](../scripts/provenance-methods.cs).

Both shipped assemblies had different whole-file SHA-256 values from the rebuild. The publishing job used Ubuntu. Its exact SDK build and full build inputs remain unverified. Method records cover a subset of assembly metadata and binary content. Exact binary equivalence remains unverified. [File comparisons](../artifacts/published/provenance/rebuild-package-file-hashes.tsv), [release run](https://github.com/nager/Nager.SmtpServerCore/actions/runs/27825884751/attempts/1).

## Fork and maintenance

GitHub records `cosullivan/SmtpServer` as both the parent and source repository. Original `master` was at `31c12a63ff98fd84707a331483f4901bf0f8202b` at collection time. That commit is an ancestor of the pinned release. The release contains 27 commits beyond it. The fork uses a distinct package ID and namespaces. Advisory applicability requires review of shared code and subsequent changes. [Fork metadata](../artifacts/published/provenance/github-repository.json), [upstream metadata](../artifacts/published/provenance/github-upstream.json), [pinned README](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/README.md).

GitHub lists three releases, all published by `tinohager` between June 10 and June 19, 2026. All 53 commits beyond the ancestor through the observed fork default branch have Tino Hager as author. The repository is active. Its latest default-branch commit was dated 2026-10-27. The current release cadence leaves unreleased fixes outside the supported package. The repository's GitHub security page reports no policy. GitHub lists `main` as unprotected and reports no applicable branch rules. The tag-protection and publishing-account administration settings remain unverified. [Release history](../artifacts/published/provenance/github-releases.json), [security policy](https://github.com/nager/Nager.SmtpServerCore/security/policy), [main branch protection](../artifacts/published/provenance/github-main-branch.json), [main branch rules](../artifacts/published/provenance/github-main-rules.json).

## Default branch changes

Observed `origin/main` was `f62c2ab686a8b0caf4fa0913502ae12ac37fba08`, 26 commits ahead of the pinned release. The development branch was reviewed for relevant changes. The primary assessment remains on the release. [Commit list](../artifacts/published/provenance/main-commits.txt), [diff statistics](../artifacts/published/provenance/main-diffstat.txt).

| Unreleased commit | Security relevance |
|---|---|
| [`81d4594`](https://github.com/nager/Nager.SmtpServerCore/commit/81d45944149da94dc475b75c5ac5d4c10efd867e) | Corrects the configured recipient cap by rejecting the first recipient past the limit. |
| [`9a334e5`](https://github.com/nager/Nager.SmtpServerCore/commit/9a334e527feecbe3f818cb47679bb7ecd2295934) | Propagates typed DATA errors to the session handler. Adds tests for error handling. |
| [`865637c`](https://github.com/nager/Nager.SmtpServerCore/commit/865637c12eacfa3c906c4a50e895f0e17b66cf82) | Changes cancellation and cleanup for sessions waiting for a concurrency slot. A separate connection admission limit remains an integration concern. |
| [`365753e`](https://github.com/nager/Nager.SmtpServerCore/commit/365753e0af3ab587347ec4bd735dd7a372dce0b4) | Adds a configurable line limit, with an 8,192-byte default and AUTH integration. |
| [`f62c2ab`](https://github.com/nager/Nager.SmtpServerCore/commit/f62c2ab686a8b0caf4fa0913502ae12ac37fba08) | Sets a strict default message limit of 25 MiB. Changes the builder's default handling and adds coverage for limit enforcement. |
| [`fa3ab45`](https://github.com/nager/Nager.SmtpServerCore/commit/fa3ab45e5916090538f319d32e1b5655d4036a11) | Advances the `System.IO.Pipelines` package reference to 10.0.14. Audit applicability depends on the selected runtime and framework asset. |

## Build and publishing controls

- The release workflow triggers on version-shaped Git tags. It constructs the package version from the tag and invokes tests before publication. Separate CI runs on changes to source or workflow paths. [Release workflow](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/.github/workflows/build-release.yml), [CI workflow](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/.github/workflows/build.yml).
- The release job requests OpenID Connect (OIDC) token issuance. `NuGet/login@v1` exchanges it for temporary publish credentials. CI requests read access to contents. The publishing job's OIDC permission spans the entire job. Splitting build from publish would reduce the number of steps with publish identity access. [Release workflow](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/.github/workflows/build-release.yml), [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing).
- All six action references use mutable major tags. Ubuntu and SDK selection also float. The release has no tracked NuGet lockfile or dependency update tool configuration. Pin actions to full commit hashes. Use a fixed SDK and locked dependencies when publishing production artifacts. [Pinned dependency diagnostics](../artifacts/published/provenance/scorecard-release.json), [GitHub secure workflow guidance](https://docs.github.com/en/actions/reference/security/secure-use#using-third-party-actions).
- The MIT license permits commercial use, modification and distribution subject to preservation of notices. The package and source license files match. The local Scorecard binary uses Apache-2.0. Its license permits enterprise use and includes conditions for redistribution. [Target license](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/LICENSE), [Scorecard license](https://github.com/ossf/scorecard/blob/v5.7.0/LICENSE).

## OpenSSF Scorecard

Open Source Security Foundation (OpenSSF) Scorecard v5.7.0, commit `d7552fb3cdc05e9f6426177d3328887304fce554`, ran natively on macOS ARM64. The official asset SHA-256 matched its release digest. Local mode checked the pinned checkout and reported **5.8/10 across 11 checks**. Scorecard reports an unknown commit for a local path. The script checked the clean checkout and full commit before running it. The unauthenticated remote attempt entered a one-hour GitHub rate-limit delay and was stopped. The public Scorecard result endpoint returned HTTP 404. [Scorecard release](https://github.com/ossf/scorecard/releases/tag/v5.7.0), [local JSON](../artifacts/published/provenance/scorecard-release.json), [tool version](../artifacts/published/provenance/scorecard-version.txt), [remote attempt](../artifacts/published/provenance/scorecard-remote.log).

| Results | Assessment |
|---|---|
| 10 for binary artifacts, dangerous workflows and packaging | Consistent with the reviewed files and build workflow. |
| 0 for dependency updates, pinning, fuzzing, static analysis and security policy | Repository controls absent or weak in the checked snapshot. The assessment's own tests and scans are separate. |
| 9 for license | Local detection failed to identify the MIT text. The source and package retained the notice, and GitHub's license API identified MIT. |
| 9 for token permissions | The diagnostic flags missing top-level declarations. Existing jobs declare permissions. The OIDC job-wide exposure is a separate manual observation. |
| 10 for vulnerabilities | The local run reported zero known issues. Use the independent package advisory and dependency audit for version-specific applicability. |

Remote checks for branch protection, code review, release signatures and maintenance did not run through Scorecard. Public GitHub API evidence covers observed branch and release metadata. The Scorecard result measures supply-chain practices and supports no conclusion about SMTP runtime safety. [Scorecard check definitions](https://github.com/ossf/scorecard/blob/v5.7.0/docs/checks.md).

## Reproduction

From the project root, run `scripts/provenance.sh` after installing the local .NET SDK. The script checks the pinned tag and clean checkout. It downloads the package, checks archive hashes and verifies the signature. It rebuilds from a Git archive, compares package contents and runs local Scorecard on macOS ARM64. It writes results under `artifacts/provenance/`. The reproduction script disables automatic generation of a localhost development identity. [Provenance script](../scripts/provenance.sh).
