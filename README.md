# Nager.SmtpServerCore security assessment

[Read the full assessment](SECURITY-ASSESSMENT.md) of Nager.SmtpServerCore 12.2.0 for an enterprise service that receives financial documents by email.

**Use this release only as a private receiver behind a dedicated mail gateway.** The lab verified a dedicated gateway identity over TLS. The deployed service still needs to demonstrate recipient integrity, correct message framing, and durable storage before acknowledging mail. [Production acceptance criteria](SECURITY-ASSESSMENT.md#25-final-adoption-acceptance-criteria)

The assessment covers the June 19, 2026 NuGet release at commit `9b7e63fb69bc37ae340a980b02256a451b981e7a`. It records 25 findings, the conditions under which they matter, and the limits of the evidence. The [findings table](SECURITY-ASSESSMENT.md#11-findings-summary-table) distinguishes package behavior from production impact.

A [second-pass component harness](research/second-pass.md) added findings 016–025 and supplied component evidence for 012. It compiled the pinned sources and exercised the parser, the pipe helpers, the authenticator wrappers, the service provider and the option builders in process. It opened no socket and started no listener, so no second-pass finding has listener-level evidence and the demonstrated impact is the affected session.

The harness source, runner and raw output are tracked, so every executed row can be rerun with `scripts/second-pass`. Each check asserts an expected outcome and the run exits non-zero when any check does not match, so it works as a verification gate. The current run reports 67 checks and no failures. [Method and reach of each check](research/second-pass.md#how-each-check-reaches-the-code-under-test) records what each check executes and what it does not.

Three of the new findings are source-backed leads with component evidence: a public authenticator constructor accepts every credential (016), three parser paths raise exceptions the session loop does not catch (017), and services registered as instances are disposed after first use (019). The same pass did not reproduce a framing or end-of-input failure.

| Verification | Result |
|---|---|
| Upstream suite | 117 passed, one upstream skip |
| Published-package integration tests | 42 checks across four profiles, plus 13 checks for a dedicated gateway identity |
| Candidate trace privacy patch | 118 passed, one upstream skip |
| Outstanding coverage | Full Codex Security scans, CodeQL security-extended, and coverage-guided fuzzing |

The [evidence index](SECURITY-ASSESSMENT.md#27-references-and-evidence-index) links the results behind each conclusion. Public copies omit workstation paths, private session identifiers, and unnecessary third-party content. The [reproduction instructions](SECURITY-ASSESSMENT.md#26-reproduction-instructions) use a project-local SDK and synthetic loopback mail. The [trace patch](research/patches/trace-privacy.patch) is a local candidate against the pinned source and includes the [upstream MIT notice](research/patches/LICENSE-Nager.SmtpServerCore).
