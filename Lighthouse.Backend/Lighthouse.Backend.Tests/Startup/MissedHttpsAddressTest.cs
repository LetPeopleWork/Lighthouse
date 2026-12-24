using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Serilog;

namespace Lighthouse.Backend.Tests.Startup
{
    /// <summary>
    /// The second line of defence: an HTTPS address that is still there while HTTPS is off. Without it the web
    /// server serves the ASP.NET development certificate where the machine has one, and refuses to start where
    /// it has none, so this test turns red on both.
    /// </summary>
    [TestFixture]
    public class MissedHttpsAddressTest
    {
        [Test]
        public async Task HttpsIsOff_AMissedHttpsAddressServesNoCertificateAndDoesNotStopTheStart()
        {
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
            builder.WebHost.UseKestrel();
            await using var logger = new LoggerConfiguration().CreateLogger();

            Backend.Program.ConfigureHttps(builder, logger);
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0, address => address.UseHttps()));

            await using var app = builder.Build();
            Assert.That(async () => await app.StartAsync(), Throws.Nothing);

            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, new Uri(app.Urls.Single()).Port);
            await using var connection = new SslStream(client.GetStream(), false, (_, _, _, _) => true);

            Assert.That(async () => await connection.AuthenticateAsClientAsync("localhost"),
                Throws.InstanceOf<IOException>().Or.InstanceOf<AuthenticationException>());
        }
    }
}
