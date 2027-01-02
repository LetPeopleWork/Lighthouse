using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>The schema Lighthouse builds, with no database behind it, for the tests that read what it holds rather than ask it.</summary>
    internal static class TheSchemaLighthouseBuilds
    {
        public static async Task<ISchemaDefinition> With(Action<IRequestExecutorBuilder>? moreSchema = null)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAccess();
            services.AddOrganisationSetup();
            services.AddReports();
            services.AddFlowMetrics();
            var schema = Program.AddGraphQlSchema(services);
            moreSchema?.Invoke(schema);
            await using var provider = services.BuildServiceProvider();
            var executor = await provider.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
            return executor.Schema;
        }
    }
}
