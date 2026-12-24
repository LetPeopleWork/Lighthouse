using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The repository is public, so a private key in it is known to everyone, and anything it protects can be
    /// read or impersonated. Files are judged by what they hold, because a key keeps its value under any name.
    /// </summary>
    [TestFixture]
    public partial class NoPublishedPrivateKeyTest
    {
        // The image, the default settings and an example: if the scan misses these, it proves nothing.
        private static readonly string[] FilesTheScanMustReach =
        [
            "Dockerfile",
            "Lighthouse.Backend/Lighthouse.Backend/appsettings.json",
            "examples/postgres/docker-compose.yml",
        ];

        [Test]
        public async Task NoTrackedFileIsACertificateContainerOrAPrivateKey()
        {
            var root = RepositoryRoot();

            // A file that is deleted but not committed yet is still listed.
            var files = (await TrackedFiles(root)).Where(file => File.Exists(Path.Combine(root, file))).ToList();

            var offenders = files
                .AsParallel()
                .Where(file => HoldsAPrivateKey(File.ReadAllBytes(Path.Combine(root, file))))
                .Order(StringComparer.Ordinal)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(files, Is.SupersetOf(FilesTheScanMustReach),
                    "The scan did not reach files it must read, so finding no key would prove nothing.");
                Assert.That(offenders, Is.Empty,
                    "These tracked files hold a private key. The repository is public, so the key is too, and nothing it "
                    + "protects is safe. Delete the file; a test that needs a certificate makes one while it runs: "
                    + string.Join(", ", offenders));
            }
        }

        private static IEnumerable<TestCaseData> PrivateKeys()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var certificate = SelfSigned(key);
            var pem = key.ExportPkcs8PrivateKeyPem();

            yield return Content("certificate container", certificate.Export(X509ContentType.Pfx, "secret"));
            yield return Content("key as text", pem);
            yield return Content("key as text of one algorithm", key.ExportECPrivateKeyPem());
            yield return Content("key as text with encryption headers", key.ExportECPrivateKeyPem()
                .Replace("KEY-----\n", "KEY-----\nProc-Type: 4,ENCRYPTED\nDEK-Info: AES-128-CBC,00\n\n", StringComparison.Ordinal));
            yield return Content("key indented in a settings file", "tls:\n  key: |\n    " + pem.Replace("\n", "\n    ", StringComparison.Ordinal));
            yield return Content("key on one line of JSON", "{\"key\":\"" + pem.Replace("\n", "\\n", StringComparison.Ordinal) + "\"}");
            yield return Content("binary key", key.ExportPkcs8PrivateKey());
            yield return Content("binary key of one algorithm", key.ExportECPrivateKey());
        }

        [TestCaseSource(nameof(PrivateKeys))]
        public void APrivateKeyIsRecognisedInEveryForm(byte[] content)
        {
            Assert.That(HoldsAPrivateKey(content), Is.True);
        }

        [Test]
        public void SourceCodeThatMentionsTheHeaderIsNotTakenForAPrivateKey()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var header = key.ExportPkcs8PrivateKeyPem().Split('\n')[0];

            Assert.That(HoldsAPrivateKey(Encoding.UTF8.GetBytes($"const string Header = \"{header}\";\nconst string Footer = \"\";")), Is.False);
        }

        private static TestCaseData Content(string name, string text) => Content(name, Encoding.UTF8.GetBytes(text));

        private static TestCaseData Content(string name, byte[] content) => new TestCaseData(content).SetArgDisplayNames(name);

        private static X509Certificate2 SelfSigned(ECDsa key)
        {
            var now = DateTimeOffset.UtcNow;
            return new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256).CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        }

        private static bool HoldsAPrivateKey(byte[] content) => IsABinaryKeyOrContainer(content) || HoldsAKeyAsText(content);

        // A certificate container and an unencrypted private key are both a sequence that begins with a small
        // version number: 0 or 1 for a key, 3 for a container. A public certificate begins with another sequence.
        private static bool IsABinaryKeyOrContainer(ReadOnlySpan<byte> content)
        {
            if (content.Length < 2 || content[0] != 0x30)
            {
                return false;
            }

            var lengthBytes = content[1] > 0x80 ? content[1] - 0x80 : 0;
            var body = content[Math.Min(2 + lengthBytes, content.Length)..];

            return body.Length > 3 && body[0] == 0x02 && body[1] == 0x01 && body[2] is 0 or 1 or 3;
        }

        private static bool HoldsAKeyAsText(ReadOnlySpan<byte> content)
        {
            const int beginLength = 40;
            const int bodyLength = 400;

            var searched = 0;
            int found;
            while ((found = content[searched..].IndexOf("PRIVATE KEY"u8)) >= 0)
            {
                var position = searched + found;
                var from = Math.Max(0, position - beginLength);
                var to = Math.Min(content.Length, position + bodyLength);
                if (KeyAsText().IsMatch(Encoding.Latin1.GetString(content[from..to])))
                {
                    return true;
                }

                searched = position + 1;
            }

            return false;
        }

        // The header alone is only a mention; a key follows it with its data, on new lines or after a written "\n".
        [GeneratedRegex(@"-----BEGIN ([A-Z0-9]+ )*PRIVATE KEY( BLOCK)?-----(\s|\\[rn]|[A-Za-z-]+: [^\r\n\\]*)+[A-Za-z0-9+/]{40}",
            RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex KeyAsText();

        private static async Task<string[]> TrackedFiles(string root)
        {
            var start = new ProcessStartInfo("git", ["ls-files", "-z"])
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
            };

            Process? started = null;
            try
            {
                started = Process.Start(start);
            }
            catch (Win32Exception exception)
            {
                Assert.Fail($"git could not be started, so the tracked files are unknown: {exception.Message}");
            }

            using var git = started!;
            var errors = git.StandardError.ReadToEndAsync();
            var listed = await git.StandardOutput.ReadToEndAsync();
            await git.WaitForExitAsync();

            Assert.That(git.ExitCode, Is.Zero, $"git could not list the tracked files in {root}: {await errors}");

            return listed.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory?.Parent, Is.Not.Null, "Lighthouse.sln was not found, so the repository cannot be scanned.");

            return directory!.Parent!.FullName;
        }
    }
}
