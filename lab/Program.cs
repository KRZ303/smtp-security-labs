using System.Buffers;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Nager.SmtpServerCore;
using Nager.SmtpServerCore.Authentication;
using Nager.SmtpServerCore.Mail;
using Nager.SmtpServerCore.Net;
using Nager.SmtpServerCore.Protocol;
using Nager.SmtpServerCore.Storage;
using ServiceProvider = Nager.SmtpServerCore.ComponentModel.ServiceProvider;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: SmtpLab <inbound|gateway|gateway-auth|submission|documents> <public-cert.pem>");
    return 2;
}

var profileName = args[0];
var profile = profileName switch
{
    "inbound" => new Profile(false, false, "inbound@example.test"),
    "gateway" => new Profile(true, false, "gateway@example.test"),
    "gateway-auth" => new Profile(true, true, "gateway@example.test", "lab-gateway"),
    "submission" => new Profile(false, true, "submission@example.test"),
    "documents" => new Profile(true, true, "invoices@example.test"),
    _ => throw new ArgumentException("Unknown lab profile.")
};
var maxBytes = ReadLimit("SMTP_LAB_MAX_BYTES", 16384, 4096, 65536);
var maxSessions = ReadLimit("SMTP_LAB_MAX_SESSIONS", 4, 2, 8);
var commandSeconds = ReadLimit("SMTP_LAB_COMMAND_SECONDS", 2, 1, 10);
var sessionSeconds = ReadLimit("SMTP_LAB_SESSION_SECONDS", 12, 4, 20);
if (sessionSeconds <= commandSeconds)
    throw new ArgumentException("The session timeout must exceed the command timeout.");

using var key = RSA.Create(2048);
var request = new CertificateRequest("CN=smtp.lab.test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
var names = new SubjectAlternativeNameBuilder();
names.AddIpAddress(IPAddress.IPv6Loopback);
request.CertificateExtensions.Add(names.Build());
request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
request.CertificateExtensions.Add(new X509KeyUsageExtension(
    X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
    new OidCollection { new("1.3.6.1.5.5.7.3.1") }, false));
using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1));
File.WriteAllText(args[1], certificate.ExportCertificatePem());

var options = new SmtpServerOptionsBuilder()
    .ServerName("smtp.lab.test")
    .Endpoint(endpoint => endpoint.Endpoint(new IPEndPoint(IPAddress.IPv6Loopback, 0))
        .Certificate(certificate)
        .SupportedSslProtocols(SslProtocols.Tls12)
        .IsSecure(profile.ImplicitTls)
        .AuthenticationRequired(profile.RequireAuthentication)
        .AllowUnsecureAuthentication(false)
        .SessionTimeout(TimeSpan.FromSeconds(sessionSeconds)))
    .CommandWaitTimeout(TimeSpan.FromSeconds(commandSeconds))
    .MaxMessageSize(maxBytes, MaxMessageSizeHandling.Strict)
    .MaxConcurrentSessions(maxSessions)
    .MaxRcptToCount(2)
    .MaxAuthenticationAttempts(2)
    .MaxRetryCount(3)
    .Build();

var listeners = new EndpointListenerFactory();
listeners.EndpointStarted += (_, args) =>
{
    var local = (IPEndPoint)args.LocalEndPoint;
    Diagnostics.Write(new
    {
        eventName = "ready", profile = profileName, address = local.Address.ToString(), local.Port,
        maxBytes, maxSessions, commandSeconds, sessionSeconds, profile.ImplicitTls, profile.RequireAuthentication,
        libraryVersion = typeof(SmtpServer).Assembly.GetName().Version?.ToString()
    });
};

var services = new ServiceProvider();
services.Add(listeners);
services.Add(new RecipientFilter(profile.Recipient));
services.Add(new DiscardStore(maxBytes));
if (profile.RequireAuthentication)
{
    var password = Environment.GetEnvironmentVariable("SMTP_LAB_PASSWORD");
    if (string.IsNullOrEmpty(password))
        throw new ArgumentException("Set SMTP_LAB_PASSWORD to a generated synthetic value.");
    services.Add(new LabAuthenticator(profile.AuthenticationUser, password));
}

