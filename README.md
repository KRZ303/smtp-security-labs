# Should we adopt Nager.SmtpServerCore 12.2.0?

**Target assessed:** `Nager.SmtpServerCore 12.2.0` (NuGet release of 19 June 2026, commit `9b7e63fb69bc37ae340a980b02256a451b981e7a`).

## Verdict

| Use case | Decision | Why |
|---|---|---|
| Internet-facing SMTP or public submission | **No** | Accepts TCP sockets before enforcing session limits (`005`), leaks queued sockets on shutdown (`024`), and crashes sessions on malformed or segmented commands (`017`, `018`). |
| Private receiver behind a trusted mail gateway | **Conditional yes** | Safe only if ingress is restricted to the gateway over TLS with dedicated SMTP AUTH, and your code avoids the integration traps below. |
| Gateway can deliver to storage, queue, or API | **Prefer skipping SMTP** | Delivering via Postfix, SES (S3/SQS), or Microsoft Graph removes the embedded SMTP surface completely. |

For full audit evidence, provenance, and all 25 findings (`SMTP-SEC-001`–`025`), read [SECURITY-ASSESSMENT.md](SECURITY-ASSESSMENT.md).

## Mandatory C# setup rules

Avoid these six library traps when wiring the server:

| Never do this | Do this instead | Finding |
|---|---|---|
| Call `services.AddDefaults()` | Register your own authenticator, filter, and store factories explicitly. `AddDefaults()` silently overwrites existing registrations with accept-all and discard placeholders. | `001`, `004`, `016` |
| Use `new DelegatingUserAuthenticator(Action<string, string>)` | Implement `IUserAuthenticator` or pass `Func<string, string, bool>`. The `Action` constructor accepts every password. | `016` |
| Pass an `IDisposable` instance to `services.Add(instance)` | Register a factory (`Delegating*Factory`) that creates a per-session instance, or keep shared services non-disposable. The library disposes resolved services after the first command. | `019`, `009` |
| Set `.IsSecure(true)` without a certificate | Assert a valid `X509Certificate` or `ICertificateFactory` at startup. A missing certificate silently serves plaintext. | `002` |
| Call `.MaxMessageSize(bytes)` alone or rely on defaults | Pass `MaxMessageSizeHandling.Strict` explicitly. Defaults set `Length = 0`, `Handling = Ignore`, `AuthenticationRequired = false`, and `CommandWaitTimeout` (5 min) above `SessionTimeout` (2 min). | `006`, `020`, `025` |
| Install unmodified `TracingSmtpCommandVisitor` | Omit raw command logging or apply [research/patches/trace-privacy.patch](research/patches/trace-privacy.patch). The stock visitor logs `AUTH` parameters and envelope addresses. | `003` |

### Safe baseline configuration

```csharp
ArgumentNullException.ThrowIfNull(tlsCertificate); // Fail closed (002)

var options = new SmtpServerOptionsBuilder()
    .ServerName("intake.internal")
    .CustomSmtpGreeting(ctx => $"220 {ctx.ServerOptions.ServerName} ESMTP ready") // Hide version (025)
    .Endpoint(ep => ep
        .Endpoint(new IPEndPoint(gatewayOnlyBindIp, 465))
        .Certificate(tlsCertificate)
        .SupportedSslProtocols(SslProtocols.Tls12 | SslProtocols.Tls13)
        .IsSecure(true)
        .AuthenticationRequired(true)        // Off by default (020)
        .AllowUnsecureAuthentication(false)  // Keep cleartext AUTH off (007)
        .SessionTimeout(TimeSpan.FromMinutes(2)))
    .CommandWaitTimeout(TimeSpan.FromSeconds(30)) // Must be below SessionTimeout (025)
    .MaxMessageSize(25 * 1024 * 1024, MaxMessageSizeHandling.Strict) // Default is Ignore (006)
    .MaxConcurrentSessions(16)
    .MaxRcptToCount(10)
    .MaxAuthenticationAttempts(3)
    .Build();

var services = new Nager.SmtpServerCore.ComponentModel.ServiceProvider();
// Register factories, not disposable singletons (019), and never call AddDefaults() (001, 004, 016)
services.Add(new DelegatingUserAuthenticatorFactory(_ => new GatewayAuthenticator()));
services.Add(new DelegatingMailboxFilterFactory(_ => new StrictRecipientFilter()));
services.Add(new DelegatingMessageStoreFactory(_ => new DurableQuarantineStore()));
```

