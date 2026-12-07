# Second-pass component verification

Run on 2026-12-07 against the pinned source at commit `9b7e63fb69bc37ae340a980b02256a451b981e7a`. This record covers findings 016–025, the component evidence added to finding 012, and the negative results that bound 006, 013 and 014.

## Method and limits

A console harness compiled every file under `src/Nager.SmtpServerCore/` directly, so internal types such as `TokenReader`, `PipeReaderExtensions`, `ByteArraySegmentList`, `DisposableContainer` and `ServiceProviderExtensions` were reachable without a public API. The harness targeted `net10.0` and ran on the project-local .NET SDK 10.0.404 already used for the baseline.

**The harness opened no socket, started no listener and made no network call.** Every observation below is in-process component behavior. No second-pass finding has listener-level evidence, and no second-pass finding was exercised against a durable store. Where a finding depends on the parser receiving a multi-segment `ReadOnlySequence<byte>`, that layout was constructed directly with the library's own `ByteArraySegmentList`; a split TCP write does not by itself establish that the parser receives such a layout.

Multi-segment inputs for the parser checks were built with `ByteArraySegmentList`. Real read-loop checks used `PipeReader.Create` over a custom `Stream` that returned a fixed chunk size per `Read`.

This pass did not replace the published-package lab. It complements it by reaching code paths that a loopback SMTP client cannot isolate.

## Artifacts

| Artifact | Path | Tracked |
|---|---|---|
| Harness source | `tests/second-pass/Program.cs` | Yes |
| Project file | `tests/second-pass/second-pass.csproj` | Yes |
| Runner | `scripts/second-pass` | Yes |
| Cited raw output | `artifacts/published/second-pass/results.txt` | Yes |
| Cited build log | `artifacts/published/second-pass/build.log` | Yes |
| Fresh output on rerun | `artifacts/second-pass/` | No, git-ignored |

## Rerun

```sh
scripts/setup-dotnet.sh
scripts/second-pass
```

The runner builds the project, executes the harness, writes fresh output to `artifacts/second-pass/`, and copies the cited evidence to the tracked `artifacts/published/second-pass/`. It requires the project-local SDK at `tools/dotnet/dotnet`. The harness depends on the checked-out source tree rather than the NuGet package, so it is not part of the published NuGet artifact set, but its source and evidence are tracked in this repository.

## Assertion behavior

Every check declares an expected outcome and the harness compares the observation against it. `Main` returns `1` when any check does not match, and the runner propagates that exit status. The harness is therefore a verification gate, not a report printer: a changed observation fails the run instead of silently passing.

Exception checks assert the exact expected type rather than accepting any exception. Value checks assert the exact expected string or integer. The negative results in the next section are asserted as expected outcomes too, so a regression that introduces a framing failure fails the run.

The current run reports `checks=67 failures=0`.

## How each check reaches the code under test

The checks differ in how directly they exercise the library. This table states what each one actually runs, so no "executed" claim overstates its reach.

| Check | What executes | What it does not execute |
|---|---|---|
| Quoted local-part unescaping | `SmtpParser.TryMake` on a constructed sequence, then `Mailbox.User` and `AsAddress()` | The listener and the store callback |
| Unrecognized escape | `SmtpParser.TryMake` on a constructed sequence | The listener |
| Multi-segment `MAIL` with parameter | `SmtpParser.TryMake` on a two-segment sequence built with `ByteArraySegmentList` | The listener; a split TCP write does not by itself establish this buffer layout |
| Multi-segment verb comparison | `BuffersExtension.CaseInsensitiveStringEquals` directly, and `SmtpParser.TryMake` on a two-segment sequence | The listener |
| Authenticator overloads | `DelegatingUserAuthenticator.AuthenticateAsync` for both overloads | `AuthCommand.ExecuteAsync`, which needs a session context and a pipe |
| Shared instance disposal | `ServiceProvider.Add`, `IUserAuthenticatorFactory.CreateInstance`, and `DisposableContainer.Dispose` | A live session |
| AUTH PLAIN credential splitting | `AuthCommand.TryExtractFromBase64` invoked by reflection on a real `AuthCommand` instance, reading the resulting `_user` and `_password` fields | `AuthCommand.ExecuteAsync`; the harness does not show the credentials reaching an authenticator |
| Parser whitespace | `Token.IsWhiteSpace` | The line reader |
| Bare-LF framing | `PipeReaderExtensions.ReadLineAsync` over a chunked stream, then `SmtpParser.TryMake` on the returned line | The listener and the state machine |
| Trailing input and `MAIL` parameters | `SmtpParser.TryMake` on a constructed sequence | `MailCommand.ExecuteAsync` |
| Real read-loop framing | `PipeReaderExtensions.ReadLineAsync` and `ReadDotBlockAsync` over a chunked stream | The listener |
| Strict oversized DATA | `PipeReaderExtensions.ReadDotBlockAsync` and a following `ReadLineAsync` under a `Strict` bound | `DataCommand.ExecuteAsync`, so the swallowed reply is read from source |
| Option and endpoint defaults | `SmtpServerOptionsBuilder.Build` and `EndpointDefinitionBuilder.Build` | A running server |

