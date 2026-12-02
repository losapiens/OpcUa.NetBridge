using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace OpcUa.NetBridge.Tests;

[TestFixture]
public class ClientConfiguration
{
    [Test]
    public async Task CapturesOpcUaDiagnostics()
    {
        var capturedLogs = new ConcurrentBag<string>();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Trace);
            builder.AddProvider(new ListLoggerProvider(capturedLogs));
        });

        using var client = new UaClient(
            appName: "LoggingTestClient",
            serverUrl: OpcServerFixture.ServerUrl,
            namespaceIndex: 3,
            security: false,
            untrusted: true,
            loggerFactory: loggerFactory);

        await client.ConnectAsync();
        _ = await client.ReadAsync<int>("MyMeter.Test.Integer");
        await client.DisconnectAsync();

        Assert.That(capturedLogs, Is.Not.Empty, "Expected OPC UA stack diagnostics to be captured by the custom ILoggerFactory.");
    }

    private sealed class ListLoggerProvider(ConcurrentBag<string> logs) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new ListLogger(categoryName, logs);
        public void Dispose() { }
    }

    private sealed class ListLogger(string category, ConcurrentBag<string> logs) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            string entry = $"[{logLevel}] {category}: {formatter(state, exception)}";
            logs.Add(entry);
            TestContext.Out.WriteLine(entry);
        }

    }

    [Test]
    public async Task CreatesCertificateStoresInSpecifiedDirectory()
    {
        string customPkiRoot = Path.Combine(Path.GetTempPath(), $"OpcUaNetBridge_PkiTest_{Guid.NewGuid():N}");
        const string appName = "CustomPkiClient";

        try
        {
            using var client = new UaClient(
                appName: appName,
                serverUrl: OpcServerFixture.ServerUrl,
                namespaceIndex: 3,
                security: false,
                untrusted: true,
                pkiBasePath: customPkiRoot);

            await client.ConnectAsync();
            await client.DisconnectAsync();

            string expectedCertDir = Path.Combine(customPkiRoot, appName, "Certificates");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Directory.Exists(Path.Combine(expectedCertDir, "Application")), Is.True);
                Assert.That(Directory.Exists(Path.Combine(expectedCertDir, "Trusted")), Is.True);
                Assert.That(Directory.Exists(Path.Combine(expectedCertDir, "TrustedPeer")), Is.True);
                Assert.That(Directory.Exists(Path.Combine(expectedCertDir, "Rejected")), Is.True);
            }
        }
        finally
        {
            if (Directory.Exists(customPkiRoot))
            {
                Directory.Delete(customPkiRoot, recursive: true);
            }
        }
    }

}