In your `IMessageStore.SaveAsync` callback, persist the raw message and envelope durably before returning `SmtpResponse.Ok`, and copy borrowed bytes before returning.

## Unfixed library bugs you inherit

Configuration alone does not remove these defects in `12.2.0`. Compensate at the gateway or in your consumer code:

| Risk | Behavior in 12.2.0 | Required compensation | Finding |
|---|---|---|---|
| Control characters in envelope addresses | `Regex.Unescape` runs on quoted local parts and can place CR, LF, or NUL in `Mailbox.User`. | Normalize and restrict addresses at the gateway; reject any byte `< 32` in your filter before routing, storing, or logging. | `012` |
| Parser crashes on malformed or segmented input | Unrecognized quoted escapes (`\q`), multi-segment `MAIL` parameters, duplicate `MAIL` keys, and long multi-segment verbs drop the session without an SMTP reply. | Terminate untrusted clients at the gateway; monitor `SessionFaulted` and verify gateway retry behavior. | `015`, `017`, `018` |
| Framing and EOF edge cases | Delimiter search fails across 3+ buffer segments, bare LF is treated as parser whitespace, and buffered input is dropped if the pipe completes early. | Validate message boundaries and delivery integrity end-to-end between your actual gateway and receiver. | `013`, `014`, `021` |
| Unbounded pre-permit sockets | Connections are accepted before the concurrency semaphore, and `SessionTimeout` does not cancel queued waits; shutdown leaks queued pipes. | Enforce connection, rate, and message-size limits at the gateway and restrict network access to the gateway only. | `005`, `024` |
| `AUTH PLAIN` edge cases | Extra NUL bytes stay in the username, empty credentials reach the authenticator, and bad base64 sends two `535` replies without counting an attempt. | Reject empty credentials or NUL bytes in your authenticator; use one dedicated gateway account. | `023` |

Minor compatibility quirks behind a trusted gateway (`008` off-by-one recipient cap, `010` ASCII domain decode under `SMTPUTF8`, `011` final CRLF stripped from message bytes, `022` ignored trailing params) are not adoption blockers unless you require byte-exact archival or internationalized domains.

## Go-live checklist

Verify these five items against the deployed service before production approval:

1. **Ingress isolation:** Only the mail gateway can reach the listener port; direct clients cannot connect.
2. **Fail-closed auth over TLS:** Anonymous `MAIL` receives `530`, a wrong password receives `535`, and two sequential `AUTH` commands both succeed when the authenticator uses disposable resources (`016`, `019`, `020`).
3. **Address safety:** Quoted local parts with escapes or control bytes cannot reach your store, headers, or logs (`012`).
4. **Durable handoff:** `250 OK` is returned only after durable quarantine storage commits, and retries deduplicate safely (`004`).
5. **End-to-end gateway test:** Oversized messages, retries, and boundary framing behave cleanly through your real gateway (`006`, `013`, `014`, `017`, `018`).

## Evidence and reproduction

| Artifact | Purpose |
|---|---|
| [SECURITY-ASSESSMENT.md](SECURITY-ASSESSMENT.md) | Full 25-finding assessment, provenance, dependency audit, and acceptance criteria |
| [research/second-pass.md](research/second-pass.md) | In-process component harness (67/67 checks passing via `scripts/second-pass`) |
| [research/patches/trace-privacy.patch](research/patches/trace-privacy.patch) | Candidate trace-redaction patch (118 passed, 1 upstream skip; [MIT notice](research/patches/LICENSE-Nager.SmtpServerCore)) |
| [artifacts/published/](artifacts/published/) | Tracked logs, SARIF reports, advisory checks, and lab results |

