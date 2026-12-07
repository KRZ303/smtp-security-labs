using Nager.SmtpServerCore;
using Nager.SmtpServerCore.Authentication;
using Nager.SmtpServerCore.ComponentModel;
using Nager.SmtpServerCore.IO;
using Nager.SmtpServerCore.Mail;
using Nager.SmtpServerCore.Protocol;
using Nager.SmtpServerCore.Text;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipelines;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

// Second-pass component verification for Nager.SmtpServerCore 12.2.0.
// Compiles the pinned sources and exercises the parser, the pipe helpers,
// the authenticator wrappers, the service provider and the option builders.
// Opens no socket, starts no listener and makes no network call.
//
// Every check declares an expected outcome. The process exits non-zero when
// any check does not match its expectation, so this harness is usable as a
// verification gate rather than a report printer.

static class Program
{
    static readonly List<string> Failures = new();
    static int _checks;

    static ReadOnlySequence<byte> Seq(params string[] parts)
    {
        var list = new ByteArraySegmentList();
        foreach (var p in parts) list.Append(Encoding.UTF8.GetBytes(p));
        return list.Build();
    }

    static string Describe(string s) =>
        s == null ? "<null>" : string.Join("", s.Select(ch => ch < 32 || ch == 127 ? $"\\x{(int)ch:X2}" : ch.ToString()));

    /// <summary>Assert that an observed outcome matches the expectation.</summary>
    static void Check(string id, bool expected, bool actual, string detail)
    {
        _checks++;
        var ok = expected == actual;
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {id}: {detail}");
        if (!ok) Failures.Add($"{id}: expected {expected}, observed {actual}. {detail}");
    }

