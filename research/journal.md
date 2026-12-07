# Execution journal

Dates use UTC on 2026-12-07. Small source files reproduce checks. The linked evidence was prepared for publication. Reruns write fresh results to the local artifacts directory.

| Time | Phase | Checkpoint |
|---|---|---|
| 07:02 | Setup | Initialized the empty workspace as a local Git repository. Cloned both public repositories. |
| 07:03 | Pin | NuGet lists 12.2.0 as stable. Checked out v12.2.0 at 9b7e63fb69bc37ae340a980b02256a451b981e7a. Pinned ARTEX at 388b1a38c17750215baae8286a6851474b25d116. |
| 07:04 | Tooling | Installed the official SHA-512-verified macOS ARM64 SDK locally. Prepared a separate consumer lab. |
| 07:05 | Review | Independent source reviewers examined deployment defaults. The provenance review matched registry metadata to the release. |
| 07:06 | Scope checkpoint | Tool access limited the assessment to source review, builds, conformance checks, advisory checks and offline preflights. Automated discovery and targeted crash validation remained unexecuted. |
| 07:07 | Release baseline | Restored and built five projects. Ran 118 upstream cases, including one upstream skip. Collected library line and branch coverage. |
| 07:08 | Conventional checks | Ran transitive NuGet Audit and SDK Roslyn analysis. Identified two advisory records in nonshipping projects. Ran one adapted dry benchmark using synthetic mail. |
| 07:09 | Remediation | Applied privacy changes to an archive copy. A direct field allowlist regression and all previously passing baseline cases passed. |
| 07:10 | Provenance and research | Verified NuGet repository signing and compared rebuilt method records. Completed local Scorecard and public advisory queries. The remote Scorecard run hit a rate limit. |
| 07:11 | Dynamic lab | Verified four loopback configurations and SIGTERM shutdown. Added negotiated SIZE and reset checks. Final run recorded 42 named checks and eight messages. |
| 07:12 | Independent checks | Cross-checked normalized callback digests, code locations, development-branch fixes and classifications. Rechecked the release baseline and two framework scans after correcting result validation. |
| 07:16 | CodeQL checkpoint | Stopped the tool download after a timeout and retry. The saved status records the partial archive size and the absence of a database or query output. |
| 07:20 | Initial report review | An independent reviewer accepted the initial 27-section report. The initial local version had 119 relative link occurrences, 11 unique finding IDs, and two clean source checkouts. Rechecked both CLI preflights and the pinned-feed rebuild comparison. [Initial report checks](../artifacts/published/validation/report-checks-initial.json) Production acceptance and the named scan and fuzzing gaps remain open. |
| 07:34 | Follow-up audit | The separate audit recorded four component defects in the published 12.2.0 DLL. [Recorded observations](../artifacts/published/validation/follow-up-audit.json) |
| 07:50 | Revised report and gateway control | Incorporated findings 012–015 and corrected the strict DATA reply. The supplemental gateway test passed 13 checks. Independent review accepted the revised report and its production gates. The revised local report had 131 relative link occurrences and 15 matching findings. Both source checkouts were clean. [Gateway identity evidence](../artifacts/published/validation/gateway-identity.json) |

[Report checks](../artifacts/published/validation/report-checks.json) · [Rebuild recheck](../artifacts/published/provenance/replay-methods.log) · [Final report](../SECURITY-ASSESSMENT.md)