## Executed observations

| Check | Input | Result |
|---|---|---|
| Quoted local-part unescaping | `MAIL FROM:<"a\r\nb"@example.com>` | `Mailbox.User` contained a real CR and LF; `AsAddress()` returned `a<CR><LF>b@example.com` |
| Quoted local-part NUL | `MAIL FROM:<"a\u0000b"@example.com>` | `Mailbox.User` contained a real NUL |
| Unrecognized escape | `MAIL FROM:<"a\qb"@example.com>` | `RegexParseException: Unrecognized escape sequence \q` |
| Unrecognized escape | `MAIL FROM:<"a\db"@example.com>` | `RegexParseException: Unrecognized escape sequence \d` |
| Multi-segment `MAIL` with parameter | `MAIL FROM:<a@b.com> SI` + `ZE=100` | `NotImplementedException` |
| Multi-segment `MAIL` with parameter | `MAIL FROM:<a@b.com> BOD` + `Y=8BITMIME` | `NotImplementedException` |
| Multi-segment `MAIL` with parameter | `MAIL FROM:<a@b.com> ` + `SMTPUTF8` | `NotImplementedException` |
| Multi-segment `MAIL` control | `MAIL FROM:<a@b.co` + `m>` | Parsed as `MAIL` |
| Single-segment `MAIL` control | `MAIL FROM:<a@b.com> SIZE=100` | Parsed with `SIZE=100` |
| Multi-segment verb comparison | `EHLO` padded to 8 KB across two segments | `IndexOutOfRangeException` |
| Multi-segment comparison, direct | 16-byte two-segment token against the 4-character `MAIL` literal | `IndexOutOfRangeException` |
| `Action` authenticator overload | user `attacker`, password `wrong-password` | `AuthenticateAsync` returned `true` |
| `Func` authenticator overload | user `attacker`, password `wrong-password` | `AuthenticateAsync` returned `false` |
| Shared instance registration | `CreateInstance` called twice | Same reference returned |
| Shared instance disposal | one `DisposableContainer` use, then a second call | `ObjectDisposedException` |
| Parser whitespace | bytes 9, 10, 11, 12, 13, 32 | All classified as whitespace |
| Bare-LF framing | `MAIL FROM:<a@b.com>\nRCPT TO:<victim@target.com>` | Parsed as one `MAIL`; trailing `RCPT` discarded |
| Trailing input on `RCPT` | `RCPT TO:<a@b.com> ORCPT=rfc822;x@y.com NOTIFY=NEVER` | Accepted; parameters dropped |
| Trailing input on `AUTH` | `AUTH PLAIN <base64> TRAILING` | Accepted |
| Trailing input on `QUIT` | `QUIT NOW` | Rejected as an unrecognized command |
| Malformed `MAIL` parameter | `MAIL FROM:<a@b.com> SIZE=99999999 =` | Accepted with an empty parameter set |
| Valueless `MAIL` parameter | `MAIL FROM:<a@b.com> SIZE` | Accepted with `SIZE` mapped to `null` |
| AUTH PLAIN field split | decoded `a\0b\0c\0d` | user `b\0c`, password `d` |
| AUTH PLAIN empty fields | decoded `\0\0` | user empty, password empty |
| Option defaults | `SmtpServerOptionsBuilder().Build()` | `Length=0`, `Handling=Ignore`, `MaxConcurrentSessions=100`, `MaxRetryCount=5`, `MaxRcptToCount=10`, `MaxAuthenticationAttempts=3`, `CommandWaitTimeout=5 min`, `ServerName=null` |
| Endpoint defaults | `EndpointDefinitionBuilder().Port(25).Build()` | `SessionTimeout=2 min`, `AuthenticationRequired=false`, `AllowUnsecureAuthentication=false`, `IsSecure=false`, `CertificateFactory=null`, `SslProtocols=Tls12` |

## Negative results

These checks did not reproduce a defect. They bound existing findings rather than refute them.

