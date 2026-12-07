# Nager.SmtpServerCore assessment context

The assessment target is the public source for NuGet 12.2.0 at commit `9b7e63fb69bc37ae340a980b02256a451b981e7a`. The library hosts a Simple Mail Transfer Protocol (SMTP) listener inside the consumer's .NET process.

## Trust boundaries

- The network listener receives untrusted connection input, SMTP commands, envelope addresses, and message bytes.
- TLS termination, authentication, and protocol state determine whether an SMTP session can accept an envelope or message.
- The consumer supplies authentication, mailbox filtering, certificate selection, and message storage policy through extension points.
- Email parsing, attachment scanning, quarantine, storage, and document processing belong to the consumer architecture.
- Message bodies, envelope addresses, credentials, and server diagnostics can carry sensitive data.

## Expected properties

- Enforce required authentication and enforce the endpoint's transport security policy before accepting protected operations.
- Keep authentication, envelope, message, cancellation, and cleanup state independent across sessions.
- Apply configured resource limits to actual work. Release connection, buffer, and consumer resources after completion, timeout, or cancellation.
- Preserve SMTP command and message boundaries. Deliver only an accepted transaction to the message store.
- Treat trace data and callbacks as sensitive integration surfaces. Keep production credentials and email content out of test evidence.

## Deployment assumptions

The proposed use is enterprise intake of financial documents and email attachments. The actual deployment architecture is unknown.

1. A public inbound listener receives unauthenticated mail from internet senders.
2. A listener behind a mail gateway receives traffic from a restricted peer set.
3. An authenticated submission listener requires encrypted transport and application-controlled sender policy.
4. An internal intake service quarantines email before isolated document processing.
