# Synthetic loopback lab

The host references exactly Nager.SmtpServerCore 12.2.0 for .NET 10. All five selectable profiles bind an ephemeral port on IPv6 loopback. The server prints a JSON readiness event with the port. It has no forwarding code. Its store counts recipients and hashes the received content immediately. The store intentionally discards the bytes after the callback. [Host](../lab/Program.cs) · [NuGet lock](../lab/packages.lock.json)

| Profile | Intended role | Transport used for delivery | Identity and recipient |
|---|---|---|---|
| inbound | Public receiver simulated on loopback | STARTTLS | Anonymous, inbound@example.test only |
| gateway | Private gateway handoff | Implicit TLS | Anonymous on this isolated link, gateway@example.test only |
| gateway-auth | Authenticated private gateway handoff | Implicit TLS | Dedicated lab-gateway account, gateway@example.test only |
| submission | Submission | STARTTLS | Synthetic account, submission@example.test only |
| documents | Document intake | Implicit TLS | Synthetic account, invoices@example.test only |

The client verifies an ephemeral server certificate against its IPv6 address. Private key material stays with the host object. The test driver generates a per-profile credential and writes no password to its artifacts. The synthetic MIME attachment is never executed. The fixture establishes application behavior under these settings. It does not configure a trusted production gateway or an archive.

The original `gateway` run accepted two anonymous deliveries over TLS. The supplemental `gateway-auth` run required SMTP AUTH with the dedicated account after the client verified the server certificate. Only the authorized delivery reached its callback. The 13 supplemental checks use separate evidence from the original 42. The production gateway credential, routing restrictions and durable storage require deployment testing. [Original gateway events](../artifacts/published/lab/gateway-events.json) · [Supplemental gateway result](../artifacts/published/validation/gateway-identity.json)

## Running and stopping

Run `scripts/lab-test` to restore, build, and test the four original profiles. Then run `python3 -I tests/gateway_identity.py` for the supplemental gateway identity check. Run `scripts/lab-build` before using the standalone host. Start an interactive private receiver with `scripts/lab-start gateway /tmp/lab-public.pem` using a fresh path for the public certificate. Press Return to stop it. For a background process started from this workspace, run `scripts/lab-stop <pid>`. Each restart creates fresh process state and a new certificate.

The host accepts `SMTP_LAB_MAX_BYTES` (4096–65536), `SMTP_LAB_MAX_SESSIONS` (2–8), `SMTP_LAB_COMMAND_SECONDS` (1–10), and `SMTP_LAB_SESSION_SECONDS` (4–20). The session timeout must exceed the command timeout. Authenticated profiles require a synthetic `SMTP_LAB_PASSWORD`. The server requests cancellation after 45 seconds. The launcher limits CPU time to 15 seconds and the managed heap to 128 MiB. It also sets a per-file size limit. The original suite runs two delivery clients concurrently. The gateway identity check uses three sequential sessions. These bounds describe ordinary integration testing. No resource-exhaustion campaign ran.

[Client checks](../tests/smtp_profiles.py) · [Results](../artifacts/published/lab/results.json) · [Inbound events](../artifacts/published/lab/inbound-events.json) · [Gateway events](../artifacts/published/lab/gateway-events.json) · [Submission events](../artifacts/published/lab/submission-events.json) · [Document events](../artifacts/published/lab/documents-events.json)
