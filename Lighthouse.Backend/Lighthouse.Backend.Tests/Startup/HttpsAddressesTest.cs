using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace Lighthouse.Backend.Tests.Startup
{
    /// <summary>
    /// Which addresses Lighthouse opens for the settings an operator writes. Each test starts the real web
    /// server. The addresses it reports are the ones an operator would see, while underneath each of them
    /// listens on a free local port, so no test needs 5000, 5001 or 443 to be available.
    /// </summary>
    [TestFixture]
    public partial class HttpsAddressesTest
    {
        private const string HttpsIsOff =
            "HTTPS is off because no certificate is configured. Set Certificate:Path to turn it on, "
            + "or put a reverse proxy with HTTPS in front of Lighthouse.";

        private const string Password = "correct horse battery staple";

        private string certificateFolder = string.Empty;
        private OwnCertificate ownCertificate = null!;
        private OwnCertificate protectedCertificate = null!;

        [OneTimeSetUp]
        public void MakeTheCertificates()
        {
            certificateFolder = Directory.CreateTempSubdirectory("lighthouse-https-").FullName;
            ownCertificate = OwnCertificate.MakeIn(certificateFolder, "own.pfx", null);
            protectedCertificate = OwnCertificate.MakeIn(certificateFolder, "protected.pfx", Password);
        }

        [OneTimeTearDown]
        public void RemoveTheCertificates()
        {
            Directory.Delete(certificateFolder, recursive: true);
        }

        private static IEnumerable<TestCaseData> AddressesWithoutACertificate()
        {
            yield return Addresses("no address", [], "http://localhost:5000");

            yield return Addresses("urls",
                [("urls", "http://localhost:8080;https://localhost:8443")],
                "http://localhost:8080");
            yield return Addresses("ports",
                [("http_ports", "8080"), ("https_ports", "8443")],
                "http://[::]:8080");

            yield return Addresses("only an HTTPS endpoint",
                [("Kestrel:Endpoints:Secure:Url", "https://localhost:8443")],
                "http://localhost:5000");
            yield return Addresses("only an HTTPS url, in capitals",
                [("urls", "HTTPS://localhost:8443")],
                "http://localhost:5000");
            yield return Addresses("only an HTTPS port",
                [("https_ports", "8443")],
                "http://localhost:5000");
        }

        [TestCaseSource(nameof(AddressesWithoutACertificate))]
        public async Task NoCertificate_OpensHttpOnlyAndSaysHttpsIsOff((string, string)[] addresses, string httpAddress)
        {
            await using var lighthouse = await StartLighthouse(addresses);

            await ThenItRunsOverHttpOnly(lighthouse, httpAddress);
        }

        [TestCase("Dockerfile", "http://[::]:80")]
        [TestCase("chart/templates/configmap.yaml", "http://[::]:8080")]
        public async Task TheImageAndTheChart_OpenOnlyTheirHttpPort(string packagingFile, string httpAddress)
        {
            var settings = WebServerSettingsIn(packagingFile);
            Assert.That(settings.Select(setting => setting.Value), Has.Some.StartsWith("https://"),
                $"{packagingFile} names no HTTPS address, so this test would not show that the address opens nothing.");

            await using var lighthouse = await StartLighthouse(settings);

            await ThenItRunsOverHttpOnly(lighthouse, httpAddress);
        }

        [Test]
        public void TheShippedSettings_NameNoCertificate()
        {
            var shipped = new ConfigurationBuilder()
                .AddJsonFile(ShippedFile("Lighthouse.Backend/Lighthouse.Backend/appsettings.json"))
                .Build();

            Assert.That(shipped["Certificate:Path"], Is.Null.Or.Empty,
                "The shipped settings name a certificate. Lighthouse ships none, so a new install would point at a file it does not have.");
        }

        [TestCase("examples/sqlite/run.bat")]
        [TestCase("examples/postgres/docker-compose.yml")]
        public void AnExampleWithoutACertificate_MapsOnlyTheHttpPort(string example)
        {
            var text = File.ReadAllText(ShippedFile(example));
            var containerPorts = PortMapping().Matches(text).Select(match => match.Groups["container"].Value).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CertificateSetting().Matches(text), Is.Empty,
                    $"{example} configures a certificate, but Lighthouse ships none, so it would name a file the user does not have.");
                Assert.That(containerPorts, Does.Contain("80"), $"{example} must make Lighthouse reachable over HTTP.");
                Assert.That(containerPorts, Does.Not.Contain("443"),
                    $"{example} maps a host port to the HTTPS port, where nothing answers without a certificate.");
            }
        }

        [Test]
        public async Task HttpsThatIsOff_StaysOffWhenTheSettingsAreReloaded()
        {
            var settingsFile = Path.Combine(certificateFolder, "appsettings.json");
            await File.WriteAllTextAsync(settingsFile, """
                { "Kestrel": { "Endpoints": {
                    "Web": { "Url": "http://localhost:8080" },
                    "Secure": { "Url": "https://localhost:8443" } } } }
                """);
            await using var lighthouse = await StartLighthouseIn("Production", settings => settings.AddJsonFile(settingsFile));

            lighthouse.ReloadTheSettings();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.PortsOpenedSoFar, Is.EqualTo([8080]),
                    "Lighthouse rewrites its settings file when the log level changes. That must not open HTTPS without a certificate.");
                Assert.That(lighthouse.ProblemsOfTheWebServer, Is.Empty,
                    "The web server must not try to open HTTPS either; without a certificate it fails and reports a problem.");
                Assert.That(await lighthouse.AnswerFrom("http://localhost:8080"), Is.EqualTo(RunningLighthouse.Answer),
                    "HTTP must keep answering after the reload.");
            }
        }

        private static IEnumerable<TestCaseData> AddressesWithAnOwnCertificate()
        {
            yield return Addresses("endpoints",
                [("Kestrel:Endpoints:Web:Url", "http://localhost:8080"), ("Kestrel:Endpoints:Secure:Url", "https://localhost:8443")],
                "http://localhost:8080", "https://localhost:8443");
            yield return Addresses("urls",
                [("urls", "http://localhost:8080;https://localhost:8443")],
                "http://localhost:8080", "https://localhost:8443");
            yield return Addresses("ports",
                [("http_ports", "8080"), ("https_ports", "8443")],
                "http://[::]:8080", "https://[::]:8443");
            yield return Addresses("no address", [], "http://localhost:5000", "https://localhost:5001");
        }

        [TestCaseSource(nameof(AddressesWithAnOwnCertificate))]
        public async Task OwnCertificate_AnswersOverHttpsBesideHttp((string, string)[] addresses, string httpAddress, string httpsAddress)
        {
            await using var lighthouse = await StartLighthouse([("Certificate:Path", ownCertificate.Path), .. addresses]);

            await ThenItAnswersOverHttpsBesideHttp(lighthouse, httpAddress, httpsAddress, ownCertificate);
        }

        [Test]
        public async Task OwnCertificateWithAPassword_AnswersOverHttps()
        {
            await using var lighthouse = await StartLighthouse(
                ("Certificate:Path", protectedCertificate.Path),
                ("Certificate:Password", Password),
                ("urls", "https://localhost:8443"));

            await ThenItAnswersWith(lighthouse, "https://localhost:8443", protectedCertificate);
        }

        private static IEnumerable<TestCaseData> AddressesWithoutHttps()
        {
            yield return Addresses("endpoint", [("Kestrel:Endpoints:Web:Url", "http://localhost:8080")], "http://localhost:8080");
            yield return Addresses("urls", [("urls", "http://localhost:8080")], "http://localhost:8080");
            yield return Addresses("port", [("http_ports", "8080")], "http://[::]:8080");
        }

        [TestCaseSource(nameof(AddressesWithoutHttps))]
        public async Task OwnCertificateAndOnlyAnHttpAddress_OpensNoOtherAddress((string, string)[] addresses, string httpAddress)
        {
            await using var lighthouse = await StartLighthouse([("Certificate:Path", ownCertificate.Path), .. addresses]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EqualTo([httpAddress]),
                    "The operator chose the addresses, so Lighthouse must not open another one.");
                ThenItDoesNotSayThatHttpsIsOff(lighthouse);
            }
        }

        [Test]
        public async Task CertificateForEveryAddressOfTheWebServer_AnswersOverHttpsBesideHttp()
        {
            await using var lighthouse = await StartLighthouse(
                ("Kestrel:Certificates:Default:Path", protectedCertificate.Path),
                ("Kestrel:Certificates:Default:Password", Password),
                ("urls", "http://localhost:8080;https://localhost:8443"));

            await ThenItAnswersOverHttpsBesideHttp(
                lighthouse, "http://localhost:8080", "https://localhost:8443", protectedCertificate);
        }

        [Test]
        public async Task CertificateForEveryAddressOfTheWebServerButNoAddress_OpensNoHttpsAddress()
        {
            await using var lighthouse = await StartLighthouse(
                ("Kestrel:Certificates:Default:Path", protectedCertificate.Path),
                ("Kestrel:Certificates:Default:Password", Password));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EqualTo(["http://localhost:5000"]),
                    "The web server's own settings are left to the web server, so Lighthouse adds no address to them.");
                ThenItDoesNotSayThatHttpsIsOff(lighthouse);
            }
        }

        [Test]
        public async Task CertificateOnSomeHttpsAddresses_ClosesOnlyTheOneWithoutACertificate()
        {
            await using var lighthouse = await StartLighthouse(
                ("Kestrel:Endpoints:Web:Url", "http://localhost:8080"),
                ("Kestrel:Endpoints:WithoutOne:Url", "https://localhost:8443"),
                ("Kestrel:Endpoints:WithItsOwn:Url", "https://localhost:8444"),
                ("Kestrel:Endpoints:WithItsOwn:Certificate:Path", protectedCertificate.Path),
                ("Kestrel:Endpoints:WithItsOwn:Certificate:Password", Password),
                ("Kestrel:Endpoints:WithOnePerHostName:Url", "https://localhost:8445"),
                ("Kestrel:Endpoints:WithOnePerHostName:Sni:localhost:Certificate:Path", ownCertificate.Path));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    lighthouse.Addresses,
                    Is.EquivalentTo(["http://localhost:8080", "https://localhost:8444", "https://localhost:8445"]),
                    "Only the HTTPS address without a certificate may stay closed; the others work today and must keep working.");
                await ThenItAnswersWith(lighthouse, "https://localhost:8444", protectedCertificate);
                await ThenItAnswersWith(lighthouse, "https://localhost:8445", ownCertificate);
                ThenItDoesNotSayThatHttpsIsOff(lighthouse);
            }
        }

        // Whether HTTPS opens here depends on the machine having an ASP.NET dev certificate. What holds on
        // every machine is that the start succeeds and that the log tells the truth about the outcome.
        [Test]
        public async Task DevelopmentWithoutACertificate_StartsAndTheLogMatchesWhatOpened()
        {
            await using var lighthouse = await StartLighthouseIn(
                "Development", [("urls", "http://localhost:8080;https://localhost:8443")]);

            var httpsOpened = lighthouse.Addresses.Contains("https://localhost:8443");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Does.Contain("http://localhost:8080"));
                Assert.That(lighthouse.Said(HttpsIsOff), Is.Not.EqualTo(httpsOpened),
                    $"HTTPS opened: {httpsOpened}. The log must say that HTTPS is off exactly when no HTTPS address opened.");
            }
        }

        private static TestCaseData Addresses(string name, (string, string)[] settings, params string[] opened) =>
            new TestCaseData((object?[])[settings, .. opened]).SetArgDisplayNames(name);

        private static async Task ThenItRunsOverHttpOnly(RunningLighthouse lighthouse, string httpAddress)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EqualTo([httpAddress]),
                    "Without a certificate only HTTP may open. HTTPS has nothing to prove who it is, and the HTTP address must stay as it was.");
                Assert.That(lighthouse.SaidAtInformation(HttpsIsOff), Is.True,
                    $"The start-up log must tell the operator once that HTTPS is off and how to turn it on. It said: {lighthouse.WholeLog}");
                Assert.That(await lighthouse.AnswerFrom(httpAddress), Is.EqualTo(RunningLighthouse.Answer),
                    "Lighthouse must stay reachable over HTTP.");
            }
        }

        private static async Task ThenItAnswersOverHttpsBesideHttp(
            RunningLighthouse lighthouse, string httpAddress, string httpsAddress, OwnCertificate certificate)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EquivalentTo([httpAddress, httpsAddress]),
                    "A usable certificate must open HTTPS beside HTTP, and nothing else.");
                Assert.That(await lighthouse.AnswerFrom(httpAddress), Is.EqualTo(RunningLighthouse.Answer),
                    "Turning HTTPS on must not take HTTP away.");
                await ThenItAnswersWith(lighthouse, httpsAddress, certificate);
                ThenItDoesNotSayThatHttpsIsOff(lighthouse);
            }
        }

        private static async Task ThenItAnswersWith(RunningLighthouse lighthouse, string httpsAddress, OwnCertificate certificate)
        {
            Assert.That(await lighthouse.AnswerFrom(httpsAddress, certificate), Is.EqualTo(RunningLighthouse.Answer),
                $"{httpsAddress} must answer with the certificate the operator configured for it.");
        }

        private static void ThenItDoesNotSayThatHttpsIsOff(RunningLighthouse lighthouse)
        {
            Assert.That(lighthouse.Said(HttpsIsOff), Is.False,
                "A certificate is configured, so the log must not say that there is none.");
        }

        private static Task<RunningLighthouse> StartLighthouse(params (string Name, string Value)[] settings) =>
            StartLighthouseIn("Production", settings);

        private static Task<RunningLighthouse> StartLighthouseIn(string environment, (string Name, string Value)[] settings) =>
            StartLighthouseIn(environment, configuration => configuration.AddInMemoryCollection(
                settings.Select(setting => KeyValuePair.Create(setting.Name, (string?)setting.Value))));

        // The web server is set up with the same call the real application makes, so it reads the same settings.
        private static async Task<RunningLighthouse> StartLighthouseIn(string environment, Action<IConfigurationBuilder> addSettings)
        {
            var log = new CapturedLogMessages();
            var ports = new FreeLocalPorts();
            var webServerLog = new RecordingLoggerFactory("Microsoft.AspNetCore.Server.Kestrel");

            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = environment });
            addSettings(builder.Configuration);
            builder.WebHost.UseKestrel((context, options) =>
                options.Configure(context.Configuration.GetSection("Kestrel"), reloadOnChange: true));

            builder.Services.AddSingleton<ILoggerFactory>(webServerLog);
            builder.Services.RemoveAll<IConnectionListenerFactory>();
            builder.Services.RemoveAll<IMultiplexedConnectionListenerFactory>();
            builder.Services.AddSingleton<SocketTransportFactory>();
            builder.Services.AddSingleton<IConnectionListenerFactory>(services =>
                new ListensOnFreeLocalPorts(services.GetRequiredService<SocketTransportFactory>(), ports));

            await using var logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(log).CreateLogger();
            Backend.Program.ConfigureHttps(builder, logger);

            var app = builder.Build();
            app.Run(context => context.Response.WriteAsync(RunningLighthouse.Answer));

            Assert.That(async () => await app.StartAsync(), Throws.Nothing, "Lighthouse must start with these settings.");

            return new RunningLighthouse(app, log, ports, webServerLog);
        }

        [GeneratedRegex("""^\s*(?:ENV\s+)?(?<name>(?:Kestrel|Certificate)__\w+)\s*[=:]\s*"?(?<value>[^"\r\n]*)"?\s*$""",
            RegexOptions.Multiline | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex WebServerSetting();

        [GeneratedRegex(@"Certificates?(__|:)", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex CertificateSetting();

        [GeneratedRegex(@"\b\d+:(?<container>\d+)\b", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex PortMapping();

        private static (string Name, string Value)[] WebServerSettingsIn(string packagingFile) =>
        [
            .. WebServerSetting().Matches(File.ReadAllText(ShippedFile(packagingFile)))
                .Select(match => (match.Groups["name"].Value.Replace("__", ":", StringComparison.Ordinal), match.Groups["value"].Value)),
        ];

        private static string ShippedFile(string relativePath)
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory?.Parent, Is.Not.Null, $"Lighthouse.sln was not found, so {relativePath} cannot be read.");

            return Path.Combine(directory!.Parent!.FullName, relativePath);
        }

        private sealed record OwnCertificate(string Path, string Thumbprint)
        {
            public static OwnCertificate MakeIn(string folder, string fileName, string? password)
            {
                using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
                var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256);
                var now = DateTimeOffset.UtcNow;
                using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));

                var path = System.IO.Path.Combine(folder, fileName);
                File.WriteAllBytes(path, certificate.Export(X509ContentType.Pfx, password));

                return new OwnCertificate(path, certificate.Thumbprint);
            }
        }

        private sealed class RunningLighthouse(
            WebApplication app, CapturedLogMessages log, FreeLocalPorts ports, RecordingLoggerFactory webServerLog) : IAsyncDisposable
        {
            public const string Answer = "Lighthouse answers";

            public string[] Addresses { get; } = [.. app.Urls];

            public string WholeLog => string.Join(" | ", log.AtOrAbove(LogEventLevel.Verbose));

            public IReadOnlyCollection<int> PortsOpenedSoFar => ports.Requested;

            public IReadOnlyList<string> ProblemsOfTheWebServer => webServerLog.Warnings;

            // The web server applies a reload before this returns, so there is nothing to wait for.
            public void ReloadTheSettings() => ((IConfigurationRoot)app.Configuration).Reload();

            public bool Said(string message) => log.ContainsMessageFragment(message);

            public bool SaidAtInformation(string message) => log.At(LogEventLevel.Information).Count(line => line == message) == 1;

            public async Task<string> AnswerFrom(string address, OwnCertificate? expected = null)
            {
                using var handler = new SocketsHttpHandler { ConnectCallback = ConnectToTheFreePortBehind };
                handler.SslOptions.RemoteCertificateValidationCallback = (_, served, _, _) =>
                    served is X509Certificate2 certificate && certificate.Thumbprint == expected?.Thumbprint;
                using var client = new HttpClient(handler);

                try
                {
                    return await client.GetStringAsync(new Uri(address.Replace("[::]", "localhost", StringComparison.Ordinal)));
                }
                catch (HttpRequestException exception)
                {
                    return $"no answer: {exception.Message} {exception.InnerException?.Message}";
                }
            }

            public async ValueTask DisposeAsync() => await app.DisposeAsync();

            private async ValueTask<Stream> ConnectToTheFreePortBehind(
                SocketsHttpConnectionContext context, CancellationToken cancellationToken)
            {
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(ports.Behind(context.DnsEndPoint.Port), cancellationToken);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }
        }

        private sealed class FreeLocalPorts
        {
            private readonly ConcurrentDictionary<int, IPEndPoint> actualByRequestedPort = new();

            public IReadOnlyCollection<int> Requested => [.. actualByRequestedPort.Keys.Order()];

            public void Remember(EndPoint requested, EndPoint actual) =>
                actualByRequestedPort.TryAdd(((IPEndPoint)requested).Port, (IPEndPoint)actual);

            public IPEndPoint Behind(int requestedPort) =>
                actualByRequestedPort.TryGetValue(requestedPort, out var actual)
                    ? actual
                    : throw new HttpRequestException($"nothing listens on port {requestedPort}");
        }

        private sealed class ListensOnFreeLocalPorts(SocketTransportFactory sockets, FreeLocalPorts ports) : IConnectionListenerFactory
        {
            public async ValueTask<IConnectionListener> BindAsync(EndPoint endpoint, CancellationToken cancellationToken = default)
            {
                var listener = await sockets.BindAsync(new IPEndPoint(IPAddress.Loopback, 0), cancellationToken);
                ports.Remember(endpoint, listener.EndPoint);

                return new ReportsTheRequestedAddress(endpoint, listener);
            }
        }

        private sealed class ReportsTheRequestedAddress(EndPoint requested, IConnectionListener listener) : IConnectionListener
        {
            public EndPoint EndPoint => requested;

            public ValueTask<ConnectionContext?> AcceptAsync(CancellationToken cancellationToken = default) =>
                listener.AcceptAsync(cancellationToken);

            public ValueTask UnbindAsync(CancellationToken cancellationToken = default) => listener.UnbindAsync(cancellationToken);

            public ValueTask DisposeAsync() => listener.DisposeAsync();
        }
    }
}
