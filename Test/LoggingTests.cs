using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace OpcUa.NetBridge.Tests;

[TestFixture]
public class LoggingTests
{
    [Test]
    public async Task UaClient_WithCustomLoggerFactory_CapturesOpcUaDiagnostics()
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
}