using var process = Process.GetCurrentProcess();
using var server = new SmtpServer(options, services);
using var runtime = new CancellationTokenSource(TimeSpan.FromSeconds(45));
int started = 0, active = 0, peak = 0, completed = 0, cancelled = 0, faults = 0;
var sessionCounts = new object();
server.SessionCreated += (_, _) =>
{
    lock (sessionCounts)
    {
        started++;
        active++;
        peak = Math.Max(peak, active);
    }
};
server.SessionCompleted += (_, _) =>
{
    lock (sessionCounts)
    {
        active--;
        completed++;
    }
};
server.SessionCancelled += (_, _) =>
{
    lock (sessionCounts)
    {
        active--;
        cancelled++;
    }
};
server.SessionFaulted += (_, args) =>
{
    lock (sessionCounts)
        faults++;
    Diagnostics.Write(new { eventName = "fault", exception = args.Exception.GetType().Name });
};

var running = server.StartAsync(runtime.Token);
var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using var termination = PosixSignalRegistration.Create(PosixSignal.SIGTERM, signal =>
{
    signal.Cancel = true;
    stop.TrySetResult();
});
_ = Task.Run(() =>
{
    if (Console.ReadLine() is not null)
        stop.TrySetResult();
});
if (await Task.WhenAny(running, stop.Task) == stop.Task)
    server.Shutdown();
await running.WaitAsync(TimeSpan.FromSeconds(50));
process.Refresh();
Diagnostics.Write(new
{
    eventName = "stopped", started, active, peak, completed, cancelled, faults,
    cpuMs = process.TotalProcessorTime.TotalMilliseconds,
    rssBytes = process.WorkingSet64
});
return faults == 0 ? 0 : 1;

static int ReadLimit(string name, int fallback, int min, int max)
{
    var value = Environment.GetEnvironmentVariable(name);
    if (value is null)
        return fallback;
    if (int.TryParse(value, out var limit) && limit >= min && limit <= max)
        return limit;
    throw new ArgumentException($"{name} must be between {min} and {max}.");
}

internal sealed record Profile(
    bool ImplicitTls, bool RequireAuthentication, string Recipient, string AuthenticationUser = "lab-user");

internal sealed class RecipientFilter(string recipient) : MailboxFilter
{
    public override Task<bool> CanDeliverToAsync(
        ISessionContext context, IMailbox to, IMailbox from, CancellationToken cancellationToken) =>
        Task.FromResult(string.Equals(to.AsAddress(), recipient, StringComparison.OrdinalIgnoreCase));
}

internal sealed class LabAuthenticator(string expectedUser, string password) : UserAuthenticator
{
    private readonly byte[] passwordHash = SHA256.HashData(Encoding.UTF8.GetBytes(password));

    public override Task<bool> AuthenticateAsync(
        ISessionContext context, string user, string password, CancellationToken cancellationToken)
    {
        var matches = CryptographicOperations.FixedTimeEquals(
            passwordHash, SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        return Task.FromResult(context.Pipe.IsSecure && user == expectedUser && matches);
    }
}

internal sealed class DiscardStore(int maxBytes) : MessageStore
{
    public override Task<SmtpResponse> SaveAsync(
        ISessionContext context, IMessageTransaction transaction, ReadOnlySequence<byte> buffer,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (buffer.Length > maxBytes)
            return Task.FromResult(SmtpResponse.SizeLimitExceeded);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var segment in buffer)
            hash.AppendData(segment.Span);
        Diagnostics.Write(new
        {
            eventName = "message", bytes = buffer.Length, sha256 = Convert.ToHexStringLower(hash.GetHashAndReset()),
            recipientCount = transaction.To.Count, secure = context.Pipe.IsSecure,
            authenticated = context.Authentication.IsAuthenticated
        });
        return Task.FromResult(SmtpResponse.Ok);
    }
}

internal static class Diagnostics
{
    public static void Write<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value,
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
}
