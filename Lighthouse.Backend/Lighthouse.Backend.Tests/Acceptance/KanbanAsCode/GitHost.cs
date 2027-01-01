using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// Serves throwaway git repositories over HTTP on this machine, the way a git host does: git itself answers, and this only
    /// carries the bytes. It counts every request, so a scenario can say that none arrived.
    /// </summary>
    public sealed class GitHost : IDisposable
    {
        private readonly string folder = Directory.CreateTempSubdirectory("card-repositories-").FullName;

        private readonly ConcurrentQueue<string> requests = new();

        private readonly ConcurrentDictionary<string, byte> webPages = new(StringComparer.Ordinal);

        private readonly HttpListener listener;

        private readonly string baseAddress;

        private GitHost(HttpListener listener, string baseAddress)
        {
            this.listener = listener;
            this.baseAddress = baseAddress;
            File.WriteAllText(NoSettings, string.Empty);
        }

        public IReadOnlyCollection<string> Requests => requests;

        /// <summary>From now on every request is answered as for a repository that is not there.</summary>
        public bool RefusesEverything { get; set; }

        private string NoSettings => Path.Combine(folder, "no-git-settings");

        public static GitHost Start()
        {
            var baseAddress = $"http://127.0.0.1:{AFreePort().ToString(CultureInfo.InvariantCulture)}/";
            var listener = new HttpListener();
            listener.Prefixes.Add(baseAddress);
            listener.Start();

            var host = new GitHost(listener, baseAddress);
            _ = Task.Run(host.Serve);
            return host;
        }

        public string AddressOf(string name) => baseAddress + name;

        public string AddAWebPage(string name)
        {
            webPages[name] = 0;
            return AddressOf(name);
        }

        public CardRepository Add(string name, string defaultBranch = "main", string format = "sha1")
        {
            var directory = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
            return new CardRepository(AddressOf(name), directory, NoSettings, defaultBranch, format);
        }

        public void Dispose()
        {
            listener.Close();

            // Git writes its objects read-only, and Windows deletes no read-only file.
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(folder, recursive: true);
        }

        internal static async Task<byte[]> Git(string directory, string noSettings, Stream? input, string? protocol, params string[] arguments)
        {
            var start = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = directory,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            // Nothing of whoever runs the tests may change what git does here.
            start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
            start.Environment["GIT_CONFIG_GLOBAL"] = noSettings;
            start.Environment["GIT_AUTHOR_NAME"] = start.Environment["GIT_COMMITTER_NAME"] = "Alex Chen";
            start.Environment["GIT_AUTHOR_EMAIL"] = start.Environment["GIT_COMMITTER_EMAIL"] = "alex@example.test";
            start.Environment.Remove("GIT_DIR");
            start.Environment.Remove("GIT_WORK_TREE");
            start.Environment.Remove("GIT_INDEX_FILE");
            if (protocol is not null)
            {
                start.Environment["GIT_PROTOCOL"] = protocol;
            }

            using var git = Process.Start(start) ?? throw new InvalidOperationException("git could not be started.");
            using var output = new MemoryStream();
            var reading = git.StandardOutput.BaseStream.CopyToAsync(output);
            var complaints = git.StandardError.ReadToEndAsync();
            if (input is not null)
            {
                await input.CopyToAsync(git.StandardInput.BaseStream);
            }

            git.StandardInput.Close();
            await reading;
            await git.WaitForExitAsync();
            return git.ExitCode == 0
                ? output.ToArray()
                : throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {await complaints}");
        }

        private static int AFreePort()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        private async Task Serve()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }

                _ = Task.Run(() => Answer(context));
            }
        }

        private async Task Answer(HttpListenerContext context)
        {
            try
            {
                var asked = context.Request.Url!;
                requests.Enqueue($"{context.Request.HttpMethod} {asked.PathAndQuery}");
                var (status, type, body) = await AnswerTo(context.Request, asked);
                context.Response.StatusCode = status;
                context.Response.ContentType = type;
                context.Response.ContentLength64 = body.Length;
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException or IOException)
            {
                // The caller left, the scenario is over, or git refused what it was asked: the caller sees a broken answer.
                context.Response.Abort();
            }
        }

        private async Task<(int Status, string Type, byte[] Body)> AnswerTo(HttpListenerRequest request, Uri asked)
        {
            var parts = asked.AbsolutePath.Trim('/').Split('/', 2);
            var directory = Path.Combine(folder, parts[0]);
            var service = parts.Length > 1 ? parts[1] : string.Empty;

            if (webPages.ContainsKey(parts[0]))
            {
                return (200, "text/html", Encoding.UTF8.GetBytes("<html><body>About us</body></html>"));
            }

            if (RefusesEverything || parts[0].Length == 0 || !Directory.Exists(directory))
            {
                return (404, "text/plain", Encoding.UTF8.GetBytes("Not found"));
            }

            var protocol = request.Headers["Git-Protocol"];
            if (service == "info/refs" && asked.Query.Contains("service=git-upload-pack", StringComparison.Ordinal))
            {
                var branches = await Git(directory, NoSettings, null, protocol, "upload-pack", "--stateless-rpc", "--advertise-refs", directory);
                return (200, "application/x-git-upload-pack-advertisement", [.. Encoding.ASCII.GetBytes("001e# service=git-upload-pack\n0000"), .. branches]);
            }

            if (service == "git-upload-pack")
            {
                await using var sent = request.Headers["Content-Encoding"] == "gzip" ? new GZipStream(request.InputStream, CompressionMode.Decompress) : request.InputStream;
                return (200, "application/x-git-upload-pack-result", await Git(directory, NoSettings, sent, protocol, "upload-pack", "--stateless-rpc", directory));
            }

            return (404, "text/plain", Encoding.UTF8.GetBytes("Not found"));
        }
    }
}
