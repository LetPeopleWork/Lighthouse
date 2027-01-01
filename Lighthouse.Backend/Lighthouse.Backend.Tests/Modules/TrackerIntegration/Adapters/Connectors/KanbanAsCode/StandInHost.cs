using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// A server on this machine that answers as a test says, over https with a certificate it made itself. It can also do what no
    /// proper server does: stay silent, or stop in the middle of an answer.
    /// </summary>
    internal sealed class StandInHost : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);

        private readonly CancellationTokenSource closing = new();

        private readonly ConcurrentQueue<Request> requests = new();

        private readonly SemaphoreSlim asked = new(0);

        private readonly Func<Request, Task<Answer>> answerTo;

        private readonly X509Certificate2? certificate;

        private StandInHost(Func<Request, Task<Answer>> answerTo, X509Certificate2? certificate)
        {
            this.answerTo = answerTo;
            this.certificate = certificate;
            listener.Start();
            _ = Task.Run(Serve, CancellationToken.None);
        }

        public IReadOnlyCollection<Request> Requests => requests;

        public string Address => $"{(certificate is null ? "http" : "https")}://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port.ToString(CultureInfo.InvariantCulture)}";

        public static StandInHost OverHttps(Func<Request, Task<Answer>> answerTo) => new(answerTo, ACertificate());

        public static StandInHost OverHttps(Func<Request, Answer> answerTo) => OverHttps(request => Task.FromResult(answerTo(request)));

        /// <summary>Accepts every connection and never says a word.</summary>
        public static StandInHost Silent() => new(_ => new TaskCompletionSource<Answer>().Task, certificate: null);

        public bool Made(X509Certificate? shown) => shown is not null && shown.GetCertHashString() == certificate?.GetCertHashString();

        /// <summary>Waits for that many requests, counted from the last call.</summary>
        public async Task UntilAsked(int times)
        {
            // Only ends a test that would otherwise hang. No request takes this long.
            var longEnough = TimeSpan.FromSeconds(30);
            for (; times > 0; times--)
            {
                Assert.That(await asked.WaitAsync(longEnough, closing.Token), Is.True, "The server never got the request.");
            }
        }

        public void Dispose()
        {
            closing.Cancel();
            listener.Dispose();
            certificate?.Dispose();
            closing.Dispose();
        }

        private static X509Certificate2 ACertificate()
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var names = new SubjectAlternativeNameBuilder();
            names.AddIpAddress(IPAddress.Loopback);
            request.CertificateExtensions.Add(names.Build());
            using var made = request.CreateSelfSigned(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddYears(200));

            // Windows serves only a certificate whose key was loaded from a file format.
            return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pfx), password: null);
        }

        private async Task Serve()
        {
            try
            {
                while (true)
                {
                    var connection = await listener.AcceptTcpClientAsync(closing.Token);
                    _ = Task.Run(() => Talk(connection), CancellationToken.None);
                }
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                // The test is over.
            }
        }

        private async Task Talk(TcpClient connection)
        {
            using var _ = connection;
            try
            {
                Stream stream = connection.GetStream();
                if (certificate is not null)
                {
                    var secure = new SslStream(stream);
                    await secure.AuthenticateAsServerAsync(certificate);
                    stream = secure;
                }

                await using var open = stream;
                var request = await RequestFrom(stream);
                requests.Enqueue(request);
                asked.Release();
                var answer = await answerTo(request).WaitAsync(closing.Token);
                await stream.WriteAsync(Encoding.ASCII.GetBytes(answer.Head()), closing.Token);
                await stream.WriteAsync(answer.Body.AsMemory(0, answer.StopsAfter ?? answer.BreaksOffAfter ?? answer.Body.Length), closing.Token);
                await stream.FlushAsync(closing.Token);
                if (answer.StopsAfter is not null)
                {
                    await Task.Delay(Timeout.Infinite, closing.Token);
                }
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException or System.Security.Authentication.AuthenticationException)
            {
                // The caller left, or the test is over.
            }
        }

        private static async Task<Request> RequestFrom(Stream stream)
        {
            List<byte> head = [];
            var one = new byte[1];
            while (head.Count < 4 || !head[^4..].SequenceEqual("\r\n\r\n"u8.ToArray()))
            {
                await stream.ReadExactlyAsync(one);
                head.Add(one[0]);
            }

            var lines = Encoding.ASCII.GetString([.. head]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            var headers = lines.Skip(1).Select(line => line.Split(": ", 2)).ToDictionary(pair => pair[0], pair => pair[1], StringComparer.OrdinalIgnoreCase);
            var body = new byte[headers.TryGetValue("Content-Length", out var length) ? int.Parse(length, CultureInfo.InvariantCulture) : 0];
            await stream.ReadExactlyAsync(body);
            var asked = lines[0].Split(' ');
            return new Request(asked[0], asked[1], headers, body);
        }

        internal sealed record Request(string Method, string Target, IReadOnlyDictionary<string, string> Headers, byte[] Body);

        /// <param name="Status">The number of the answer.</param>
        /// <param name="ContentType">What the body is said to be.</param>
        /// <param name="Body">The whole body.</param>
        /// <param name="Location">Where a redirect leads.</param>
        /// <param name="StopsAfter">Sends only so many bytes of the body and then falls silent.</param>
        /// <param name="BreaksOffAfter">Sends only so many bytes of the body and then closes the connection.</param>
        internal sealed record Answer(int Status, string ContentType, byte[] Body, string? Location = null, int? StopsAfter = null, int? BreaksOffAfter = null)
        {
            public static Answer Of(int status, string body = "") => new(status, "text/html", Encoding.UTF8.GetBytes(body));

            public static Answer RedirectTo(string location) => Of(302) with { Location = location };

            public string Head()
                => $"HTTP/1.1 {Status.ToString(CultureInfo.InvariantCulture)} Answer\r\nContent-Type: {ContentType}\r\nContent-Length: {Body.Length.ToString(CultureInfo.InvariantCulture)}\r\n{(Location is null ? string.Empty : $"Location: {Location}\r\n")}Connection: close\r\n\r\n";
        }
    }
}
