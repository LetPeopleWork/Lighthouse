using HotChocolate.Execution.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>How the GraphQL server behaves whatever its schema holds. The parts of the schema come from the modules.</summary>
    public static class GraphQlApi
    {
        public static IRequestExecutorBuilder AddGraphQlApi(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);

            return services.AddGraphQL()
                .AddQueryType(query => query.Name("Query"))
                .AddMutationType(mutation => mutation.Name("Mutation"))
                // Without this call the limits on what one request may cost are ignored.
                .AddCostAnalyzer()
                .ModifyCostOptions(options => options.EnforceCostLimits = true)
                // The default shows exception details to the caller while a debugger is attached.
                .ModifyRequestOptions(options => options.IncludeExceptionDetails = false)
                .LimitTheTimeOfRequestsThatAskNoTracker()
                .DisableIntrospection()
                // The listener is built by the schema's own container, which holds only what is handed to it.
                .AddApplicationService<ILoggerFactory>()
                .AddDiagnosticEventListener<UnexpectedGraphQlErrors>();
        }
    }
}
