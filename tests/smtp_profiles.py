"""Normal SMTP integration checks against the four local consumer profiles."""
import concurrent.futures
import datetime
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
import time

root = Path(__file__).resolve().parents[1]
out = root / "artifacts/lab"
out.mkdir(exist_ok=True, parents=True)
recipients = {"inbound": "inbound@example.test", "gateway": "gateway@example.test",
              "submission": "submission@example.test", "documents": "invoices@example.test"}
results = {"startedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "profiles": {}}

def check(ok, description, checks):
    if not ok:
        raise AssertionError(description)
    checks.append(description)

def profile_test(profile):
    checks = []
    result = {"checks": checks}
    results["profiles"][profile] = result
    implicit = profile in ("gateway", "documents")
    authenticated = profile in ("submission", "documents")
    with tempfile.TemporaryDirectory() as work:
        cert = Path(work) / "public.pem"
        password = secrets.token_urlsafe(24)
        with (out / f"{profile}-stderr.log").open("w") as errors:
            proc = subprocess.Popen([root / "scripts/lab-start", profile, cert], stdin=subprocess.PIPE,
                                    stdout=subprocess.PIPE, stderr=errors, text=True,
                                    env=dict(os.environ, SMTP_LAB_PASSWORD=password))
            events = []
            try:
                if not select.select([proc.stdout], [], [], 12)[0]:
                    raise TimeoutError("No loopback readiness event")
                ready = json.loads(proc.stdout.readline())
                events.append(ready)
                check(ready["eventName"] == "ready" and ready["address"] == "::1",
                      "listener bound to IPv6 loopback", checks)
                port = ready["port"]
                context = ssl.create_default_context(cafile=str(cert))
                def connect():
                    options = dict(host="::1", port=port, local_hostname="client.example.test", timeout=5)
                    if implicit:
                        return smtplib.SMTP_SSL(**options, context=context)
                    return smtplib.SMTP(**options)
                def secure(client):
                    client.ehlo()
                    if not implicit:
                        client.starttls(context=context)
                        client.ehlo()
                with connect() as client:
                    assert client.ehlo()[0] == 250
                    if not implicit:
                        check("auth" not in client.esmtp_features and client.has_extn("starttls"),
                              "plaintext greeting offers STARTTLS and omits AUTH", checks)
                    secure(client)
                    result["tls"] = client.sock.version()
                    check(context.check_hostname and client.sock.getpeercert() and not client.has_extn("starttls"),
                          "encrypted session validates certificate and address", checks)
                    check(client.has_extn("auth") == authenticated, "AUTH advertisement matches profile", checks)
                    if authenticated:
                        check(client.mail("sender@example.test")[0] == 530,
                              "unauthenticated sender rejected", checks)
                        try:
                            client.auth("PLAIN", lambda: "\0lab-user\0synthetic-incorrect")
                        except smtplib.SMTPAuthenticationError as error:
                            check(error.smtp_code == 535, "invalid login rejected", checks)
                        else:
                            raise AssertionError("Invalid login succeeded")
                def delivery(index):
                    with connect() as client:
                        secure(client)
                        if authenticated:
                            client.login("lab-user", password)
                        sender, dest = "sender@example.test", recipients[profile]
                        # Check the documented SIZE declaration and a normal transaction reset.
                        assert client.mail(sender, options=[f"SIZE={ready['maxBytes'] + 1}"])[0] == 552
                        assert client.mail(sender)[0] == 250
                        assert client.rcpt(dest)[0] == 250
                        assert client.rset()[0] == 250
                        assert client.mail(sender)[0] == 250
                        assert client.rcpt("other@example.test")[0] in (550, 553)
                        assert client.rcpt(dest)[0] == 250
                        message = (f"From: {sender}\r\nTo: {dest}\r\nSubject: fixture {index}\r\n"
                                   "MIME-Version: 1.0\r\nContent-Type: application/octet-stream\r\n"
                                   "Content-Disposition: attachment; filename=sample.bin\r\n"
                                   "Content-Transfer-Encoding: base64\r\n\r\nU1lOVEhFVElD\r\n").encode()
                        assert client.data(message)[0] == 250
                        assert client.noop()[0] == 250
                        return message
                start = time.monotonic()
                with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
                    messages = list(pool.map(delivery, range(2)))
                result["twoDeliveryElapsedMs"] = round((time.monotonic() - start) * 1000, 2)
                checks.append("oversized SIZE declarations were refused before DATA")
                checks.append("RSET allowed a fresh transaction on the same connection")
                checks.append("two sessions completed allowed deliveries after rejecting an unrelated recipient")
            finally:
                try:
                    if profile == "gateway" and proc.poll() is None:
                        subprocess.run([root / "scripts/lab-stop", str(proc.pid)], check=True, timeout=3)
                        rest, _ = proc.communicate(timeout=12)
                    else:
                        rest, _ = proc.communicate(input="stop\n", timeout=12)
                except (subprocess.TimeoutExpired, subprocess.CalledProcessError, BrokenPipeError):
                    if proc.poll() is None:
                        proc.kill()
                    rest, _ = proc.communicate()
                    result["teardownError"] = True
                events.extend(json.loads(line) for line in rest.splitlines() if line)
                (out / f"{profile}-events.json").write_text(json.dumps(events, indent=2) + "\n")
                result["exit"] = proc.returncode
            stored = [e for e in events if e["eventName"] == "message"]
            check(len(stored) == 2 and all(e["secure"] and e["authenticated"] == authenticated
                                           and e["recipientCount"] == 1 for e in stored),
                  "store observed correct per-session TLS, identity and recipient count", checks)
            # DATA excludes the CRLF which starts the end marker in this implementation.
            expected = {hashlib.sha256(m[:-2]).hexdigest() for m in messages}
            check(expected == {e["sha256"] for e in stored}, "independent synthetic body digests matched", checks)
            check("teardownError" not in result and proc.returncode == 0 and events[-1]["eventName"] == "stopped" and
                  events[-1]["faults"] == 0 and events[-1]["active"] == 0,
                  "graceful stop returned active sessions to zero", checks)

failed = False
for profile in recipients:
    try:
        profile_test(profile)
    except Exception as error:
        failed = True
        results["profiles"][profile]["error"] = f"{type(error).__name__}: {error}"
results["passed"] = not failed
results["finishedUtc"] = datetime.datetime.now(datetime.timezone.utc).isoformat()
(out / "results.json").write_text(json.dumps(results, indent=2) + "\n")
print(json.dumps(results, indent=2))
raise SystemExit(int(failed))
