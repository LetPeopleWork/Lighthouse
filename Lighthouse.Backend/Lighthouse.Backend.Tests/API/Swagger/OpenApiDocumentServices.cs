using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Swagger;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    /// <summary>
    /// The one place that sets the controllers and the API document up without starting a web host.
    /// </summary>
    internal static class OpenApiDocumentServices
    {
        public static ServiceProvider Build(bool withApplicationSetUp = true)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRouting();
            var environment = new DocumentOnlyHostEnvironment();
            services.AddSingleton<IWebHostEnvironment>(environment);
            services.AddSingleton<IHostEnvironment>(environment);

            var mvc = services.AddControllers().AddApplicationPart(typeof(VersionController).Assembly);

            if (withApplicationSetUp)
            {
                mvc.AddApiDocument();
            }

            return services.BuildServiceProvider();
        }

        private sealed class DocumentOnlyHostEnvironment : IWebHostEnvironment
        {
            public string ApplicationName { get; set; } = "Lighthouse";
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string WebRootPath { get; set; } = string.Empty;
            public string EnvironmentName { get; set; } = Environments.Development;
            public string ContentRootPath { get; set; } = string.Empty;
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }
    }
}
