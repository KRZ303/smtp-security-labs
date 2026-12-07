# Nager.SmtpServerCore security assessment

[Read the full assessment](SECURITY-ASSESSMENT.md) of Nager.SmtpServerCore 12.2.0 for an enterprise service that receives financial documents by email.

**Use this release only as a private receiver behind a dedicated mail gateway.** The lab verified a dedicated gateway identity over TLS. The deployed service still needs to demonstrate recipient integrity, correct message framing, and durable storage before acknowledging mail. [Production acceptance criteria](SECURITY-ASSESSMENT.md#25-final-adoption-acceptance-criteria)

The assessment covers the June 19, 2026 NuGet release at commit `9b7e63fb69bc37ae340a980b02256a451b981e7a`. It records 15 findings, the conditions under which they matter, and the limits of the evidence. The [findings table](SECURITY-ASSESSMENT.md#11-findings-summary-table) distinguishes package behavior from production impact.

| Verification | Result |
|---|---|
| Upstream suite | 117 passed, one upstream skip |
| Published-package integration tests | 42 checks across four profiles, plus 13 checks for a dedicated gateway identity |
| Candidate trace privacy patch | 118 passed, one upstream skip |
| Outstanding coverage | Full Codex Security scans, CodeQL security-extended, and coverage-guided fuzzing |

The [evidence index](SECURITY-ASSESSMENT.md#27-references-and-evidence-index) links the results behind each conclusion. Public copies omit workstation paths, private session identifiers, and unnecessary third-party content. The [reproduction instructions](SECURITY-ASSESSMENT.md#26-reproduction-instructions) use a project-local SDK and synthetic loopback mail. The [trace patch](research/patches/trace-privacy.patch) is a local candidate against the pinned source and includes the [upstream MIT notice](research/patches/LICENSE-Nager.SmtpServerCore).
