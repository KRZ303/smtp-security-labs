# Nager.SmtpServerCore 12.2.0 enterprise security assessment

**Decision date** 7 December 2026 · **Target** NuGet 12.2.0 · **Source** `9b7e63fb69bc37ae340a980b02256a451b981e7a`

## 1. Executive summary

**Adopt with mandatory mitigations, solely as a private receiver behind a dedicated mail gateway.** Keep public SMTP reception and public authenticated submission at the gateway. For financial documents, acknowledge mail only after a durable quarantine accepts it. Make payment and supplier changes subject to a separate business authorization.

An optional default authenticator accepts any credentials. The fallback message store acknowledges mail without saving it. The session limit controls active processing after the listener has already accepted connections. A consumer can replace the first two behaviors. The proposed architecture needs an independent limit on incoming connections. [Source review](research/source-review.md) · [Independent validation](research/independent-validation.md)

The follow-up audit found that the released parser can change a quoted recipient address and its buffer helper can miss the end of a message. The audit established both behaviors in the published assembly. Effects on routing and delivery through the deployed listener remain open. Before sign-off, require evidence that the gateway and receiver agree on recipient identity and message boundaries. If those guarantees cannot be met, hand off durable messages directly to the document service. [Follow-up audit evidence](artifacts/published/validation/follow-up-audit.json)

The signed NuGet package identifies the release commit. The release built successfully. Its upstream suite passed 117 cases and skipped one. Four consumer profiles completed 42 named checks and delivered eight synthetic messages to the store callback over TLS. Clients verified the server certificate in all four profiles. Two profiles also required user authentication. A separate 13-check run verified a dedicated gateway account over TLS. Static analysis and package audits ran. The full Codex Security scans, CodeQL query suite and coverage-guided fuzzing remain open. [Provenance](research/provenance.md) · [Baseline](artifacts/published/baseline/results.json) · [Profile results](artifacts/published/lab/results.json) · [Gateway identity check](artifacts/published/validation/gateway-identity.json) · [Scan checkpoints](research/security-tools.md)

## 2. Adoption recommendation

| Proposed use | Decision for this release |
|---|---|
| Public internet-facing inbound receiver | Keep the public listener on an established gateway. Direct public exposure exceeds the evaluated envelope and lacks verified admission and frame limits. |
| Private receiver behind that gateway | Conditional adoption after the private handoff proves gateway identity, preserves intended recipients and messages, and meets the other criteria in §25. |
| Public authenticated submission | Terminate submission at an established submission service. Private authenticated handoff can use an independently verified account policy and TLS configuration. |
| Automated financial document intake | Accept through a private, durable quarantine. Preserve original bytes at the gateway if the workflow requires a byte-exact archive. Isolate attachment processing and authorize financial actions separately. |

The tests support continued integration work. The production network, credential provider, storage implementation and document processor were unavailable. Production sign-off remains open. [Deployment assumptions](research/architecture.md) · [Integration conditions](research/lab.md)

## 3. Scope, authorization and assumptions

The assessment used public repositories and registry metadata, local archive builds, and synthetic loopback mail. The checked-out release stayed pristine. The lab used ephemeral server certificates, synthetic identities and a discard store. All SMTP test listeners used IPv6 loopback. The tests targeted only the local lab. The assessment used no company systems and made no upstream changes. Public requests fetched research material and dependencies. [Journal](research/journal.md) · [Lab](research/lab.md) · [Baseline fixtures](scripts/baseline.py)

The protected assets are message confidentiality, recipient and tenant isolation, availability, accepted-message integrity, and financial workflow integrity. The private-gateway recommendation assumes controlled ingress and a durable handoff. The original gateway profile used anonymous SMTP over server-authenticated TLS. A supplemental profile required a dedicated gateway account over verified TLS. Production must prove that clients cannot bypass the authenticated listener. [Original gateway events](artifacts/published/lab/gateway-events.json) · [Gateway identity check](artifacts/published/validation/gateway-identity.json) · [Threat model](research/architecture.md)

## 4. Target version and provenance

NuGet listed **12.2.0** as the latest stable version on the assessment date. It published the package on **19 June 2026 at 12:33:05.53 UTC**. The lightweight tag `v12.2.0`, NuGet manifest and publishing workflow identify the same source commit. The archive is 144,895 bytes. Its SHA-256 is `ad7c7a8ba7f46f4d6e24c5582c5ee23d5c04385cc27a9cfd22f0a940d0e84468`. The archive SHA-512 matched the NuGet catalog. The SDK verified the NuGet.org repository signature and timestamp. The published package owner is `nager`. [Catalog](artifacts/published/provenance/nuget-catalog-entry.json) · [Manifest](artifacts/published/provenance/package.nuspec) · [Signature log](artifacts/published/provenance/nuget-verify.log)