    /// <summary>Assert on a value that must equal a known expectation.</summary>
    static void CheckEqual(string id, string expected, string actual)
    {
        _checks++;
        var ok = expected == actual;
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {id}: expected=\"{expected}\" observed=\"{actual}\"");
        if (!ok) Failures.Add($"{id}: expected \"{expected}\", observed \"{actual}\"");
    }

    /// <summary>Assert on an integer value that must equal a known expectation.</summary>
    static void CheckEqual(string id, int expected, int actual)
    {
        _checks++;
        var ok = expected == actual;
        Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {id}: expected={expected} observed={actual}");
        if (!ok) Failures.Add($"{id}: expected {expected}, observed {actual}");
    }

    /// <summary>Run an action and assert the exact exception type it raises.</summary>
    static void CheckThrows<TExpected>(string id, Action action) where TExpected : Exception
    {
        _checks++;
        try
        {
            action();
            Console.WriteLine($"[FAIL] {id}: expected {typeof(TExpected).Name}, no exception raised");
            Failures.Add($"{id}: expected {typeof(TExpected).Name}, no exception raised");
        }
        catch (Exception ex)
        {
            var ok = ex is TExpected;
            Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] {id}: expected {typeof(TExpected).Name}, observed {ex.GetType().Name}: {ex.Message}");
            if (!ok) Failures.Add($"{id}: expected {typeof(TExpected).Name}, observed {ex.GetType().Name}: {ex.Message}");
        }
    }

    static SmtpCommand ParseOrNull(ReadOnlySequence<byte> buf)
    {
        var parser = new SmtpParser(new SmtpCommandFactory());
        return parser.TryMake(ref buf, out var c, out _) ? c : null;
    }

    static async Task<int> Main()
    {
        Console.WriteLine("=== Nager.SmtpServerCore 12.2.0 second-pass component verification ===");
        Console.WriteLine("=== in-process only: no socket, no listener, no network ===\n");

        // ---------- A: quoted local-part control characters (finding 012) ----------
        Console.WriteLine("--- A: quoted local-part control characters ---");
        foreach (var (label, line, expectCtl) in new (string, string, bool)[]
        {
            ("CR/LF", "MAIL FROM:<\"a\\r\\nb\"@example.com>", true),
            ("NUL", "MAIL FROM:<\"a\\u0000b\"@example.com>", true),
            ("plain control", "MAIL FROM:<\"ab\"@example.com>", false),
        })
        {
            var cmd = ParseOrNull(Seq(line));
            var user = (cmd as MailCommand)?.Address?.User;
            var hasCtl = user != null && user.Any(c => c < 32 || c == 127);
            Check($"A/{label}", expectCtl, hasCtl, $"User=\"{Describe(user)}\" AsAddress=\"{Describe((cmd as MailCommand)?.Address?.AsAddress())}\"");
        }

        // ---------- B: unrecognized escape raises out of the parser (finding 017) ----------
        Console.WriteLine("\n--- B: unrecognized escape raises out of the parser ---");
        foreach (var line in new[] { "MAIL FROM:<\"a\\qb\"@example.com>", "MAIL FROM:<\"a\\db\"@example.com>", "MAIL FROM:<\"a\\wb\"@example.com>" })
        {
            CheckThrows<RegexParseException>($"B/{line}", () => ParseOrNull(Seq(line)));
        }

        // ---------- C: multi-segment MAIL with ESMTP parameter (finding 017) ----------
        Console.WriteLine("\n--- C: multi-segment MAIL with ESMTP parameter ---");
        foreach (var (label, parts) in new (string, string[])[]
        {
            ("SIZE=100", new[] { "MAIL FROM:<a@b.com> SI", "ZE=100" }),
            ("BODY=8BITMIME", new[] { "MAIL FROM:<a@b.com> BOD", "Y=8BITMIME" }),
            ("SMTPUTF8", new[] { "MAIL FROM:<a@b.com> ", "SMTPUTF8" }),
        })
        {
            CheckThrows<NotImplementedException>($"C/2seg/{label}", () => ParseOrNull(Seq(parts)));
        }
        // controls: same lines as one segment must parse; a parameterless 2-segment line must parse
        foreach (var (label, parts) in new (string, string[])[]
        {
            ("SIZE=100 1seg", new[] { "MAIL FROM:<a@b.com> SIZE=100" }),
            ("BODY=8BITMIME 1seg", new[] { "MAIL FROM:<a@b.com> BODY=8BITMIME" }),
            ("SMTPUTF8 1seg", new[] { "MAIL FROM:<a@b.com> SMTPUTF8" }),
            ("no-param 2seg", new[] { "MAIL FROM:<a@b.co", "m>" }),
        })
        {
            _checks++;
            var cmd = ParseOrNull(Seq(parts));
            var ok = cmd is MailCommand;
            Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] C/control/{label}: parsed={ok} cmd={cmd?.Name}");
            if (!ok) Failures.Add($"C/control/{label}: expected a MAIL command");
        }

        // ---------- D: multi-segment verb comparison (finding 018) ----------
        Console.WriteLine("\n--- D: multi-segment verb comparison ---");
        {
            // Span<char> cannot be captured by a lambda, so assert inline.
            _checks++;
            var token = Seq("MAILXXXX", "YYYYYYYY");
            Span<char> match = new[] { 'M', 'A', 'I', 'L' };
            try
            {
                token.CaseInsensitiveStringEquals(ref match);
                Console.WriteLine("[FAIL] D/direct: expected IndexOutOfRangeException, no exception raised");
                Failures.Add("D/direct: expected IndexOutOfRangeException, no exception raised");
            }
            catch (Exception ex)
            {
                var ok = ex is IndexOutOfRangeException;
                Console.WriteLine($"[{(ok ? "PASS" : "FAIL")}] D/direct: expected IndexOutOfRangeException, observed {ex.GetType().Name}");
                if (!ok) Failures.Add($"D/direct: expected IndexOutOfRangeException, observed {ex.GetType().Name}");
            }

            CheckThrows<IndexOutOfRangeException>("D/parser EHLO 8KB 2seg",
                () => ParseOrNull(Seq("EHLO" + new string('A', 4092), new string('A', 4092))));
        }

        // ---------- E: authenticator overloads (finding 016) ----------
        Console.WriteLine("\n--- E: DelegatingUserAuthenticator overloads ---");
        {
            var actionAuth = new DelegatingUserAuthenticator((user, pass) => { });
            var r1 = await actionAuth.AuthenticateAsync(null, "attacker", "wrong-password", CancellationToken.None);
            Check("E/Action overload", true, r1, "Action<string,string> overload result for wrong password");

            var funcAuth = new DelegatingUserAuthenticator((user, pass) => false);
            var r2 = await funcAuth.AuthenticateAsync(null, "attacker", "wrong-password", CancellationToken.None);
            Check("E/Func overload", false, r2, "Func<string,string,bool> overload result for wrong password");
        }

        // ---------- F: shared instance disposal (finding 019) ----------
        Console.WriteLine("\n--- F: Add(T) shared instance + DisposableContainer ---");
        {
            var sp = new ServiceProvider();
            var probe = new DisposableAuthenticator();
            sp.Add((IUserAuthenticator)probe);

            var f = (IUserAuthenticatorFactory)sp.GetService(typeof(IUserAuthenticatorFactory));
            var a = f.CreateInstance(null);
            var b = f.CreateInstance(null);
            Check("F/same reference", true, ReferenceEquals(a, b), "CreateInstance returns the same object twice");

            using (var c = new DisposableContainer<IUserAuthenticator>(a)) { }
            Check("F/disposed", true, probe.Disposed, "shared instance disposed after one DisposableContainer use");
            CheckThrows<ObjectDisposedException>("F/second call",
                () => b.AuthenticateAsync(null, "u", "p", CancellationToken.None).GetAwaiter().GetResult());
        }

        // ---------- G: AUTH PLAIN credential splitting via AuthCommand (finding 023) ----------
        // Invokes the library's own private TryExtractFromBase64 so the real
        // splitting code runs, rather than replicating the pattern.
        Console.WriteLine("\n--- G: AUTH PLAIN credential splitting via AuthCommand ---");
        foreach (var (label, decoded, expectUser, expectPass) in new (string, string, string, string)[]
        {
            ("authzid present", "authzid\0user\0pass", "user", "pass"),
            ("no authzid", "\0user\0pass", "user", "pass"),
            ("three separators", "a\0b\0c\0d", "b\0c", "d"),
            ("empty fields", "\0\0", "", ""),
        })
        {
            var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(decoded));
            var cmd = new AuthCommand(AuthenticationMethod.Plain, b64);
            var mi = typeof(AuthCommand).GetMethod("TryExtractFromBase64", BindingFlags.NonPublic | BindingFlags.Instance);
            var ok = (bool)mi.Invoke(cmd, new object[] { b64 });
            var user = (string)typeof(AuthCommand).GetField("_user", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(cmd);
            var pass = (string)typeof(AuthCommand).GetField("_password", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(cmd);
            Check($"G/{label}/extracted", true, ok, $"TryExtractFromBase64 returned {ok}");
            CheckEqual($"G/{label}/user", Describe(expectUser), Describe(user));
            CheckEqual($"G/{label}/pass", Describe(expectPass), Describe(pass));
        }

        // ---------- H: parser whitespace classification (finding 021) ----------
        Console.WriteLine("\n--- H: parser whitespace classification ---");
        foreach (var b in new byte[] { 9, 10, 11, 12, 13, 32 })
            Check($"H/byte{b}", true, Token.IsWhiteSpace(b), $"IsWhiteSpace({b})");
        Check("H/byte65", false, Token.IsWhiteSpace(65), "IsWhiteSpace(65) is not whitespace");

        // ---------- I: bare-LF framing through the real read loop (finding 021) ----------
        Console.WriteLine("\n--- I: bare-LF framing through the real read loop ---");
        {
            // One payload containing a bare LF between two commands, terminated by CRLF.
            var payload = "MAIL FROM:<a@b.com>\nRCPT TO:<victim@target.com>\r\n";
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(payload), 8);
            var reader = PipeReader.Create(stream, new StreamPipeReaderOptions(bufferSize: 4096, minimumReadSize: 1));
            string line = null;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            await reader.ReadLineAsync(b => { line = StringUtil.Create(b, Encoding.UTF8); return Task.CompletedTask; },
                new MaxMessageSizeOptions(), cts.Token);
            var containsBoth = line != null && line.Contains("MAIL FROM") && line.Contains("RCPT TO");
            Check("I/one line", true, containsBoth, $"read loop returned a single line: \"{Describe(line)}\"");

            var cmd = ParseOrNull(Seq(line ?? ""));
            Check("I/parses as MAIL", true, cmd is MailCommand, $"parsed command={cmd?.Name}");
        }

        // ---------- J: trailing input acceptance (finding 022) ----------
        Console.WriteLine("\n--- J: trailing input acceptance ---");
        foreach (var (label, line, expectOk) in new (string, string, bool)[]
        {
            ("RCPT with DSN params", "RCPT TO:<a@b.com> ORCPT=rfc822;x@y.com NOTIFY=NEVER", true),
            ("AUTH with trailing", "AUTH PLAIN AGFAbWJsAGJ1bABiYXI= TRAILING", true),
            ("QUIT with trailing", "QUIT NOW", false),
        })
        {
            var cmd = ParseOrNull(Seq(line));
            Check($"J/{label}", expectOk, cmd != null, $"parsed={cmd != null} cmd={cmd?.Name}");
        }

        // ---------- K: MAIL parameter handling (finding 022) ----------
        Console.WriteLine("\n--- K: MAIL parameter handling ---");
        foreach (var (label, line, expectCount, expectSize) in new (string, string, int, string)[]
        {
            ("malformed trailing", "MAIL FROM:<a@b.com> SIZE=99999999 =", 0, null),
            ("valueless SIZE", "MAIL FROM:<a@b.com> SIZE", 1, null),
            ("valid SIZE", "MAIL FROM:<a@b.com> SIZE=100", 1, "100"),
        })
        {
            var cmd = ParseOrNull(Seq(line)) as MailCommand;
            CheckEqual($"K/{label}/count", expectCount, cmd?.Parameters.Count ?? -1);
            if (expectSize != null)
                CheckEqual($"K/{label}/size", expectSize, cmd?.Parameters.TryGetValue("SIZE", out var v) == true ? v : "<absent>");
            else if (label == "valueless SIZE")
                Check("K/valueless SIZE/null", true, cmd?.Parameters.TryGetValue("SIZE", out var nv) == true && nv == null, "SIZE maps to null");
        }

        // ---------- L: real read loop, CRLF framing (negative result) ----------
        Console.WriteLine("\n--- L: real ReadLineAsync framing (expected: no defect) ---");
        foreach (var (label, payload, chunk, expectLen) in new (string, string, int, int)[]
        {
            ("short line 4B", "EHLO example.com\r\n", 4, 16),
            ("5KB 64B", new string('A', 5000) + "\r\n", 64, 5000),
            ("5KB 4096B", new string('A', 5000) + "\r\n", 4096, 5000),
        })
        {
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(payload), chunk);
            var reader = PipeReader.Create(stream, new StreamPipeReaderOptions(bufferSize: 4096, minimumReadSize: 1));
            int len = -1; string err = null;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            try { await reader.ReadLineAsync(b => { len = (int)b.Length; return Task.CompletedTask; }, new MaxMessageSizeOptions(), cts.Token); }
            catch (Exception ex) { err = ex.GetType().Name; }
            Check($"L/{label}", true, err == null && len == expectLen, $"terminator found={err == null} length={len} expected={expectLen} err={err ?? "-"}");
        }

        // ---------- M: real read loop, dot-block framing (negative result) ----------
        Console.WriteLine("\n--- M: real ReadDotBlockAsync framing (expected: no defect) ---");
        foreach (var chunk in new[] { 1, 2, 3, 5, 64 })
        {
            var payload = "Subject: x\r\n\r\nbody\r\n.\r\n";
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(payload), chunk);
            var reader = PipeReader.Create(stream, new StreamPipeReaderOptions(bufferSize: 4096, minimumReadSize: 1));
            int len = -1; string err = null;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try { await reader.ReadDotBlockAsync(b => { len = (int)b.Length; return Task.CompletedTask; }, new MaxMessageSizeOptions(), cts.Token); }
            catch (Exception ex) { err = ex.GetType().Name; }
            Check($"M/chunk{chunk}", true, err == null && len == 18, $"terminator found={err == null} length={len} err={err ?? "-"}");
        }

        // ---------- N: empty DATA body (negative result) ----------
        Console.WriteLine("\n--- N: empty DATA body (expected: no defect) ---");
        {
            var list = new ByteArraySegmentList();
            var empty = new ReadOnlySequence<byte>(Array.Empty<byte>());
            list.Append(ref empty);
            _checks++;
            try
            {
                var b = list.Build();
                Console.WriteLine($"[PASS] N/Build: length={b.Length}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FAIL] N/Build: {ex.GetType().Name}");
                Failures.Add($"N/Build: unexpected {ex.GetType().Name}");
            }
        }

        // ---------- O: Strict oversized DATA (bounds finding 006) ----------
        Console.WriteLine("\n--- O: Strict oversized DATA ---");
        {
            var body = new string('X', 500) + "\r\nRCPT TO:<smuggled@evil.test>\r\nDATA\r\ninjected\r\n.\r\n";
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(body), 64);
            var reader = PipeReader.Create(stream, new StreamPipeReaderOptions(bufferSize: 4096, minimumReadSize: 1));
            var opts = new MaxMessageSizeOptions(MaxMessageSizeHandling.Strict, 100);
            var threw = false;
            try { await reader.ReadDotBlockAsync(b => Task.CompletedTask, opts, CancellationToken.None); }
            catch (SmtpResponseException) { threw = true; }
            Check("O/throws SizeLimitExceeded", true, threw, "ReadDotBlockAsync raised SmtpResponseException under Strict");

            var nextThrew = false;
            using var cts2 = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try { await reader.ReadLineAsync(b => Task.CompletedTask, opts, cts2.Token); }
            catch (SmtpResponseException) { nextThrew = true; }
            Check("O/next read also throws", true, nextThrew,
                "the same size check fires on the next command read, so the session closes and no command executes on the leftover body");
        }

        // ---------- P: option and endpoint defaults (findings 020, 025) ----------
        Console.WriteLine("\n--- P: option and endpoint defaults ---");
        {
            var o = new SmtpServerOptionsBuilder().Build();
            var e = new EndpointDefinitionBuilder().Port(25).Build();
            Check("P/size Length", true, o.MaxMessageSizeOptions.Length == 0, $"Length={o.MaxMessageSizeOptions.Length}");
            Check("P/size Handling", true, o.MaxMessageSizeOptions.Handling == MaxMessageSizeHandling.Ignore, $"Handling={o.MaxMessageSizeOptions.Handling}");
            Check("P/command timeout unreachable", true, o.CommandWaitTimeout > e.SessionTimeout,
                $"CommandWaitTimeout={o.CommandWaitTimeout} > SessionTimeout={e.SessionTimeout}");
            Check("P/ServerName null", true, o.ServerName == null, $"ServerName={o.ServerName ?? "<null>"}");
            Check("P/AuthenticationRequired", true, e.AuthenticationRequired == false, $"AuthenticationRequired={e.AuthenticationRequired}");
            Check("P/AllowUnsecureAuthentication", true, e.AllowUnsecureAuthentication == false, $"AllowUnsecureAuthentication={e.AllowUnsecureAuthentication}");
            Check("P/SslProtocols", true, e.SupportedSslProtocols == System.Security.Authentication.SslProtocols.Tls12, $"SslProtocols={e.SupportedSslProtocols}");
        }

        Console.WriteLine($"\n=== checks={_checks} failures={Failures.Count} ===");
        if (Failures.Count > 0)
        {
            Console.WriteLine("\nFAILED CHECKS:");
            foreach (var f in Failures) Console.WriteLine($"  - {f}");
            return 1;
        }
        Console.WriteLine("All checks matched their expected outcomes.");
        return 0;
    }

    sealed class DisposableAuthenticator : IUserAuthenticator, IDisposable
    {
        public bool Disposed;
        public void Dispose() { Disposed = true; }
        public Task<bool> AuthenticateAsync(ISessionContext c, string u, string p, CancellationToken t)
        {
            if (Disposed) throw new ObjectDisposedException(nameof(DisposableAuthenticator));
            return Task.FromResult(false);
        }
    }

    sealed class ChunkedStream : Stream
    {
        readonly byte[] _data; readonly int _chunk; int _pos;
        public ChunkedStream(byte[] data, int chunk) { _data = data; _chunk = chunk; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => _data.Length;
        public override long Position { get => _pos; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_pos >= _data.Length) return 0;
            var n = Math.Min(Math.Min(_chunk, count), _data.Length - _pos);
            Array.Copy(_data, _pos, buffer, offset, n);
            _pos += n;
            return n;
        }
        public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException();
        public override void SetLength(long v) => throw new NotSupportedException();
        public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
    }
}
