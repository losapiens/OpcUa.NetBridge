using Opc.Ua;
using Opc.Ua.Configuration;
using Opc.Ua.Server;

namespace OpcUa.NetBridge.Tests;

// This attribute tells NUnit to execute this fixture BEFORE any tests run within this namespace
[SetUpFixture]
public class OpcServerFixture
{
    private MyCustomServer _server;

    // Static property to expose the server endpoint to your test classes
    public static string ServerUrl { get; private set; } = string.Empty;

    [OneTimeSetUp]
    public async Task StartOpcServerBeforeAllTests()
    {
        var telemetry = DefaultTelemetry.Create(builder => { });

        _server = new MyCustomServer(telemetry);

        // 1. Define the path pointing to our copied XML configuration template
        string configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OpcServerTest.xml");

        if (!File.Exists(configFilePath))
        {
            throw new FileNotFoundException($"[FIXTURE] Critical template missing: {configFilePath}. Ensure Copy to Output Directory is active!");
        }

        ApplicationInstance application = new ApplicationInstance(telemetry)
        {
            ApplicationName = "OpcUaNetBridgeTestServer",
            ApplicationType = ApplicationType.Server
        };

        // This populates application.ApplicationConfiguration automatically
        var appConfig = await application.LoadApplicationConfigurationAsync(configFilePath, false);

        string pkiRoot = Path.Combine(Path.GetTempPath(), "OpcUaNetBridgeTestServer", "pki");

        appConfig.SecurityConfiguration.ApplicationCertificate ??= new CertificateIdentifier();
        appConfig.SecurityConfiguration.ApplicationCertificate.StoreType = CertificateStoreType.Directory;
        appConfig.SecurityConfiguration.ApplicationCertificate.StorePath = Path.Combine(pkiRoot, "own");

        appConfig.SecurityConfiguration.TrustedPeerCertificates.StoreType = CertificateStoreType.Directory;
        appConfig.SecurityConfiguration.TrustedPeerCertificates.StorePath = Path.Combine(pkiRoot, "trusted");

        appConfig.SecurityConfiguration.TrustedIssuerCertificates.StoreType = CertificateStoreType.Directory;
        appConfig.SecurityConfiguration.TrustedIssuerCertificates.StorePath = Path.Combine(pkiRoot, "issuers");

        appConfig.SecurityConfiguration.RejectedCertificateStore ??= new CertificateStoreIdentifier();
        appConfig.SecurityConfiguration.RejectedCertificateStore.StoreType = CertificateStoreType.Directory;
        appConfig.SecurityConfiguration.RejectedCertificateStore.StorePath = Path.Combine(pkiRoot, "rejected");

        // 4. Asynchronously validate the complete profile context layout
        await appConfig.ValidateAsync(ApplicationType.Server);

        // 5. Ensure a valid application instance certificate exists in the store
        await application.CheckApplicationInstanceCertificatesAsync(silent: true, lifeTimeInMonths: 120);

        // 1. Force the server to blindly trust and accept ANY certificate, ignoring verification errors
        appConfig.CertificateManager.AcceptError = (_, _) => true;

        // 6. FIX FOR CONNECTION REFUSED: Start the server using the instance orchestrator
        // This officially opens raw TCP sockets on port 48400 and links them to our MyCustomServer
        await application.StartAsync(_server);

        ServerUrl = appConfig.ServerConfiguration is { BaseAddresses: [var firstAddress, ..] }
            ? firstAddress
            : throw new InvalidOperationException("[FIXTURE] No BaseAddresses found in the appconfig.xml profile!");

        // Give the operating system network loopback a brief moment (1 second) to fully bind and open port 48400
        await Task.Delay(1000);

        Console.WriteLine($"[FIXTURE] OPC-UA Server successfully started and listening on {ServerUrl}  via XML Context Profile.");
    }



    /*
            [OneTimeSetUp]
            public async Task StartOpcServerBeforeAllTests()
            {
                // 1. Initialize the official OPC Foundation StandardServer instance
                _server = new();

                // 2. Build a minimal, unsecured configuration optimized for local integration testing
                var config = new ApplicationConfiguration
                {
                    ApplicationName = "NUnitTestServer",
                    ApplicationType = ApplicationType.Server,
                    ServerConfiguration = new ServerConfiguration
                    {
                        BaseAddresses = { ServerUrl },
                        SecurityPolicies = { new ServerSecurityPolicy { SecurityMode = MessageSecurityMode.None } }
                    },
                    SecurityConfiguration = new SecurityConfiguration { AutoAcceptUntrustedCertificates = true }
                };

                // 3. Asynchronously validate the server configuration layout
                await config.ValidateAsync(ApplicationType.Server);

                // 4. Asynchronously launch the OPC-UA stack in memory (returns a Task, which can be awaited)
                await _server.StartAsync(config);

                Console.WriteLine($"[FIXTURE] OPC-UA Server successfully started on {ServerUrl} with injected Node Manager.");
            }
    */
    [OneTimeTearDown]
    public void StopOpcServerAfterAllTests()
    {
        // 5. Tear down and dispose of the server resources once all unit tests have completed
        if (_server != null)
        {
            _server.StopAsync().GetAwaiter().GetResult();
            _server.Dispose();
            Console.WriteLine("[FIXTURE] OPC-UA Server gracefully stopped.");
        }
    }
}

// Explicitly inherit from StandardServer to leverage the framework's native factory method
public class MyCustomServer(ITelemetryContext telemetry) : StandardServer(telemetry)
{
    protected override ValueTask<IMasterNodeManager> CreateMasterNodeManagerAsync(
        IServerInternal server,
        ApplicationConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        AddNodeManager(new TestNodeManagerFactory());
        return base.CreateMasterNodeManagerAsync(server, configuration, cancellationToken);
    }

    //Explicitly supply product metadata properties to the engine hierarchy
    protected override ServerProperties LoadServerProperties()
    {
        return new ServerProperties
        {
            ManufacturerName = "YourCompany",
            ProductName = "NUnitTestServer",
            ProductUri = "http://yourcompany.com",
            SoftwareVersion = "1.0.0",
            BuildNumber = "1",
            BuildDate = DateTime.UtcNow
        };
    }
}
