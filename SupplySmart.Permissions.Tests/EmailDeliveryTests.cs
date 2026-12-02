using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using SupplySmart.Domain.Services;

namespace SupplySmart.Tests;

public class EmailDeliveryTests
{
    [Fact]
    public async Task AlertDeliveryKeepsOtherRecipientsOutOfTheMessageHeaders()
    {
        string[] recipients = ["manager@example.test", "purchasing@example.test", "partner@example.test"];
        var (message, envelope) = await CaptureMail(service => service.SendAlertEmailAsync(recipients, "Low stock", "Please restock."));
        Assert.Equal(recipients.Order(), envelope.Order());

        var headers = message.Split("\r\n\r\n", 2)[0];
        foreach (var email in recipients)
            Assert.DoesNotContain(email, headers, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(string Message, List<string> Recipients)> CaptureMail(Func<EmailService, Task> send)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var capture = ReceiveMessage(listener, timeout.Token);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EmailSettings:Host"] = "127.0.0.1",
            ["EmailSettings:Port"] = port.ToString(),
            ["EmailSettings:BaseUrl"] = "https://supplysmart.example.test/login?team=one&next=two"
        }).Build();

        await send(new EmailService(configuration)).WaitAsync(timeout.Token);
        return await capture;
    }

    private static async Task<(string Message, List<string> Recipients)> ReceiveMessage(TcpListener listener, CancellationToken cancellationToken)
    {
        using var socket = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = socket.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true) { NewLine = "\r\n", AutoFlush = true };
        await writer.WriteLineAsync("220 localhost test SMTP");
        var message = new StringBuilder();
        var recipients = new List<string>();
        var inData = false;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (inData && line != ".")
            {
                message.Append(line.StartsWith("..") ? line[1..] : line).Append("\r\n");
                continue;
            }
            if (inData) { inData = false; await writer.WriteLineAsync("250 accepted"); }
            else if (line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
            {
                recipients.Add(line.Split('<', '>')[1]);
                await writer.WriteLineAsync("250 OK");
            }
            else if (line == "DATA") { inData = true; await writer.WriteLineAsync("354 send message"); }
            else if (line == "QUIT") { await writer.WriteLineAsync("221 goodbye"); break; }
            else await writer.WriteLineAsync("250 OK");
        }
        return (message.ToString(), recipients);
    }
}
