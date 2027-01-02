using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.Reports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// The schema Lighthouse builds, with no database behind it. Building it is slow, so the whole run shares one: the tests
    /// that read what it holds and the scenarios that ask it. Only a test that adds to the schema gets one built for it.
    /// </summary>
    internal static class TheSchemaLighthouseBuilds
    {
        private static readonly LogOfWhoeverAsks SharedLog = new();

        // Its container is never disposed: the schema is asked until the run ends.
        private static readonly Lazy<Task<IRequestExecutor>> Shared = new(() => TheExecutorOf(TheContainer(SharedLog, null)));

        public static async Task<ISchemaDefinition> With(Action<IRequestExecutorBuilder>? moreSchema = null)
        {
            if (moreSchema is null)
            {
                return (await Shared.Value).Schema;
            }

            await using var container = TheContainer(NullLoggerFactory.Instance, moreSchema);
            return (await TheExecutorOf(container)).Schema;
        }

        /// <summary>The shared schema. What it logs from here on, in the caller's flow of execution, goes to the caller's log.</summary>
        // Not async on purpose: what an async method puts in an AsyncLocal is gone for its caller when it returns.
        public static Task<IRequestExecutor> AskedWithTheLog(ILoggerFactory log)
        {
            var schema = Shared.Value;
            SharedLog.Asking.Value = log;
            return schema;
        }

        private static ServiceProvider TheContainer(ILoggerFactory log, Action<IRequestExecutorBuilder>? moreSchema)
        {
            var services = new ServiceCollection();
            services.AddSingleton(log);
            services.AddLogging();
            services.AddAccess();
            services.AddOrganisationSetup();
            services.AddReports();
            services.AddFlowMetrics();
            var schema = Program.AddGraphQlSchema(services);
            moreSchema?.Invoke(schema);
            return services.BuildServiceProvider();
        }

        private static async Task<IRequestExecutor> TheExecutorOf(ServiceProvider container)
            => await container.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();

        /// <summary>Passes each line on to the log of the scenario that is asking, and drops it when nobody is.</summary>
        private sealed class LogOfWhoeverAsks : ILoggerFactory
        {
            // Test classes run in parallel, so each flow of execution names its own log.
            public AsyncLocal<ILoggerFactory?> Asking { get; } = new();

            public ILogger CreateLogger(string categoryName) => new PassedOn(Asking, categoryName);

            public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException("WHAT: a log provider was added to the shared schema. WHY: it writes to the log of the scenario that asks and has no provider of its own. HOW: add the provider to the services of the scenario, in the standIns of GivenAccessRulesAreOn.");

            public void Dispose()
            {
                // Nothing is held: each log belongs to its scenario.
            }

            // The schema keeps its loggers, so which log a line belongs to is decided when it is written.
            private sealed class PassedOn(AsyncLocal<ILoggerFactory?> asking, string category) : ILogger
            {
                private ILogger? Now => asking.Value?.CreateLogger(category);

                public IDisposable? BeginScope<TState>(TState state)
                    where TState : notnull => Now?.BeginScope(state);

                public bool IsEnabled(LogLevel logLevel) => Now?.IsEnabled(logLevel) ?? false;

                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                    => Now?.Log(logLevel, eventId, state, exception, formatter);
            }
        }
    }
}
