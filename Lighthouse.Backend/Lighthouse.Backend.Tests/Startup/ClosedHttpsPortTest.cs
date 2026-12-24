using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Lighthouse.Backend.Tests.Startup
{
    [TestFixture]
    public class ClosedHttpsPortTest
    {
        [Test]
        public async Task AnHttpsPortWithoutACertificate_IsClosedWithoutAWarningOfTheHost()
        {
            var hostLog = new RecordingLoggerFactory("Microsoft.AspNetCore.Hosting");
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = ["--urls=", "--preferHostingUrls=", "--http_ports=0", "--https_ports=8443"],
                EnvironmentName = "Production",
            });
            ForgetTheEnvironmentVariables(builder.Configuration);
            builder.Services.AddSingleton<ILoggerFactory>(hostLog);
            await using var logger = new LoggerConfiguration().CreateLogger();

            Backend.Program.ConfigureHttps(builder, logger);

            await using var app = builder.Build();
            await app.StartAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(app.Urls.Select(url => new Uri(url).Scheme), Is.EqualTo(["http"]));
                Assert.That(hostLog.Warnings, Is.Empty,
                    "Lighthouse shows warnings to administrators as problems, and closing HTTPS on purpose is none.");
            }
        }

        // A certificate or an address that this machine sets must not decide the result.
        private static void ForgetTheEnvironmentVariables(ConfigurationManager configuration)
        {
            var sources = ((IConfigurationBuilder)configuration).Sources;
            foreach (var source in sources.OfType<EnvironmentVariablesConfigurationSource>().ToList())
            {
                sources.Remove(source);
            }
        }
    }
}