The rebuild matched the manifest, MIT license, XML documentation, and all 764 examined method records per target framework. Those records include 685 bodies per framework. Whole-assembly hashes differed. This evidence supports close correspondence while leaving exact binary reproducibility and build attestation unverified. GitHub recorded an unsigned source commit, successful publication steps, and no downloadable workflow artifact. [Method comparison](artifacts/published/provenance/rebuild-method-comparison.log) · [File hashes](artifacts/published/provenance/rebuild-package-file-hashes.tsv) · [Release workflow run](https://github.com/nager/Nager.SmtpServerCore/actions/runs/27825884751/attempts/1)

The fork shares ancestry with `cosullivan/SmtpServer`. The observed original tip `31c12a63ff98fd84707a331483f4901bf0f8202b` is an ancestor, 27 commits behind the release. The fork's observed `main`, `f62c2ab686a8b0caf4fa0913502ae12ac37fba08`, is 26 commits ahead of the release. It corrects recipient counting, propagates typed DATA errors, improves cancellation while waiting for a session, adds an 8,192-byte command-line limit and sets a strict 25 MiB message default. The branch still accepts sockets before admission. The compared snapshot retains the operations implicated in 012–015. The audit component runs used published 12.2.0. [Release comparison and commit list](research/provenance.md) · [Independent comparison](research/independent-validation.md)

## 5. Environment and tool versions

| Component | Executed or observed configuration |
|---|---|
| Host | Apple M2 Pro, 10 CPU cores, 16 GiB RAM, macOS 27.2.1 build 26B131, ARM64. Native SDK and lab. |
| Build and test | .NET SDK 10.0.404, runtime 10.0.15, MSBuild 18.9.15, xUnit v3 3.2.2, Visual Studio adapter 3.1.5, Microsoft.NET.Test.Sdk 18.6.0, BenchmarkDotNet 0.15.8. Source targets netstandard2.1 and net10.0. Tests target net10.0. |
| Static and supply chain | Roslyn C# compiler 5.9.0-1.26529.119 with SDK analyzers, NuGet Audit from SDK 10.0.404, OpenSSF Scorecard 5.7.0. CodeQL bundle 2.27.6 selected for acquisition. |
| Orchestration and CLI | Primary `gpt-6.2-astra` at `ultra` effort. Codex Security 0.12.1, bundled plugin 0.1.95 and CLI/SDK 0.172.0. Scanner-model values in preflights identify configuration only. |
| Other tools | Git 2.54.0, Python 3.15.2, Node 26.14.0, npm 11.21.3. Docker CLI 29.8.2, OrbStack daemon unavailable. No Linux guest was started. |

The SDK installation was project-local and digest-checked. A first SDK invocation generated an untrusted localhost development identity. The provenance check removed that identity by exact thumbprint and verified its removal. Reproduction scripts disable automatic generation. [Host](artifacts/published/environment/host.txt) · [Model metadata](artifacts/published/environment/orchestrator.json) · [SDK](artifacts/published/baseline/dotnet-info.log) · [Tool metadata](artifacts/published/security-tools/codex-security-info.json) · [Provenance notes](research/provenance.md)

## 6. Architecture and trust boundaries

A listener accepts a TCP connection and wraps it in a duplex pipe. A session manager registers the connection, waits for an execution permit, and starts the SMTP session. A token reader parses commands from pipe buffers. The state machine controls which commands can execute. A TLS upgrade replaces the transport. Authentication resolves a verifier through dependency injection. MAIL and RCPT apply the consumer's envelope filters. DATA calls the message store with a byte sequence, then uses the store response for the final SMTP reply. [Architecture and source map](research/architecture.md)

The store callback is the durability boundary. A consumer must consume or copy borrowed bytes within their valid lifetime and await durable acceptance. The library provides no default archive, external relay, malware scanning, MIME policy, attachment sandbox, or invoice authorization. Optional event subscribers can see sensitive session data. Tenant identity and sender permissions belong in application services. [Callback contracts and lifetimes](research/source-review.md) · [Pinned store interface](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/Storage/IMessageStore.cs)

## 7. Threat model

| Boundary | Credible loss | Required control |
|---|---|---|
| Internet to mail gateway | Session or buffer pressure consumes receiver capacity | Authenticate private next hops, limit total sockets, per-peer rates, bytes and time. Reject unsupported input at the edge. |
| Gateway to private listener | A misconfigured link exposes messages or permits direct delivery | Restrict routes. Require a dedicated gateway SMTP AUTH account over verified TLS. Block alternate paths. |
| Authenticated client to envelope | Credentials alone could authorize delivery to another tenant | Use a real credential verifier. Bind the authenticated principal to permitted senders and recipients. |
| SMTP acceptance to storage | A success response can precede durable recording, or a retry can duplicate work | Persist before acknowledgement. Record a durable intake ID and make processing idempotent. |
| Quarantine to document worker | Untrusted files or extracted text could affect the host or authorize financial changes | Isolate processing, restrict file types and expansion, and require independent business approval. |
| Service to telemetry | Authentication material, addresses, or documents could enter wider-access logs | Allowlist diagnostic fields. Restrict log access, retention and error capture. |

Assume clients and message content are untrusted in every profile, including authenticated submission. Production topology, data residency and retention requirements remain assumptions to resolve before acceptance. [Threat model](research/architecture.md) · [OWASP file handling guidance](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html)

## 8. Security review methodology

Separate work covered provenance, advisory research, source and protocol review, tool qualification, conventional analysis, integration, and finding validation. A second reader inspected the release, control conditions, counterexamples and unreleased changes. A further reviewer compared the test scripts, patch and raw evidence. The report distinguishes source observations, runtime observations, deployment assumptions and test gaps. [Source coverage by file and property](research/source-review.md) · [Independent validation](research/independent-validation.md) · [Journal](research/journal.md)

The follow-up audit exercised parser and pipe helpers in the published net10.0 DLL. Its output and an independent reading of the pinned source support findings 012–015. The audit DLL and published asset have matching SHA-256 digests. The evidence record identifies the tested assembly by SHA-256 and summarizes each observation and its limits. [Recorded component results](artifacts/published/validation/follow-up-audit.json)

The release advertises PIPELINING, 8BITMIME and SMTPUTF8. SIZE, AUTH PLAIN/LOGIN and STARTTLS depend on configuration or session state. Base commands include HELO, EHLO, MAIL, RCPT, DATA, RSET, NOOP and QUIT. Optional CHUNKING and BINARYMIME are absent. Review covered RFCs 5321, 5322, 3207, 4954, 1870, 2920, 3030, 6531, 6409 and 8314, plus RFC 6152. The standards matrix identifies limitations including SMTPUTF8 domain handling and post-STARTTLS state. It does not certify full RFC compliance. [Per-RFC evidence](research/source-review.md)

## 9. Existing vulnerabilities and advisory research

On 7 December 2026, exact package/version checks found no indexed advisory naming Nager.SmtpServerCore 12.2.0 or SmtpServer 11.1.0 in the queried sources. The research used GitHub advisories, OSV, NuGet and NVD with a known-positive control. A shortened NVD product query found unrelated devices and software. These searches are time-bounded and depend on indexing. [Queries, dates and applicability](research/advisories.md) · [Advisory query evidence](artifacts/published/advisories/)

CVE-2018-8409 affects System.IO.Pipelines 4.5.0. The released netstandard2.1 consumer resolved 10.0.8. CVE-2026-50659 concerns the outbound .NET SMTP client. The tested host used the serviced 10.0.15 runtime. An upstream MailKit STARTTLS client advisory was fixed in 4.16.0. The test project used 4.17.0. Neither client advisory establishes an inbound server defect. Two reports in the original repository concern different AUTH decoding and PROXY command paths. Their exact allegations did not transfer to the pinned source. [Advisory analysis and historical issues](research/advisories.md) · [Published consumer inventory](artifacts/published/baseline/consumer-inventory.json)

## 10. Dependency and supply-chain assessment

| Scope audited | Result |
|---|---|
| Published package, net10.0 | Exact 12.2.0 restored with no transitive NuGet packages. Runtime servicing remains a separate dependency. |
| Published package, netstandard2.1 | One transitive NuGet package, System.IO.Pipelines 10.0.8. The manifest permits higher compatible resolution. |
| Library source projects | The project references Pipelines 10.0.8 for both frameworks. No known vulnerable dependency reported in either source library graph or the published package consumer audit. |
| Test, benchmark and SampleApp | Each graph resolves System.Security.Cryptography.Pkcs 10.0.0 transitively. Two advisories apply. WorkerService and the production package did not report them. |

Both PKCS advisories concern denial of service and list 10.0.13 as the patched 10.x package. GitHub rates CVE-2026-84008 High and CVE-2026-70162 Moderate. Update the development dependency graph before reusing those projects with untrusted material. The published library does not carry this dependency. NuGet used its public audit source. Restore warned about the two advisories, with no audit-source failure recorded. [Solution audit](artifacts/published/baseline/solution-vulnerable.json) · [Consumer audit](artifacts/published/baseline/consumer-vulnerable.json) · [Restore log](artifacts/published/baseline/restore.log) · [High advisory](https://github.com/advisories/GHSA-846f-f764-76mx) · [Moderate advisory](https://github.com/advisories/GHSA-2fmv-rv2c-59x7)

OpenSSF Scorecard 5.7.0 reported **5.8/10 across 11 local checks**. The remote scan stopped after an unauthenticated rate-limit delay. GitHub independently reported an unprotected default branch with no applicable branch rules. Three releases landed in June 2026. A single author accounts for the observed fork changes after the common ancestor. The release job tests and publishes with OpenID Connect but uses mutable action tags and grants the publish job token issuance throughout. No repository security policy or digest-bound build attestation was verified. The MIT license permits commercial use subject to notice preservation. [Scorecard JSON](artifacts/published/provenance/scorecard-release.json) · [Manual supply-chain review and licensing](research/provenance.md)

## 11. Findings summary table

Severity describes the stated deployment condition. Confidence describes the evidence for the behavior. All entries concern 12.2.0 at the commit in §4. None establishes a breach in the proposed enterprise system. The advisories in §10 concern a separate development dependency.

| ID | Finding | Classification | Severity | Confidence and evidence |
|---|---|---|---|---|
| SMTP-SEC-001 | Explicit registration of an accept-all authenticator | Configuration-dependent security risk | High for an endpoint relying on it | High, source |
| SMTP-SEC-002 | Implicit TLS permits a missing certificate factory | Configuration-dependent security risk | Medium | High, source |
| SMTP-SEC-003 | Optional command tracing can record credential material | Configuration-dependent security risk | Medium | High, source and patched-output test |
| SMTP-SEC-004 | Default store acknowledges and discards | Configuration-dependent delivery risk | Medium | High, source |
| SMTP-SEC-005 | Execution permit follows socket acceptance | Structural hardening | Medium for untrusted ingress | High for control scope, capacity unmeasured |
| SMTP-SEC-006 | SIZE declaration and actual receive limits differ. The strict DATA handler suppresses its 552 reply. | Configuration-dependent security risk | Medium for untrusted ingress | High for source semantics, declaration path tested |
| SMTP-SEC-007 | STARTTLS leaves prior SMTP state | Protocol defect | Medium with pre-TLS authentication enabled | High, source |
| SMTP-SEC-008 | Recipient cap permits one additional recipient | Functional defect | Low | High, source and unreleased correction |
| SMTP-SEC-009 | External authenticator registration can disagree with advertised AUTH | Interoperability defect | Low | High, source |
| SMTP-SEC-010 | Advertised SMTPUTF8 does not preserve a Unicode envelope domain | Interoperability defect | Low | High, source |
| SMTP-SEC-011 | Store callback omits the final message-line terminator | Fidelity limitation | Low for byte-exact archives | High, source and eight runtime comparisons |
| SMTP-SEC-012 | Quoted local parts can change identity during parsing | Protocol defect with conditional security impact | Medium if consumers trust the parsed address | High for the parser result, routing impact unverified |
| SMTP-SEC-013 | DATA terminator detection depends on buffer segmentation | Message-framing defect | Medium if reachable on the deployed transport | High for the helper, TCP reachability unverified |
| SMTP-SEC-014 | The reader skips buffered input when the pipe reports completion | Delivery reliability defect | Low to Medium, depending on transport behavior | High for the pipe callback, end-to-end loss unverified |
| SMTP-SEC-015 | Duplicate MAIL parameters raise a parser exception | Per-session protocol defect | Low | High for the exception, containment supported by source |

## 12. Detailed validated findings

Common Weakness Enumeration (CWE) identifiers describe applicable security weakness classes. Paths refer to `src/Nager.SmtpServerCore/` in the pinned release. The independent review cites the source for each finding. CVSS 4.0 vectors were not assigned. Deployment-specific controls determine exposure and consequences, and the interoperability issues lack an established security impact. [Independent validation and exact source ranges](research/independent-validation.md)

| ID | Condition, affected code and impact | Remediation or regression criterion |
|---|---|---|
| 001 | The optional `ServiceProvider.AddDefaults()` configuration registers a permissive placeholder verifier. An endpoint that relies on it cannot distinguish authorized clients. The ordinary empty provider rejects AUTH without an authenticator factory. CWE-287. | Reject placeholder registration at startup. Register a real verifier. Test wrong credentials, correct credentials and sender authorization in the deployed service. The lab verified the first two with its own verifier. |
| 002 | The built-in listener accepts an implicit TLS configuration without a certificate factory. The endpoint can offer unencrypted SMTP in that configuration. The default authentication policy still requires a secure connection. CWE-319. | Reject invalid TLS-only configurations before listening. Test valid identity, expiry and rotation. The lab tested valid server identity only. |
| 003 | A consumer installs the optional visitor and its output is available to log readers. `Tracing/TracingSmtpCommandVisitor.cs:34–36,70–74,99–101` includes the AUTH argument, MAIL parameters and envelope addresses. A PLAIN initial response can contain reusable credentials. LOGIN continuation disclosure was not established. CWE-532. | Use allowlisted fields. Omit raw command/error payloads. The candidate patch and regression in §20 cover the built-in visitor. |
| 004 | A consumer registers neither a message store nor its factory. `Protocol/DataCommand.ExecuteAsync:40–59` selects the fallback. `Storage/MessageStore.SaveAsync:21–27` returns success without persistence. A legitimate sender can receive a success reply for an invoice that will never reach intake. | Fail startup without a production store. Verify durable recording before 250 and safe retry after transient storage failure. The lab's explicit discard store only measures delivery. |
| 005 | The configured concurrency limit applies to executing sessions. Accepted connections waiting for execution consume resources outside that limit. The review did not measure capacity or service outages. CWE-770. | Limit admissions at the gateway or listener. Validate both active and waiting connections, teardown and resource recovery under production limits. |
| 006 | The release has no default message-size bound. A declared SIZE limit alone does not bound received bytes. Source review found that the strict DATA path suppresses the expected refusal. The client-visible outcome remains untested. CWE-770. [Reader](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/IO/PipeReaderExtensions.cs#L35-L49) · [DATA handler](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/Protocol/DataCommand.cs#L50-L69) | Set explicit Strict mode, separate command and actual message limits at ingress, and test consumer and gateway bounds. The lab observed rejection of oversized declarations before DATA. |
| 007 | The STARTTLS implementation retains session state across the transport upgrade. This matters when an operator permits authentication before TLS. The release disables cleartext AUTH by default. CWE-841. | Reset client-supplied state and identity after STARTTLS. Require a fresh greeting. Keep cleartext AUTH disabled. The normal lab client sent a fresh EHLO. [RFC 3207 §4.2](https://www.rfc-editor.org/rfc/rfc3207#section-4.2) |
| 008 | `Protocol/RcptCommand.ExecuteAsync:39–58` compares the current count before adding the next accepted recipient. Its default cap of ten permits eleven. This configurable default falls below the RFC's 100-recipient buffering minimum. An operator can raise it or apply a separate site policy. CWE-193. | Enforce per-tenant recipient limits in the filter. Verify exact cap semantics when evaluating the unreleased correction. [RFC 5321 §4.5.3.1.8](https://www.rfc-editor.org/rfc/rfc5321#section-4.5.3.1.8) |
| 009 | An external container registers only `IUserAuthenticator`. `Protocol/EhloCommand.cs:83–95` advertises AUTH. `Protocol/AuthCommand.cs:44–52` requires its factory and fails closed. The built-in service provider wraps direct registrations. | Register a factory in the external container and test advertised AUTH through the application entry point. |
| 010 | With a non-ASCII domain in an internationalized envelope, `Protocol/SmtpParser.cs:833–849` decodes the domain using the ASCII default in `Text/StringUtil.cs:9–12`. EHLO advertises SMTPUTF8. Loss of domain identity can affect routing or policy comparisons. No tenant crossover was demonstrated. | Use a reviewed gateway normalization policy or restrict accepted domains until end-to-end Unicode identity preservation passes. [RFC 6531 §3.3](https://www.rfc-editor.org/rfc/rfc6531#section-3.3) |
| 011 | `IO/PipeReaderExtensions.cs:15–17,45–53,145–155` removes the entire DATA terminator. All eight callback hashes matched the sent content after removing the final CRLF. That CRLF ends the final message line under RFC 5321. Existing unit tests expect the omission. The store contract does not promise a byte-exact archive. | Capture authoritative original bytes upstream if required. Test explicit canonicalization before hashing, signing or archival. No signature failure was observed. [Runtime events](artifacts/published/lab/) · [RFC 5321 §4.1.1.4](https://www.rfc-editor.org/rfc/rfc5321#section-4.1.1.4) |
| 012 | The released parser changed the identity of a quoted mailbox during decoding. The recipient filter receives the resulting mailbox. The component check did not establish a routing or logging impact. | Decode quoted pairs using SMTP grammar. Until corrected, enforce a supported envelope policy at the gateway and reject control characters before routing or logging. Check that the gateway, receiver and store identify the same approved recipient. [Mailbox conversion](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/Protocol/SmtpParser.cs#L833-L849) · [RFC 5321 §4.1.2](https://www.rfc-editor.org/rfc/rfc5321.html#section-4.1.2) |
| 013 | The component check found that the DATA reader’s delimiter helper could return different boundaries for identical message bytes. The audit did not establish that the TCP listener combined messages. | Carry partial matches across segments. Require identical message boundaries for all segment layouts and verify the bytes at the deployed handoff. [Delimiter finder](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/IO/BuffersExtension.cs#L49-L100) · [DATA reader](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/IO/PipeReaderExtensions.cs#L138-L155) |
| 014 | The in-memory reader missed complete buffered input at end of stream. The same reader handles commands and message data. The audit did not establish loss of acknowledged mail over TCP. | Consume complete frames from the final buffer. Treat any remaining partial frame as incomplete. Verify that every complete frame reaches its callback exactly once at end of input. [Read loop](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/IO/PipeReaderExtensions.cs#L28-L63) · [Microsoft pipeline guidance](https://learn.microsoft.com/en-us/dotnet/standard/io/pipelines#pipereader-common-problems) |
| 015 | A component check found inconsistent error handling for duplicate parameters. Source review found that the session manager handles the resulting exception within the affected session. | Handle duplicate keys as a protocol error. Verify that the command receives an SMTP rejection and the session can process the next valid command. [Parameter parser](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/Protocol/SmtpParser.cs#L1539-L1558) · [Session cleanup](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/SmtpSessionManager.cs#L58-L76) |

Entries 004 and 009–011 describe delivery semantics or compatibility without a demonstrated exploit. [Manual review](research/source-review.md) · [Independent challenges](research/independent-validation.md)

## 13. Unconfirmed findings and false positives

- **Default AUTH bypass** is too broad. Explicit placeholder registration is the prerequisite for 001. The stock empty provider, the lab verifier, and an external direct-only registration behave differently. [Validation](research/independent-validation.md)
- **Mail loss under a real durable store, signature failure, cross-tenant delivery, TLS compromise, and service exhaustion** remain unconfirmed. The callback normalization is measurable. Its application impact depends on the consumer. [Lab evidence](artifacts/published/lab/results.json) · [Validation](research/independent-validation.md)
- **Production impact of 012–015 remains open.** The audit observed address conversion, a missed delimiter, a skipped callback and a parser exception. It did not demonstrate misdelivery, merged messages, loss of accepted mail or a process-wide crash. [Component evidence](artifacts/published/validation/follow-up-audit.json)
- **TLS 1.2 compromise** is an incorrect interpretation of Roslyn CA5398. The warning concerns hardcoding a safe protocol and losing future protocol agility. CA2016 flags a cancellation argument on a cleanup continuation. It does not establish a leak or provide a reason to cancel cleanup. [SARIF](artifacts/published/static/net10.0.sarif) · [Microsoft CA5398](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca5398)
- **An open mail relay** was not established by permissive envelope filters. External relay requires consumer forwarding behavior. **Missing optional BDAT** is a compatibility boundary. Historical advisories and upstream issue titles alone do not establish applicability. [Architecture](research/architecture.md) · [Protocol review](research/source-review.md) · [Advisories](research/advisories.md)

## 14. Static analysis results

Roslyn analyzed the production project from a release archive for both frameworks with `AnalysisModeSecurity=All`. It emitted **32 diagnostics for net10.0** and **19 for netstandard2.1** in SARIF 2.1.0. Several diagnostics refer to the same source location across frameworks. The net10.0 output includes CA5398 at `EndpointDefinitionBuilder.cs:25` for the TLS 1.2 default. Review the runtime TLS policy and verify negotiation after upgrades. The other diagnostics concern code quality, performance or cancellation. The manual review supplied separate evidence for the issues in §12. [net10.0 SARIF](artifacts/published/static/net10.0.sarif) · [netstandard2.1 SARIF](artifacts/published/static/netstandard2.1.sarif) · [Analyzer script](scripts/static-roslyn)

**CodeQL C# security-extended did not run.** An access restriction interrupted setup during bundle acquisition. The download timed out and the retry ended with an incomplete archive. No database or query SARIF exists. GitHub's published terms allow analysis of this public MIT codebase. Enterprise use on a separate private codebase requires its own license review. [Checkpoint](artifacts/published/static/codeql-status.json) · [Bundle metadata](artifacts/published/static/codeql-release.json) · [GitHub CodeQL terms](https://github.com/github/codeql-cli-binaries/blob/main/LICENSE.md)

## 15. Dynamic testing results

| Executed test | Observed result | Evidence boundary |
|---|---|---|
| Release restore and build | Solution built for both library frameworks. Tests, benchmarks, and examples also compiled. | Pristine production sources in an archive. Dependency and compiler warnings remain in the logs. |
| Upstream unit and SMTP integration suite | 117 passed, 0 failed, 1 upstream skip. Library-only coverage on net10.0 was **79.00% lines and 76.64% branches**. | The transport fixture bound to loopback and its raw client used the same address. The skipped case was `WillTimeoutWaitingForCommand`. |
| Four published-package profiles | 10 inbound, 9 gateway, 12 submission, and 11 document checks passed. Eight synthetic messages reached their intended stores. | Two simultaneous delivery clients per profile. TLS 1.2 peer verification succeeded. The two authenticated profiles rejected both unauthenticated MAIL and invalid credentials. |
| Transaction and recovery | Declared over-limit SIZE received 552 before DATA. A fresh transaction succeeded after RSET. Each delivery continued after an unrelated recipient was rejected. | These do not isolate actual DATA-byte accounting, strict RSET buffer clearing, or every invalid state. |
| Callback fidelity and teardown | All eight SHA-256 values matched after omitting the final CRLF. Each host recorded three completed sessions, peak two active sessions, zero active at shutdown and zero faults. | The sink discarded bytes after hashing. Byte-exact source preservation and durable storage require different tests. |
| Supplemental gateway identity check | 13 checks passed over implicit TLS. Anonymous MAIL received 530. An unknown identity and an incorrect credential each received 535. The dedicated account authenticated and delivered one permitted message. | Three loopback sessions using synthetic credentials. Only the authorized message reached the discard store. All sessions completed with zero faults. Production routes, identity management and storage remain open. [Test](tests/gateway_identity.py) · [Result](artifacts/published/validation/gateway-identity.json) |
| Follow-up audit of published components | Four observations in the net10.0 DLL, detailed in findings 012–015. | In-process parser, delimiter and pipe checks. The 42 original profile checks count only loopback SMTP tests. [Component results and DLL hash](artifacts/published/validation/follow-up-audit.json) |
| Representative benchmark | BenchmarkDotNet `ThroughputBenchmarks.Send1` completed one Dry iteration, about 24 ms in the recorded run. | Adapted in-process entry point, loopback binding, synthetic resource and explicit resource names. The host denied the high-priority request. One operation cannot establish throughput or a production latency budget. |

[Build log](artifacts/published/baseline/release-build.log) · [Upstream results](artifacts/published/baseline/upstream.trx) · [Coverage XML](artifacts/published/baseline/coverage.cobertura.xml) · [Benchmark](artifacts/published/baseline/benchmark-dry.log) · [Lab results](artifacts/published/lab/results.json)

The final four-profile run recorded 32.14–38.10 ms for each pair of deliveries, 220.898–366.239 ms process CPU per host, and roughly 72 MB resident at shutdown. These are endpoint observations on one Mac. The event peak counts greeted sessions, and RSS is a terminal sample. The host set 16 KiB Strict message handling, four processing slots, 2 s command and 12 s session settings. The client verified the ephemeral certificate and IPv6 loopback address. The server scheduled cancellation after 45 seconds. No destructive load or fault injection ran. [Launcher and limits](research/lab.md) · [Inbound](artifacts/published/lab/inbound-events.json) · [Gateway](artifacts/published/lab/gateway-events.json) · [Submission](artifacts/published/lab/submission-events.json) · [Documents](artifacts/published/lab/documents-events.json)

## 16. Fuzzing results and coverage

SharpFuzz and SharpFuzz.CommandLine 2.3.0 were reviewed for compatibility and licensing. No AFL backend was installed on the host. The documented managed libFuzzer adapter targets Linux and Windows. Vulnerability-targeted instrumentation, mutation, crash minimization and reproduction were checkpointed under the current session boundary. **Zero instrumented targets, corpus files, or fuzz executions.** Coverage and failure rates are unmeasured. The upstream parser tests contributed only ordinary test coverage. [Compatibility and license evidence](fuzzing/README.md)

## 17. Codex Security standard and deep scan results

Both **dry runs passed** against the detached release. The CLI resolved the knowledge base, scope, output paths and parameters with network access denied. It reported stored-credential mode with `verified: false`. It made zero model calls. Neither scan executed discovery or validation. No completion manifest, coverage measure or finding set exists for either scan. [Standard preflight](artifacts/published/codex-security/standard/dry-run.json) · [Deep preflight](artifacts/published/codex-security/deep/dry-run.json) · [Security knowledge base](research/codex-security-knowledge.md)

The deep preflight resolved four workers, three subagents per worker, twelve runs maximum, stop after four runs without new results, stop after three consecutive errors, and a 60-minute discovery ceiling. The local CLI displayed its default `gpt-5.6-sol` and `xhigh`. That model did not execute. The orchestrator separately used `gpt-6.2-astra` at `ultra`. Daybreak Blue was not selected. Its entitlement and runtime compatibility remain unverified. [Standard status](artifacts/published/codex-security/standard/status.md) · [Deep status](artifacts/published/codex-security/deep/status.md) · [Official CLI documentation](https://learn.chatgpt.com/docs/security/cli/reference)

## 18. ARTEX evaluation and incremental results

The FailSafe ARTEX checkout was source-only at `388b1a38c17750215baae8286a6851474b25d116`. Its documented upstream tag v0.3.32 resolved to `6bbeac588d04e4640ca1655b81666e3c411ac0d6`. Public incident reporting concerns compromised **upstream prebuilt distributions**. This assessment did not establish compromise of the pinned fork. [Source and incident evidence](research/security-tools.md)

The fork pins several base images by digest and disables online self-update. The reviewed build still downloads external components. Its supplied runtime runs as root, supports shell and network tools, stores project state and provider credentials, and lacks demonstrated SMTP-only egress enforcement. No dedicated SMTP runner or supported use of the existing ChatGPT credentials was established. The primary deep scan remained incomplete, and the local container daemon was unavailable. **Runtime omitted. No incremental SMTP findings or coverage.** The fork uses AGPL-3.0. No ARTEX image, credential or privileged container was used. [Build, runtime and license review](research/security-tools.md) · [Environment and pins](artifacts/published/security-tools/environment-and-pins.txt)

## 19. Security test coverage matrix

| Security property | Source review | Executed evidence | Remaining gap |
|---|---|---|---|
| Package origin and contents | Tag, workflows, history, signer | Signed-package verification, rebuild, method comparison | Exact binary reproduction and independent build attestation |
| Protocol parser and framing | Commands, tokens, pipe reader, state table | Upstream tests, ordinary DATA and RSET, final-CRLF comparison, plus audit checks of quoted addresses, buffer segmentation, completion and duplicate keys | Deployed routing, framing and end-of-input behavior. Full RFC corpus, fuzzing and exhaustive PIPELINING remain open. |
| Authentication and authorization | AUTH gates, provider and policy defaults | Valid and invalid credentials, unauthenticated MAIL, permitted and denied recipients, and a dedicated gateway account over TLS | Production identity provider, sender-to-principal binding and multi-tenant isolation |
| Transport | Certificate configuration, TLS upgrade and reset | Implicit TLS and STARTTLS, validated server certificate and address | Production chain, rotation, plaintext refusal at the edge and post-upgrade reset enforcement |
| Command, message, recipient limits | Declaration, actual buffering, recipient cap | Ordinary SIZE refusal and upstream size assertion | Actual DATA-byte limit, client-visible behavior after the suppressed 552, and exact recipient boundaries |
| Timeouts, cancellation and cleanup | Linked tokens, wait order and disposal | Upstream session timeout cases, normal session completion, standard-input stop and SIGTERM shutdown | Upstream skipped command-timeout case, queue cancellation under load and production recovery |
| Session isolation | Per-session context and shared injection points | Two concurrent valid deliveries, distinct digests, one intended recipient per callback | Many-client behavior, fairness and tenant separation |
| Message storage and privacy | Default sink and trace visitor | Callback metadata, digest comparison, separate privacy patch test | Durable acknowledgements, retry semantics, production log sinks and retained archives |
| MIME and attachment handling | Consumer trust boundary | Synthetic opaque attachment transported inside SMTP DATA | Malware scanning, decompression, parsing, OCR, tenant routing and finance authorization |
| Vulnerability history and static review | Public advisories and targeted manual review | NuGet Audit, source rebuild, SDK analyzers, local Scorecard | CodeQL suite, full Codex Security scans, instrumented fuzzing and remote Scorecard checks |

[Upstream test log](artifacts/published/baseline/upstream-tests.log) · [Consumer checks](tests/smtp_profiles.py) · [Source regions and explicit exclusions](research/source-review.md) · [Independent validation](research/independent-validation.md)

## 20. Proposed remediation and regression tests

**One candidate patch was implemented.** The built-in trace visitor now emits command names and the AUTH mechanism. It excludes the AUTH parameter, greeting identity, envelope addresses and MAIL parameters. A synthetic exact-output regression exercised six commands. An independent reviewer checked the patch and test against the release. On the patched archive, **118 passed, 0 failed, and the same upstream test was skipped**. The clean release and published-package lab retained the original implementation. Existing diagnostic consumers that depend on removed fields would need to adapt. Raw custom events and consumer logging need separate redaction. [Patch](research/patches/trace-privacy.patch) · [Regression test](tests/TracePrivacyTests.cs) · [Patched suite](artifacts/published/remediation/tests.log)

For 001–002, test fail-closed startup and valid authentication against the actual identity provider and certificates. For 004, verify durable acknowledgement and retry behavior before connecting intake. For 005–006 and 008, enforce gateway limits and evaluate a released fix for cancellation, size and recipient semantics. For 007, require a clean SMTP state after TLS upgrade. For 009–011, test real dependency injection, internationalized domain preservation and the required archive contract. For 012–015, verify quoted-address identity, segment-independent framing, final-buffer delivery, and command-level rejection of duplicate parameters. The follow-up audit observed the released behavior. The proposed corrections still require regression results from a candidate fix and acceptance evidence on the intended handoff. [Finding-specific controls](research/independent-validation.md)

## 21. Recommended production architecture and controls

Use this delivery path for financial documents.

**Public SMTP gateway → authenticated private handoff → durable raw-message quarantine → isolated document worker → authorized financial workflow.**

1. Terminate internet SMTP and client submission at a maintained gateway. Apply connection, handshake, rate, command, recipient and actual-message limits there.
2. Restrict the listener to the gateway. Require its dedicated SMTP AUTH account over TLS. The gateway must verify the receiver certificate. The built-in TLS listener does not request client certificates. [TLS configuration](https://github.com/nager/Nager.SmtpServerCore/blob/9b7e63fb69bc37ae340a980b02256a451b981e7a/src/Nager.SmtpServerCore/IO/SecurableDuplexPipe.cs#L33-L47)
3. Validate TLS settings, real storage, recipient policy and the credential verifier before opening the listener. Authorize sender and recipient independently of message headers.
4. Persist raw mail and envelope metadata before returning final success. Record a durable intake ID. Deduplicate retries and test restoration.
5. Give document workers restricted resources and egress. Limit archive expansion, file size, nesting and execution time. Scan and quarantine unsupported attachments.
6. Treat invoice data as a request. Independently authorize vendor identity, bank-detail changes and payment instructions.
7. Monitor admitted and waiting connections, refusal reasons, queue age, storage failures, CPU and memory. Collect only approved diagnostic fields.
8. Pin package versions and hashes. Audit the deployed lockfile and runtime in CI. Assign an owner to review advisories and reassess new releases.

[Source-derived boundaries](research/architecture.md) · [Postfix limit configuration](https://www.postfix.org/postconf.5.html) · [Attachment isolation guidance](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html)

## 22. Alternative solutions

| Option | When it fits | Trade-off |
|---|---|---|
| Established gateway such as Postfix with durable private handoff | The company can operate or reuse an SMTP edge. A queue or object handoff can eliminate the application listener entirely. | The mail team owns patching, anti-abuse policy, queue capacity and delivery monitoring. [Postfix configuration](https://www.postfix.org/postconf.5.html) |
| Managed inbound email or mailbox API | The organization already trusts a mail provider. Amazon SES receipt rules can deliver to storage. Microsoft Graph can track a mailbox with delta queries and fetch attachments. | Assess residency, tenant permissions, retention, retries, provider availability and duplicate delivery. [SES receiving](https://docs.aws.amazon.com/ses/latest/dg/receiving-email.html) · [Graph message API](https://learn.microsoft.com/en-us/graph/api/resources/message?view=graph-rest-1.0) |
| Original SmtpServer or another maintained library | The application needs an embedded SMTP component. The original shares lineage. The Go library go-smtp has an independently maintained server implementation and released v0.26.0 in November 2026. | Shared ancestry requires another review. Go introduces a separate service/language boundary for this .NET application. Neither alternative was assessed for production acceptance. [Original NuGet release](https://www.nuget.org/packages/SmtpServer/11.1.0) · [go-smtp release](https://github.com/emersion/go-smtp/releases/tag/v0.26.0) |
| Maintained internal fork | An essential contract cannot be provided by a gateway or qualified upstream version, and a team will own releases, patches and tests. | A fork incurs independent publication, security monitoring and maintenance obligations. Current evidence favors a gateway and consumer controls. The trace patch alone does not justify a fork. [Upstream release comparison](research/provenance.md) |

## 23. Residual risk

A trusted gateway still delivers untrusted content. A credentialed sender can submit a fraudulent invoice. TLS cannot establish vendor authority, and a clean package audit cannot establish capacity or delivery guarantees. The private architecture narrows the public protocol surface. It still relies on accurate ingress policy, durable acknowledgement, tenant mapping, archive fidelity, and timely maintenance. Gateway authentication alone does not ensure the receiver preserves recipient identity or message boundaries. Those require end-to-end acceptance evidence for 012–014. Concentrated fork maintenance and unreleased fixes add dependency-lifecycle risk. [Trust boundaries](research/architecture.md) · [Provenance](research/provenance.md)

## 24. Assessment limitations and incomplete work

| Status | Work and consequence |
|---|---|
| Completed | Release pin, package signature, method comparison, current public research, native build, release and consumer audits, Roslyn scans, local Scorecard, independent source review, upstream tests, normal loopback profiles, and a patched-suite regression. |
| Partial | The benchmark covered one synthetic Dry operation. The netstandard2.1 assembly was built, compared and analyzed. Runtime tests used the net10.0 asset on macOS only. Remote Scorecard stopped at a rate limit. |
| Prepared, execution blocked | Codex Security Standard and Deep parsed the requested configuration locally. Autonomous discovery and exploit-oriented validation remain checkpointed. The CodeQL suite has no database or query run. |
| Investigated, unimplemented | Coverage-guided fuzzing, resource-exhaustion testing, and end-to-end impact tests for findings 012–015 remain open. The follow-up audit exercised four component behaviors. ARTEX isolation and suitability were not established. |
| Implemented upstream, unexecuted | The upstream command-wait test was marked skipped. Its behavior remains unverified even though other timeout tests passed. |
| Outside supplied environment | Production gateway policy, certificates, authentication, durable storage, attachment pipeline, legal retention policy, fault recovery and capacity. These require the actual deployment and owning teams. |

Access restrictions interrupted parts of the assessment. The full scanner runs and end-to-end impact tests remain open. Neither dry-run success nor absence of indexed advisories establishes absence of vulnerabilities. The assessment used no API key or automatic model switch. [Execution journal](research/journal.md) · [Scanner and ARTEX checkpoints](research/security-tools.md) · [Fuzzing checkpoint](fuzzing/README.md)

## 25. Final adoption acceptance criteria

| Owner | Required evidence before production approval | Current status |
|---|---|---|
| Mail and network operations | Diagram and route tests prove gateway-only ingress. Gateway independently enforces connection, rate, command and actual-message limits. | Open on production. |
| Identity and platform | TLS-only configuration fails closed. Certificate verification and rotation pass. The receiver permits the authorized gateway identity and refuses unauthenticated or unauthorized clients before accepting mail. Verify credential rotation and principal-to-envelope authorization. | The dedicated gateway account passed 13 lab checks. Production route isolation, credential lifecycle and authorization remain open. [Result](artifacts/published/validation/gateway-identity.json) |
| Messaging integration owner | Verify that authorized recipient identity survives the handoff. Verify message boundaries and final-buffer delivery. Require protocol rejection for duplicate parameters and verify the strict-size DATA reply and connection outcome. | Open. Findings 006 and 012–015 require evidence through the intended transport and store. |
| Storage owner | Acknowledged mail survives process failure and retry. Duplicate deliveries are safe. Authoritative archive bytes and envelope metadata satisfy retention requirements. | Open. Lab callback is intentionally non-durable. |
| Document processing owner | Isolation, expansion limits, quarantine and scanner failure paths pass. Financial actions require independent approval. | Open. |
| Security and operations | Logs exclude secrets and mail content. Monitors distinguish refusal, storage failure and backlog. Production capacity and recovery meet an agreed budget. | Visitor patch tested. Deployed telemetry and capacity open. |
| Dependency owner | Runtime and final dependency graph are pinned and audited. Review unresolved scan coverage, fixes and enterprise tool licenses. Record risk acceptance or obtain missing evidence. | Assessment evidence available. Deployment-specific sign-off open. |

Keep direct public SMTP exposure outside the approved profile. If the private deployment cannot meet these criteria, use the existing gateway or mailbox handoff without embedding the library. [Findings and controls](research/independent-validation.md) · [Runtime evidence](artifacts/published/lab/results.json)

## 26. Reproduction instructions

Run the following commands from the project root on an Apple Silicon Mac. This run used Git, curl, jq, Python 3.15.2, Node 26, npm, timeout, and the platform command-line tools. The scripts use a local SDK. Reserve loopback TCP port 9025 for the upstream suite and benchmark. Run the baseline before the patch check. The original profiles and the supplemental gateway test use ephemeral ports.

```sh
scripts/acquire
scripts/setup-dotnet.sh
scripts/provenance.sh
python3 scripts/advisories.py
python3 scripts/baseline.py
scripts/package-audit
scripts/static-roslyn
scripts/lab-test
python3 -I tests/gateway_identity.py
scripts/test-remediation
scripts/tool-inventory.sh
```

The archive build and consumer lab exercise different inputs. The former uses the tagged sources. The latter uses the exact published NuGet package, lockfile, and per-process certificate. The last command repeats the local scanner preflights. Separate instructions cover manual lab startup and shutdown. Published evidence lives under `artifacts/published/`. It includes redacted logs and selected fields from upstream records. Reproduction scripts write fresh output to separate directories under `artifacts/`. [Lab operation](research/lab.md) · [Loopback fixture and bounds](scripts/baseline.py) · [Package lock](lab/packages.lock.json) · [Preflight details](research/security-tools.md)

## 27. References and evidence index

| Question | Evidence |
|---|---|
| Which bytes, source and workflow were assessed? | [Research and license](research/provenance.md) · [Archive hash](artifacts/published/provenance/package.sha256) · [Signature](artifacts/published/provenance/nuget-verify.log) · [Method comparison](artifacts/published/provenance/rebuild-method-comparison.log) |
| Which advisories and package graphs were checked? | [Advisory research](research/advisories.md) · [Consumer graph](artifacts/published/baseline/consumer-inventory.json) · [Full solution audit](artifacts/published/baseline/solution-vulnerable.json) |
| Which protocol areas have source evidence? | [Architecture and threat model](research/architecture.md) · [File and RFC coverage](research/source-review.md) · [Independent finding review](research/independent-validation.md) · [Follow-up audit evidence](artifacts/published/validation/follow-up-audit.json) |
| What executed against which artifact? | [Baseline summary](artifacts/published/baseline/results.json) · [Coverage](artifacts/published/baseline/coverage.cobertura.xml) · [Four original profiles](artifacts/published/lab/results.json) · [Gateway identity](artifacts/published/validation/gateway-identity.json) · [Patched suite](artifacts/published/remediation/tests.log) |
| Which scanners produced evidence? | [Roslyn net10.0](artifacts/published/static/net10.0.sarif) · [Roslyn netstandard2.1](artifacts/published/static/netstandard2.1.sarif) · [Local Scorecard](artifacts/published/provenance/scorecard-release.json) · [CodeQL status](artifacts/published/static/codeql-status.json) |
| Where are the outstanding checkpoints? | [Standard](artifacts/published/codex-security/standard/status.md) · [Deep](artifacts/published/codex-security/deep/status.md) · [SharpFuzz](fuzzing/README.md) · [ARTEX](research/security-tools.md) · [Execution journal](research/journal.md) |
