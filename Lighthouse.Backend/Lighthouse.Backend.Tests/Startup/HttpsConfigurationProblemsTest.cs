using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Lighthouse.Backend.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace Lighthouse.Backend.Tests.Startup
{
    /// <summary>
    /// What Lighthouse does with HTTPS settings that are wrong, or that an earlier version left behind: when it
    /// refuses to start, when it starts anyway, and what it tells the operator.
    /// </summary>
    [TestFixture]
    public class HttpsConfigurationProblemsTest
    {
        private const string HttpsIsOff =
            "HTTPS is off because no certificate is configured. Set Certificate:Path to turn it on, "
            + "or put a reverse proxy with HTTPS in front of Lighthouse.";

        private const string SigningInNeedsHttps = "Signing in from another machine needs HTTPS.";

        private const string TheKeyIsPublic =
            "HTTPS uses the certificate that earlier versions of Lighthouse shipped. Its private key is public, "
            + "so this connection is not protected. Replace it with your own certificate.";

        private const string HowToCorrectIt =
            ". Correct Certificate:Path and Certificate:Password, or remove both to run without HTTPS.";

        private const string OldDefaultPath = "certs/LighthouseCert.pfx";

        private const string PasswordOfTheFile = "horse battery staple";
        private const string ConfiguredPassword = "nobody may read this";

        private const string HttpAddress = "http://localhost:8080";
        private const string HttpsAddress = "https://localhost:8443";

        private static readonly (string, string) BothAddresses = ("urls", $"{HttpAddress};{HttpsAddress}");

        private static readonly string[] HostSettingsForAddresses = ["urls", "http_ports", "https_ports", "preferHostingUrls"];

        private string installation = string.Empty;

        // Kept by the test, because a refused start leaves nothing else to ask.
        private CapturedLogMessages log = new();

        [SetUp]
        public void MakeAnInstallation()
        {
            installation = Directory.CreateTempSubdirectory("lighthouse-https-problems-").FullName;
            log = new CapturedLogMessages();
        }

        [TearDown]
        public void RemoveTheInstallation()
        {
            Directory.Delete(installation, recursive: true);
        }

        private static IEnumerable<UnusableCertificate> UnusableCertificates()
        {
            yield return new("no file", _ => { }, ConfiguredPassword);
            yield return AFolderInPlaceOfTheFile();
            yield return new("a file that holds something else", path => File.WriteAllText(path, "not a certificate"), ConfiguredPassword);
            yield return WithAWrongPassword();
            yield return new("a password that is not configured", path => MakeCertificate(path, PasswordOfTheFile).Dispose(), null);
            yield return WithoutItsPrivateKey();
        }

        [TestCaseSource(nameof(UnusableCertificates))]
        public async Task OwnCertificateThatCannotBeUsed_StopsTheStartAndNamesTheFileAndTheReason(UnusableCertificate certificate)
        {
            var settings = Configure(certificate, OwnPath);

            var refusal = await RefusalToStart([.. settings, BothAddresses]);

            ThenItNamesTheFileAndTheReasonButNotThePassword(refusal, OwnPath);
        }

        [Test]
        public async Task EachReasonACertificateCannotBeUsed_ReadsDifferently()
        {
            var reasons = new List<(string Name, string Reason)>();
            foreach (var certificate in UnusableCertificates())
            {
                reasons.Add((certificate.Name, await ReasonFor(certificate)));
            }

            Assert.That(reasons.Select(refused => refused.Reason), Is.Unique,
                "An operator has to see from the reason what to correct, so two different mistakes must not read the same: "
                + string.Join(" | ", reasons));
        }

        // The web server itself has no objection here, because it would never use the certificate.
        [Test]
        public async Task OwnCertificateThatCannotBeUsed_StopsTheStartAlsoWhenNoHttpsAddressIsConfigured()
        {
            var settings = Configure(WithoutItsPrivateKey(), OwnPath);

            var refusal = await RefusalToStart([.. settings, ("urls", HttpAddress)]);

            ThenItNamesTheFileAndTheReasonButNotThePassword(refusal, OwnPath);
        }

        [Test]
        public async Task OwnCertificateThatCannotBeUsed_StopsTheStartAlsoInDevelopment()
        {
            var refusal = await RefusalToStart([("Certificate:Path", OwnPath), BothAddresses], "Development");

            ThenItNamesTheFileAndTheReasonButNotThePassword(refusal, OwnPath);
        }

        [TestCase("certs/LighthouseCert.pfx.bak")]
        [TestCase("certs/MyLighthouseCert.pfx")]
        [TestCase("tls/LighthouseCert.pfx")]
        [TestCase("mycerts/LighthouseCert.pfx")]
        public async Task PathThatOnlyResemblesTheOldDefault_IsAnOwnCertificateAndStopsTheStart(string path)
        {
            var refusal = await RefusalToStart([("Certificate:Path", path), BothAddresses]);

            Assert.That(ReasonIn(refusal, path), Is.Not.Empty);
        }

        private static IEnumerable<UnusableCertificate> UnusableAtTheOldDefaultPath()
        {
            yield return AFolderInPlaceOfTheFile();
            yield return WithAWrongPassword();
        }

        [TestCaseSource(nameof(UnusableAtTheOldDefaultPath))]
        public async Task SomethingUnusableAtTheOldDefaultPath_StopsTheStartLikeAnyOther(UnusableCertificate certificate)
        {
            var path = PathOfTheOldDefault();
            var settings = Configure(certificate, path);

            var refusal = await RefusalToStart([.. settings, BothAddresses]);

            ThenItNamesTheFileAndTheReasonButNotThePassword(refusal, path);
        }

        [TestCase(OldDefaultPath, null)]
        [TestCase(OldDefaultPath, "a password that was left behind")]
        [TestCase("/app/certs/LighthouseCert.pfx", null)]
        [TestCase(@"certs\LighthouseCert.pfx", null)]
        [TestCase("Certs/lighthousecert.PFX", null)]
        public async Task OldDefaultWithoutItsFile_RunsOverHttpOnlyAndSaysHttpsIsOff(string path, string? password)
        {
            Assert.That(File.Exists(path), Is.False, $"{Path.GetFullPath(path)} exists, so this test would not show a missing file.");

            await using var lighthouse = await StartLighthouse(
                [("Certificate:Path", path), .. PasswordSetting(password), BothAddresses]);

            ThenItRunsOverHttpOnly(lighthouse, HttpAddress, HttpsIsOff);
        }

        [Test]
        public async Task OldDefaultWithoutItsFileAndNoAddress_OpensOnlyTheHttpDefault()
        {
            var path = PathOfTheOldDefault();

            await using var lighthouse = await StartLighthouse([("Certificate:Path", path)]);

            ThenItRunsOverHttpOnly(lighthouse, "http://localhost:5000", HttpsIsOff);
        }

        [Test]
        public async Task OldDefaultWithoutItsFile_LeavesTheCertificateOfTheWebServerInUse()
        {
            MakeCertificate(OwnPath, PasswordOfTheFile).Dispose();

            await using var lighthouse = await StartLighthouse(
            [
                ("Certificate:Path", PathOfTheOldDefault()),
                ("Kestrel:Certificates:Default:Path", OwnPath),
                ("Kestrel:Certificates:Default:Password", PasswordOfTheFile),
                BothAddresses,
            ]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EquivalentTo([HttpAddress, HttpsAddress]),
                    "The old setting counts as no certificate, so the one the web server has must keep HTTPS open.");
                Assert.That(lighthouse.Said(HttpsIsOff), Is.False, "HTTPS is on, so the log must not say that it is off.");
            }
        }

        private static IEnumerable<TestCaseData> HttpsAddressesInEachPlace()
        {
            yield return Addresses("endpoints",
                [("Kestrel:Endpoints:Web:Url", HttpAddress), ("Kestrel:Endpoints:Secure:Url", HttpsAddress)],
                HttpAddress, HttpsAddress);
            yield return Addresses("urls", [BothAddresses], HttpAddress, HttpsAddress);
            yield return Addresses("ports", [("http_ports", "8080"), ("https_ports", "8443")], "http://[::]:8080", "https://[::]:8443");
        }

        [TestCaseSource(nameof(HttpsAddressesInEachPlace))]
        public async Task OldCertificateThatIsStillThere_KeepsHttpsOpenAndWarnsOnce((string, string)[] addresses, string[] opened)
        {
            using var published = MakeCertificate(PathOfTheOldDefault(), ConfiguredPassword);

            await using var lighthouse = await StartLighthouse(
                [("Certificate:Path", PathOfTheOldDefault()), .. PasswordSetting(ConfiguredPassword), .. addresses], ListOf(published));

            using (Assert.EnterMultipleScope())
            {
                ThenHttpsIsOpenWithAWarning(lighthouse, opened);
                ThenThePasswordIsNotInTheLog();
            }
        }

        [TestCase("Production")]
        [TestCase("Development")]
        public async Task OldCertificateUnderAnotherName_StillWarns(string environment)
        {
            using var published = MakeCertificate(OwnPath);

            await using var lighthouse = await StartLighthouse(
                [("Certificate:Path", OwnPath), BothAddresses], ListOf(published), environment);

            ThenHttpsIsOpenWithAWarning(lighthouse, [HttpAddress, HttpsAddress]);
        }

        // The certificate that was shipped expired long ago, and installs use it all the same.
        [TestCase("Production")]
        [TestCase("Development")]
        public async Task OldCertificateThatIsStillThere_IsTheOneThatAnswersAlthoughItExpired(string environment)
        {
            using var published = MakeCertificate(PathOfTheOldDefault(), expiresInDays: -30);

            await using var lighthouse = await StartLighthouse(
                [("Certificate:Path", PathOfTheOldDefault()), ("urls", "https://127.0.0.1:0")],
                ListOf(published),
                environment,
                onARealPort: true);

            Assert.That(await ThumbprintServedAt(lighthouse.Addresses.Single()), Is.EqualTo(published.Thumbprint),
                "An update must not take HTTPS away from an install that still has the old certificate.");
        }

        private static IEnumerable<TestCaseData> AddressesThatDoNotUseTheOldCertificate()
        {
            yield return Addresses("no address", [], "http://localhost:5000");
            yield return Addresses("only HTTP", [("urls", HttpAddress)], HttpAddress);
        }

        [TestCaseSource(nameof(AddressesThatDoNotUseTheOldCertificate))]
        public async Task OldCertificateThatNoAddressUses_OpensNoHttpsAndSaysNothingUntrue((string, string)[] addresses, string[] opened)
        {
            using var published = MakeCertificate(PathOfTheOldDefault());

            await using var lighthouse = await StartLighthouse(
                [("Certificate:Path", PathOfTheOldDefault()), .. addresses], ListOf(published));

            ThenOnlyTheseAreOpenAndTheLogSaysNothingUntrue(lighthouse, opened);
        }

        [Test]
        public async Task OldCertificateBesideAnAddressWithItsOwn_DoesNotWarn()
        {
            using var published = MakeCertificate(PathOfTheOldDefault());
            MakeCertificate(OwnPath).Dispose();

            await using var lighthouse = await StartLighthouse(
            [
                ("Certificate:Path", PathOfTheOldDefault()),
                ("Kestrel:Endpoints:Secure:Url", HttpsAddress),
                ("Kestrel:Endpoints:Secure:Certificate:Path", OwnPath),
            ],
            ListOf(published));

            ThenOnlyTheseAreOpenAndTheLogSaysNothingUntrue(lighthouse, [HttpsAddress]);
        }

        [Test]
        public async Task OwnCertificateUnderTheOldName_OpensHttpsWithoutAWarning()
        {
            using var own = MakeCertificate(PathOfTheOldDefault());
            using var published = MakeCertificate(Path.Combine(installation, "published.pfx"));

            await using var lighthouse = await StartLighthouse([("Certificate:Path", PathOfTheOldDefault())], ListOf(published));

            ThenOnlyTheseAreOpenAndTheLogSaysNothingUntrue(lighthouse, ["http://localhost:5000", "https://localhost:5001"]);
        }

        [Test]
        public void TheKeysThatLighthousePublished_AreExactlyThatOfTheShippedAndOfTheExampleCertificate()
        {
            const string shipped = """
                -----BEGIN PUBLIC KEY-----
                MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAxiD0UDjzMkawzRQBna+B
                aRBJseBs/u2TT3fI6Y9nbvujrOrOppME1Y/g3GptnOznHtdQgBIQ98moSC7ZVe3x
                ZGVibI4UOQPG1EOO46SBnd7xHBIZ+oWomg4gnl/w/ur2VwhZE0NJsETQ52mJ6zVU
                FnsiqLE6V2B4mu1PSQkI7QZ5k1BPex0lagguar636c24VQPrFtUqXtbms3QXjdOs
                7eMicXlG+Ru/3ow3+ax1KMa44MqIj33XDgGLmDi5ykguDfYA1NDCIXfqkKIwsaZf
                M93jw9Ko+Dzf/p4S9BgM9tD1jFAVHSEN16QwNi5tt1pdqAdfRXmx3XuFUBhb1aWL
                /wIDAQAB
                -----END PUBLIC KEY-----
                """;
            const string example = """
                -----BEGIN PUBLIC KEY-----
                MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAvEJ98tIWGqkrHQ8znzNb
                DLdyScLeIvXLEfsJB4wr1utU5p4mVdr1xPtLnuujRDY9x+9DqlxiMKvKbiEKFqhc
                T4dy1y1j/Y40h9DvYJ33qNWYw+T+llvFBsdjMj8jKyhbd038/g0USQ6EAN5EvSDq
                7hvXpmRTFoNkzbvjDvCvBMo4SvGpZXZwVGZQIEgkRKvhZFPgr09uJ1S8t1/rHPX+
                e/uWT3dj7ZdABTrIwnLE7fRp/x/IbrIKjdBIOIRkANO5olKMx9NdjEG7vaeECNX1
                xrV93hXVttUmvl28q3ARjdvVrfR7kULB9nXV8meZP34Dm76VVH8at8bmnDTUe/Uh
                FwIDAQAB
                -----END PUBLIC KEY-----
                """;

            Assert.That(PublishedKeys.ShippedWithLighthouse.Fingerprints, Is.EquivalentTo([FingerprintOf(shipped), FingerprintOf(example)]),
                "Anyone can read the private halves of these two keys, so a certificate that uses one must be recognised.");
        }

        [TestCase("true", $"{HttpsIsOff} {SigningInNeedsHttps}")]
        [TestCase("false", HttpsIsOff)]
        public async Task HttpsIsOff_TheLogMentionsSigningInOnlyWhenPeopleSignIn(string authentication, string said)
        {
            await using var lighthouse = await StartLighthouse([("Authentication:Enabled", authentication), BothAddresses]);

            ThenItRunsOverHttpOnly(lighthouse, HttpAddress, said);
        }

        [Test]
        public async Task HttpsIsOn_TheLogDoesNotMentionSigningIn()
        {
            MakeCertificate(OwnPath).Dispose();

            await using var lighthouse = await StartLighthouse(
                [("Authentication:Enabled", "true"), ("Certificate:Path", OwnPath), BothAddresses]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Does.Contain(HttpsAddress));
                Assert.That(lighthouse.Said(SigningInNeedsHttps), Is.False, "HTTPS is on, so there is nothing left to do for signing in.");
            }
        }

        [Test]
        public async Task OnlyAnHttpsUrlInTheSettingsFile_RunsOverHttpOnly()
        {
            await File.WriteAllTextAsync(Path.Combine(installation, "appsettings.json"), $$"""{ "urls": "{{HttpsAddress}}" }""");

            await using var lighthouse = await StartLighthouse([]);

            ThenItRunsOverHttpOnly(lighthouse, "http://localhost:5000", HttpsIsOff);
        }

        private static void ThenItRunsOverHttpOnly(StartedLighthouse lighthouse, string httpAddress, string said)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EqualTo([httpAddress]), "Without a certificate only the HTTP address may open.");
                Assert.That(lighthouse.LinesAbout("HTTPS is off"), Is.EqualTo([said]),
                    "The log must tell the operator once that HTTPS is off and what to do.");
                Assert.That(lighthouse.Warnings, Is.Empty, "HTTP only is a normal set-up, so it is no problem to report.");
            }
        }

        private static void ThenHttpsIsOpenWithAWarning(StartedLighthouse lighthouse, string[] opened)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EquivalentTo(opened),
                    "An update must not take HTTPS away from an install that still has the old certificate.");
                Assert.That(lighthouse.Warnings, Is.EqualTo([TheKeyIsPublic]),
                    "The operator must be told once that anyone can read this connection.");
                Assert.That(lighthouse.Said(HttpsIsOff), Is.False, "HTTPS is on, so the log must not say that it is off.");
            }
        }

        private static void ThenOnlyTheseAreOpenAndTheLogSaysNothingUntrue(StartedLighthouse lighthouse, string[] opened)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(lighthouse.Addresses, Is.EquivalentTo(opened));
                Assert.That(lighthouse.Warnings, Is.Empty, "No connection uses a public key, so the log must not say that one does.");
                Assert.That(lighthouse.Said(HttpsIsOff), Is.False, "A certificate is configured, so the log must not say that there is none.");
            }
        }

        private void ThenItNamesTheFileAndTheReasonButNotThePassword(Exception refusal, string path)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReasonIn(refusal, path), Is.Not.Empty.And.Not.EndsWith("."),
                    "The refusal must say in one sentence why the certificate cannot be used.");
                Assert.That(refusal.ToString(), Does.Not.Contain(ConfiguredPassword),
                    "The refusal is written to the log with everything that caused it, so none of that may hold the password.");
                ThenThePasswordIsNotInTheLog();
            }
        }

        private void ThenThePasswordIsNotInTheLog()
        {
            Assert.That(log.ContainsMessageFragment(ConfiguredPassword), Is.False,
                "Whoever reads the log must not learn the password of the certificate.");
        }

        private static string ReasonIn(Exception refusal, string path)
        {
            var start = $"The certificate {path} cannot be used: ";
            var message = refusal.Message;

            Assert.That(message, Does.StartWith(start).And.EndsWith(HowToCorrectIt),
                $"The refusal must name the file and say what to correct. It was a {refusal.GetType().Name}.");

            return message[start.Length..^HowToCorrectIt.Length];
        }

        private async Task<string> ReasonFor(UnusableCertificate certificate)
        {
            var settings = Configure(certificate, OwnPath);
            var refusal = await RefusalToStart([.. settings, BothAddresses]);

            if (Directory.Exists(OwnPath))
            {
                Directory.Delete(OwnPath);
            }

            File.Delete(OwnPath);

            return ReasonIn(refusal, OwnPath);
        }

        private async Task<Exception> RefusalToStart((string Name, string Value)[] settings, string environment = "Production")
        {
            var refusal = await Assert.CatchAsync(async () =>
            {
                await using var lighthouse = await StartLighthouse(settings, environment: environment);
            }, "Lighthouse started, although the configured certificate cannot be used.");

            return refusal!;
        }

        private (string, string)[] Configure(UnusableCertificate certificate, string path)
        {
            certificate.PutAt(path);

            return [("Certificate:Path", path), .. PasswordSetting(certificate.Password)];
        }

        private static (string, string)[] PasswordSetting(string? password) =>
            password is null ? [] : [("Certificate:Password", password)];

        private string OwnPath => Path.Combine(installation, "own.pfx");

        private string PathOfTheOldDefault()
        {
            Directory.CreateDirectory(Path.Combine(installation, "certs"));

            return Path.Combine(installation, OldDefaultPath);
        }

        private static TestCaseData Addresses(string name, (string, string)[] settings, params string[] opened) =>
            new TestCaseData(settings, opened).SetArgDisplayNames(name);

        private static PublishedKeys ListOf(X509Certificate2 certificate) =>
            new([Fingerprint(certificate.PublicKey.ExportSubjectPublicKeyInfo())]);

        private static string FingerprintOf(string publicKey)
        {
            using var key = RSA.Create();
            key.ImportFromPem(publicKey);

            return Fingerprint(key.ExportSubjectPublicKeyInfo());
        }

        private static string Fingerprint(byte[] publicKey) => Convert.ToHexStringLower(SHA256.HashData(publicKey));

        private static UnusableCertificate AFolderInPlaceOfTheFile() =>
            new("a folder in place of the file", path => Directory.CreateDirectory(path), ConfiguredPassword);

        private static UnusableCertificate WithAWrongPassword() =>
            new("a wrong password", path => MakeCertificate(path, PasswordOfTheFile).Dispose(), ConfiguredPassword);

        private static UnusableCertificate WithoutItsPrivateKey() => new("no private key", path =>
        {
            using var complete = MakeCertificate(path);
            using var publicPart = X509CertificateLoader.LoadCertificate(complete.RawData);
            File.WriteAllBytes(path, publicPart.Export(X509ContentType.Pfx, ConfiguredPassword));
        }, ConfiguredPassword);

        private static X509Certificate2 MakeCertificate(string path, string? password = null, int expiresInDays = 1)
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var expires = DateTimeOffset.UtcNow.AddDays(expiresInDays);
            var certificate = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256)
                .CreateSelfSigned(expires.AddDays(-365), expires);
            File.WriteAllBytes(path, certificate.Export(X509ContentType.Pfx, password));

            return certificate;
        }

        private static async Task<string> ThumbprintServedAt(string address)
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, new Uri(address).Port);
            await using var connection = new SslStream(client.GetStream(), false, (_, _, _, _) => true);
            await connection.AuthenticateAsClientAsync("localhost");

            return connection.RemoteCertificate!.GetCertHashString();
        }

        // The host is built as the real application builds it, from the command line and the settings file.
        private async Task<StartedLighthouse> StartLighthouse(
            (string Name, string Value)[] settings,
            PublishedKeys? publishedKeys = null,
            string environment = "Production",
            bool onARealPort = false)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = [.. EmptyHostSettingsOfThisMachine(), .. settings.Select(setting => $"--{setting.Name}={setting.Value}")],
                ContentRootPath = installation,
                EnvironmentName = environment,
            });
            ForgetTheEnvironmentVariables(builder.Configuration);
            builder.Logging.ClearProviders();

            if (!onARealPort)
            {
                builder.Services.RemoveAll<IConnectionListenerFactory>();
                builder.Services.RemoveAll<IMultiplexedConnectionListenerFactory>();
                builder.Services.AddSingleton<IConnectionListenerFactory, OpensNoRealPort>();
            }

            await using var logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(log).CreateLogger();
            Backend.Program.ConfigureHttps(builder, logger, publishedKeys ?? PublishedKeys.ShippedWithLighthouse);

            var app = builder.Build();
            try
            {
                await app.StartAsync();
            }
            catch
            {
                await app.DisposeAsync();
                throw;
            }

            return new StartedLighthouse(app, log);
        }

        // The host reads these while it is created, so removing the environment variables afterwards is too late.
        private static IEnumerable<string> EmptyHostSettingsOfThisMachine()
        {
            var machine = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .AddEnvironmentVariables("DOTNET_")
                .AddEnvironmentVariables("ASPNETCORE_")
                .Build();

            return HostSettingsForAddresses.Where(name => machine[name] is not null).Select(name => $"--{name}=");
        }

        private static void ForgetTheEnvironmentVariables(ConfigurationManager configuration)
        {
            var sources = ((IConfigurationBuilder)configuration).Sources;
            foreach (var source in sources.OfType<EnvironmentVariablesConfigurationSource>().ToList())
            {
                sources.Remove(source);
            }
        }

        /// <param name="Name">What is wrong with it.</param>
        /// <param name="PutAt">Puts what is there instead of a usable certificate at the given path.</param>
        /// <param name="Password">The password the operator configured, if any.</param>
        public sealed record UnusableCertificate(string Name, Action<string> PutAt, string? Password)
        {
            public override string ToString() => Name;
        }

        private sealed class StartedLighthouse(WebApplication app, CapturedLogMessages log) : IAsyncDisposable
        {
            public string[] Addresses { get; } = [.. app.Urls];

            public IReadOnlyList<string> Warnings => log.WarningsAsWritten;

            public IEnumerable<string> LinesAbout(string fragment) =>
                log.At(LogEventLevel.Information).Where(line => line.Contains(fragment, StringComparison.OrdinalIgnoreCase));

            public bool Said(string fragment) => log.ContainsMessageFragment(fragment);

            public async ValueTask DisposeAsync() => await app.DisposeAsync();
        }

        /// <summary>Lets the web server open any address, without needing that port to be free on this machine.</summary>
        private sealed class OpensNoRealPort : IConnectionListenerFactory
        {
            public ValueTask<IConnectionListener> BindAsync(EndPoint endpoint, CancellationToken cancellationToken = default) =>
                ValueTask.FromResult<IConnectionListener>(new NobodyConnects(endpoint));
        }

        private sealed class NobodyConnects(EndPoint endpoint) : IConnectionListener
        {
            private readonly TaskCompletionSource<ConnectionContext?> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public EndPoint EndPoint => endpoint;

            public ValueTask<ConnectionContext?> AcceptAsync(CancellationToken cancellationToken = default) => new(closed.Task);

            public ValueTask UnbindAsync(CancellationToken cancellationToken = default)
            {
                closed.TrySetResult(null);

                return ValueTask.CompletedTask;
            }

            public ValueTask DisposeAsync() => UnbindAsync();
        }
    }
}
