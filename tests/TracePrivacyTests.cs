using System;
using System.Collections.Generic;
using System.IO;
using Nager.SmtpServerCore.Mail;
using Nager.SmtpServerCore.Protocol;
using Nager.SmtpServerCore.Tracing;
using Xunit;

namespace Nager.SmtpServerCore.Tests;

public class TracePrivacyTests
{
    [Fact]
    public void TraceContainsOnlyCommandNamesAndAuthenticationMethod()
    {
        using var output = new StringWriter();
        var trace = new TracingSmtpCommandVisitor(output);
        var address = new Mailbox("fixture", "example.test");
        trace.Visit(new HeloCommand("client.example.test"));
        trace.Visit(new EhloCommand("client.example.test"));
        trace.Visit(new AuthCommand(AuthenticationMethod.Plain, "synthetic-field"));
        trace.Visit(new MailCommand(address, new Dictionary<string, string> { ["SIZE"] = "120" }));
        trace.Visit(new RcptCommand(address));
        trace.Visit(new NoopCommand());
        Assert.Equal(new[] { "HELO", "EHLO", "AUTH: Method=Plain", "MAIL", "RCPT", "NOOP" },
            output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }
}
