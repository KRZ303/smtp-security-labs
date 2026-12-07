"""Verify the synthetic gateway identity over server-verified implicit TLS."""
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import secrets
import select
import smtplib
import ssl
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
EVIDENCE = ROOT / "artifacts/validation"
SENDER = "sender@example.test"
RECIPIENT = "gateway@example.test"
GATEWAY = "lab-gateway"
MESSAGE = (b"From: sender@example.test\r\nTo: gateway@example.test\r\n"
           b"Subject: Gateway identity check\r\n\r\nSynthetic message.\r\n")


def verify(process, cert, password, checks, events):
    def check(condition, name):
        if not condition:
            raise AssertionError(name)
        checks.append(name)

    if not select.select([process.stdout], [], [], 12)[0]:
        raise TimeoutError("No loopback readiness event")
    ready = json.loads(process.stdout.readline())
    events.append(ready)
    check(ready["eventName"] == "ready" and ready["profile"] == "gateway-auth"
          and ready["address"] == "::1" and ready["implicitTls"]
          and ready["requireAuthentication"] and ready["libraryVersion"] == "12.2.0.0",
          "gateway-auth requires implicit TLS and SMTP AUTH on IPv6 loopback")
    context = ssl.create_default_context(cafile=str(cert))

    def connect():
        return smtplib.SMTP_SSL("::1", ready["port"], local_hostname="client.example.test",
                               timeout=5, context=context)

    def reject(client, user, supplied_password, description):
        try:
            client.login(user, supplied_password)
        except smtplib.SMTPAuthenticationError as error:
            check(error.smtp_code == 535, description)
        else:
            raise AssertionError(description)

    with connect() as client:
        check(context.check_hostname and context.verify_mode == ssl.CERT_REQUIRED
              and client.sock.getpeercert() and client.sock.version() == "TLSv1.2",
              "client verified the server certificate and the loopback address")
        check(client.ehlo()[0] == 250 and client.has_extn("auth"),
              "the TLS endpoint advertised AUTH")
        check(client.mail(SENDER)[0] == 530, "anonymous MAIL was refused with 530")
        reject(client, "unknown-gateway", password, "unknown gateway identity was refused with 535")

    with connect() as client:
        reject(client, GATEWAY, secrets.token_urlsafe(24), "wrong gateway credential was refused with 535")

    with connect() as client:
        check(client.login(GATEWAY, password)[0] == 235, "the dedicated gateway identity authenticated")
        check(client.mail(SENDER)[0] == 250, "the authenticated gateway could start a transaction")
        check(client.rcpt("other@example.test")[0] in (550, 553), "an unrelated recipient was refused")
        check(client.rcpt(RECIPIENT)[0] == 250, "the intended recipient was accepted")
        check(client.data(MESSAGE)[0] == 250, "the server acknowledged the synthetic message")


def main():
    EVIDENCE.mkdir(exist_ok=True, parents=True)
    result = {"startedUtc": datetime.now(timezone.utc).isoformat(), "checks": []}
    checks = result["checks"]
    events = []
    with tempfile.TemporaryDirectory() as work, (EVIDENCE / "gateway-identity-stderr.log").open("w") as errors:
        cert = Path(work) / "public.pem"
        password = secrets.token_urlsafe(24)
        process = subprocess.Popen(
            [ROOT / "scripts/lab-start", "gateway-auth", cert],
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=errors, text=True,
            env=dict(os.environ, SMTP_LAB_PASSWORD=password),
        )
        try:
            try:
                verify(process, cert, password, checks, events)
            finally:
                try:
                    output, _ = process.communicate(input="stop\n", timeout=12)
                except subprocess.TimeoutExpired:
                    process.kill()
                    output, _ = process.communicate()
                    result["teardownTimedOut"] = True
                result["exit"] = process.returncode
                events.extend(json.loads(line) for line in output.splitlines())
            messages = [event for event in events if event["eventName"] == "message"]
            # The callback omits the final CRLF of the DATA fixture.
            digest = hashlib.sha256(MESSAGE[:-2]).hexdigest()
            if len(messages) != 1 or not (messages[0]["secure"] and messages[0]["authenticated"]
                                        and messages[0]["recipientCount"] == 1
                                        and messages[0]["sha256"] == digest):
                raise AssertionError("Expected exactly one authenticated message with the fixture digest")
            checks.append("the store observed only the authenticated message with the fixture digest")
            stopped = events[-1]
            if process.returncode or stopped["eventName"] != "stopped" or stopped["active"] or stopped["faults"]:
                raise AssertionError("Expected graceful shutdown with zero active or faulted sessions")
            checks.append("shutdown returned zero active and faulted sessions")
        except (AssertionError, KeyError, OSError, ValueError) as error:
            result["error"] = str(error)

    result["events"] = events
    result["passed"] = "error" not in result
    result["finishedUtc"] = datetime.now(timezone.utc).isoformat()
    (EVIDENCE / "gateway-identity.json").write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps(result, indent=2))
    return int(not result["passed"])


if __name__ == "__main__":
    raise SystemExit(main())