| Check | Input | Result |
|---|---|---|
| Real read loop, short line | `EHLO example.com\r\n`, 4-byte chunks | Terminator found |
| Real read loop, long line | 5 KB line, 64-byte chunks | Terminator found, length 5000 |
| Real read loop, long line | 5 KB line, 4096-byte chunks | Terminator found, length 5000 |
| Real read loop, DATA body | 20 KB body, 64-byte chunks | Terminator found, length 20000 |
| DATA terminator segmentation | `Subject: x\r\n\r\nbody\r\n.\r\n` at 1, 2, 3, 5 and 64-byte chunks | Terminator found in every case, body length 18 |
| Empty DATA body | `ByteArraySegmentList.Build` on an empty append | Zero-length sequence, no exception |
| Strict oversized DATA | 500-byte body against a 100-byte `Strict` bound | `SmtpResponseException` with `SizeLimitExceeded`; the leftover body then raised the same exception on the next command read, which is a quit-requested exception, so the session closes |

The last row matters for finding 006. `DataCommand` swallows the exception and returns `false` without writing a reply, so the client receives nothing in response to `DATA`. The session does not continue into command execution on the leftover body, because the same size check fires on the next read and closes the session. Command injection through the leftover body is therefore not established.

The 1-byte through 64-byte DATA chunk checks did not reproduce 013 because `PipeReader.Create` copies stream reads into contiguous 4 KiB memory segments rather than separate `ReadOnlySequence` segments. `BuffersExtension.TryFind` only encounters multi-segment delimiter splits when a delimiter straddles pipe segment boundaries.

## Scope notes on individual findings

- **012** — the control-character evidence above is component evidence for the existing finding. Injection is reachable only where a consumer renders the envelope address into a header, a log line, an SMTP reply or an outbound `RCPT TO:` line. No routing impact was established.
- **017** — the `NotImplementedException` path depends on the parser receiving a multi-segment sequence. The harness constructed that layout directly. It was not tested through the listener.
- **018** — `IndexOutOfRangeException` is a managed bounds exception. The runtime raises it before any read occurs, so no out-of-bounds memory read or memory disclosure is established.
- **020** — with `AuthenticationRequired=true`, `MailCommand` rejects an unauthenticated `MAIL` and returns `false`, and `SmtpSession.ExecuteAsync` does not advance to the states permitting `RCPT` and `DATA`. No authentication bypass was found. The finding is a deployment-policy and hardening risk.
- **022** — a malformed parameter loses the declared-size check, but a client can omit `SIZE` in any case, and `PipeReaderExtensions.cs:40` checks buffered bytes separately under `Strict` handling. No DATA byte-limit bypass is established.
- **023** — the AUTH PLAIN check invokes the library's own private `AuthCommand.TryExtractFromBase64` by reflection on a real `AuthCommand` instance and reads the resulting `_user` and `_password`. It does not execute `AuthCommand.ExecuteAsync`, so it does not show the credentials reaching an authenticator. Source review also shows that invalid `AUTH PLAIN` base64 writes two `535` replies (`AuthCommand.cs:122` and `:58`) without incrementing `AuthenticationAttempts`.
- **021** — the bare-LF check drives `PipeReaderExtensions.ReadLineAsync` over a chunked stream and confirms that a payload containing a bare LF between two commands is returned as one line, which `SmtpParser.TryMake` then parses as a single `MAIL`. It does not exercise the listener or the state machine.
- **024** — `SmtpSessionManager.cs:66–69` catches faults raised inside the session block and reports them through `OnSessionFaulted`, so those faults are observable. The supported issue is that the permit wait at line 48 precedes the `try`, so cancellation there skips the cleanup in the `finally`. Line 48 also passes `cancellationToken` rather than `linkedTokenSource.Token`, so `SessionTimeout` never cancels a queued permit wait.

## Source-only observations

Findings 020 and 024 rest partly on source reading rather than execution.

- `EndpointDefinitionBuilder.cs:22–29` sets `SessionTimeout` and `SupportedSslProtocols` only, so `AuthenticationRequired` keeps its default of `false`. `Protocol/MailCommand.cs:41` holds the library's only authentication check. `RcptCommand` and `DataCommand` hold none, and `StateMachine/SmtpStateTable.cs` registers `MAIL`, `RCPT` and `DATA` without an acceptance condition.
- `SmtpSessionManager.cs:48` awaits the session permit before the `try` block at line 50, while the `finally` at lines 70–77 is the only place that disposes the pipe. Line 48 also passes `cancellationToken` rather than `linkedTokenSource.Token`, so `SessionTimeout` does not cancel a queued permit wait. `SmtpSessionManager.cs:36` wraps `RunAsync` in a bare `ContinueWith` that does not propagate the antecedent exception. `Add(handle)` at line 34 publishes the handle before `CompletionTask` is assigned.
