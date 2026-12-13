using System.Text;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Swagger;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;

namespace Lighthouse.Backend.Tests.API.Swagger
{
    /// <summary>
    /// Builds the v1 document without a web host, turns it into the text that is committed, and
    /// decides whether a test run may rewrite the committed copy. Lives in the test project so
    /// production code has no file-writing path.
    /// </summary>
    internal static class OpenApiDocumentWriter
    {
        public const string WriteSwitch = "LIGHTHOUSE_WRITE_OPENAPI";

        public const string RegenerateCommand =
            "LIGHTHOUSE_WRITE_OPENAPI=1 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiCommittedDocumentTest";

        private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

        public static string BuildDocumentText()
        {
            using var services = BuildServices();

            var document = services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

            return Serialise(document);
        }

        public static string Serialise(OpenApiDocument document)
        {
            var text = document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0).GetAwaiter().GetResult();

            return text.ReplaceLineEndings("\n").TrimEnd('\n') + "\n";
        }

        public static byte[] ToFileBytes(string text) => Utf8WithoutBom.GetBytes(text);

        public static string CommittedDocumentPath()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            if (directory is null)
            {
                throw new InvalidOperationException("Lighthouse.sln was not found above the test assembly, so the committed document cannot be located.");
            }

            return Path.Combine(directory.FullName, "openapi", "v1.json");
        }

        public static bool ShouldRegenerate(Func<string, string?> environment)
        {
            var writeRequested = environment(WriteSwitch) == "1";
            var runsOnCi = string.Equals(environment("CI"), "true", StringComparison.OrdinalIgnoreCase);

            return writeRequested && !runsOnCi;
        }

        public static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, ToFileBytes(text));
        }

        private static ServiceProvider BuildServices()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRouting();
            var environment = new DocumentOnlyHostEnvironment();
            services.AddSingleton<IWebHostEnvironment>(environment);
            services.AddSingleton<IHostEnvironment>(environment);

            services.AddControllers().AddApplicationPart(typeof(VersionController).Assembly).AddApiDocument();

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
