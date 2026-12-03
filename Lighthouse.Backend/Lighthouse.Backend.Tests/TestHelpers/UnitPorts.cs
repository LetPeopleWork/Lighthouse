using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>The container of a test: the real repositories and the two unit ports as the module registers them.</summary>
    internal static class UnitPorts
    {
        public const string ConnectionReaderName = "Lighthouse.Backend.Modules.TrackerIntegration.Contracts.IConnectionReader";

        public const string ConnectionStoreName = "Lighthouse.Backend.Modules.TrackerIntegration.Contracts.IConnectionStore";

        public static ServicePortHarness NewHarness() => new(Register);

        /// <summary>The same container, with what a scenario builds the product differently registered on top.</summary>
        public static ServicePortHarness NewHarness(Action<IServiceCollection> registeredLast) => new(services =>
        {
            Register(services);
            registeredLast(services);
        });

        /// <summary>Looked up by name so that a test of a port that is not built yet fails on its answer, not on compiling.</summary>
        public static Type? ConnectionPortType(string portName) => typeof(WorkTrackingSystemConnection).Assembly.GetType(portName);

        public static WorkTrackingSystemConnection? FindConnection(IServiceScope scope, int connectionId)
            => (WorkTrackingSystemConnection?)CallPort(scope, ConnectionReaderName, "Find", connectionId);

        public static IReadOnlyList<WorkTrackingSystemConnection> AllConnections(IServiceScope scope)
            => (IReadOnlyList<WorkTrackingSystemConnection>)CallPort(scope, ConnectionReaderName, "All")!;

        public static bool ConnectionExists(IServiceScope scope, int connectionId)
            => (bool)CallPort(scope, ConnectionReaderName, "Exists", connectionId)!;

        public static void AddConnection(IServiceScope scope, WorkTrackingSystemConnection connection)
            => CallPort(scope, ConnectionStoreName, "Add", connection);

        public static void UpdateConnection(IServiceScope scope, WorkTrackingSystemConnection connection)
            => CallPort(scope, ConnectionStoreName, "Update", connection);

        public static void RemoveConnection(IServiceScope scope, int connectionId)
            => CallPort(scope, ConnectionStoreName, "Remove", connectionId);

        public static async Task SaveConnectionChanges(IServiceScope scope)
            => await (Task)CallPort(scope, ConnectionStoreName, "SaveChanges")!;

        public static IUnitReader Reader(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUnitReader>();

        public static IUnitStore Store(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUnitStore>();

        public static Team ATeam(int number, string name, int connectionId)
            => new() { Id = number, Name = name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };

        public static Portfolio APortfolio(int number, string name, int connectionId)
            => new() { Id = number, Name = name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };

        public static Feature AFeature(int number, string name)
            => new() { Id = number, Name = name, ReferenceId = $"F-{number}", Order = "1" };

        public static async Task<int> AConnection(ServicePortHarness harness, params string[] additionalFields)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.AdditionalFieldDefinitions.AddRange(additionalFields.Select(field => new AdditionalFieldDefinition { DisplayName = field, Reference = field }));
            await Stored(harness, context => context.WorkTrackingSystemConnections.Add(connection));

            return connection.Id;
        }

        public static async Task AUnitsStoredOn(ServicePortHarness harness, int connectionId, int teams, int portfolios)
        {
            var other = await AConnection(harness);
            await Stored(harness, context =>
            {
                context.Teams.AddRange(Enumerable.Range(1, teams).Select(number => ATeam(number, $"Crew {number}", connectionId)));
                context.Portfolios.AddRange(Enumerable.Range(1, portfolios).Select(number => APortfolio(number, $"Portfolio {number}", connectionId)));
                context.Teams.Add(ATeam(50, "Elsewhere Crew", other));
                context.Portfolios.Add(APortfolio(50, "Elsewhere Portfolio", other));
            });
        }

        public static async Task Stored(ServicePortHarness harness, Action<LighthouseAppContext> add)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            add(context);
            await context.SaveChangesAsync();
        }

        private static object? CallPort(IServiceScope scope, string portName, string member, params object[] arguments)
        {
            var type = ConnectionPortType(portName);

            Assert.That(type, Is.Not.Null, $"WHAT: the port {portName} does not exist in the production assembly. WHY: callers need a closed, named surface over connections instead of the repository. HOW: declare the interface in the Tracker integration contracts.");

            var port = scope.ServiceProvider.GetService(type!);

            Assert.That(port, Is.Not.Null, $"WHAT: the container resolves no {type!.Name}. WHY: a caller that asks for the port gets nothing and cannot start. HOW: register the port, scoped, in the Tracker integration module.");

            var method = type.GetMethods().SingleOrDefault(candidate => candidate.Name == member);

            Assert.That(method, Is.Not.Null, $"WHAT: {type.Name} has no member {member}. WHY: callers need this named read or write instead of the repository. HOW: declare {member} on the port and implement it in its adapter.");
            

            try
            {
                return method!.Invoke(port, arguments);
            }
            catch (TargetInvocationException failure) when (failure.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(failure.InnerException).Throw();
                throw;
            }
        }

        private static void Register(IServiceCollection services)
        {
            services.AddTrackerIntegration(new ConfigurationBuilder().Build());
            services.AddScoped<TeamRepository>();
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddSingleton(new Moq.Mock<ILicenseService>().Object);
            services.AddSingleton(new Moq.Mock<IWorkTrackingConnectorFactory>().Object);
            services.AddSingleton(new Moq.Mock<IConnectionSaveService>().Object);

            services.AddScoped<IUnitReader, UnitReader>();
            services.AddScoped<IUnitStore, UnitStore>();
        }

        public sealed record OptionSpec(string Key, string Value, bool IsSecret);

        public sealed record ConnectionSpec(string Name, WorkTrackingSystems System, IReadOnlyList<OptionSpec> Options, IReadOnlyList<string> Fields, int WriteBackMappings);

        /// <summary>
        /// Seeded sets of connections: 0 to 15 connections with 0 to 6 options each, secret and plain mixed, with
        /// optional additional fields and write-back mappings. The case is chosen first from a closed list, so a set
        /// with no connection, one with a secret option and one with no options are always among the cases.
        /// </summary>
        public static class ConnectionSets
        {
            private const int Seeds = 12;

            private const int MostConnections = 15;

            private const int MostOptions = 6;

            private static readonly WorkTrackingSystems[] Systems = [WorkTrackingSystems.Jira, WorkTrackingSystems.AzureDevOps, WorkTrackingSystems.Linear];

            public static IReadOnlyList<ConnectionSpec> For(int seed)
            {
                var random = new Random(seed);

                return (seed % 4) switch
                {
                    0 => [],
                    1 => [Connection(random, seed, 0, forcedSecretOption: true, noOptions: false)],
                    2 => [Connection(random, seed, 0, forcedSecretOption: false, noOptions: true)],
                    _ => [.. Enumerable.Range(0, random.Next(1, MostConnections + 1)).Select(index => Connection(random, seed, index, forcedSecretOption: false, noOptions: false))],
                };
            }

            /// <summary>
            /// Checks each seeded set; on the first set that fails, halves the connection list and then each option
            /// list for as long as the failure stays, and reports the seed with the smallest failing set.
            /// </summary>
            public static async Task<string?> FirstFailure(Func<IReadOnlyList<ConnectionSpec>, Task<string?>> check)
            {
                foreach (var seed in Enumerable.Range(1, Seeds))
                {
                    var set = For(seed);
                    if (await check(set) is null)
                    {
                        continue;
                    }

                    var smallest = await Halved(set, async candidate => await check(candidate) is not null);

                    return $"seed {seed}, smallest failing set of {smallest.Count} connections [{string.Join("; ", smallest.Select(spec => $"{spec.Name} with {spec.Options.Count} options"))}]: {await check(smallest)}";
                }

                return null;
            }

            public static async Task<IReadOnlyList<int>> Stored(ServicePortHarness harness, IReadOnlyList<ConnectionSpec> set)
            {
                using var scope = harness.NewScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connections = set.Select(Built).ToList();
                context.WorkTrackingSystemConnections.AddRange(connections);
                await context.SaveChangesAsync();

                return [.. connections.Select(connection => connection.Id)];
            }

            public static string Described(WorkTrackingSystemConnection connection)
                => $"{connection.Name}|{connection.WorkTrackingSystem}|{string.Join(",", connection.Options.OrderBy(option => option.Key).Select(option => $"{option.Key}={option.Value}/{option.IsSecret}"))}|{string.Join(",", connection.AdditionalFieldDefinitions.OrderBy(field => field.Reference).Select(field => field.Reference))}|{connection.WriteBackMappingDefinitions.Count}";

            public static string Described(ConnectionSpec spec)
                => $"{spec.Name}|{spec.System}|{string.Join(",", spec.Options.OrderBy(option => option.Key).Select(option => $"{option.Key}={option.Value}/{option.IsSecret}"))}|{string.Join(",", spec.Fields.Order())}|{spec.WriteBackMappings}";

            private static WorkTrackingSystemConnection Built(ConnectionSpec spec)
            {
                var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(spec.System);
                connection.Name = spec.Name;
                connection.Options.Clear();
                connection.Options.AddRange(spec.Options.Select(option => new WorkTrackingSystemConnectionOption { Key = option.Key, Value = option.Value, IsSecret = option.IsSecret }));
                connection.AdditionalFieldDefinitions.AddRange(spec.Fields.Select(field => new AdditionalFieldDefinition { DisplayName = field, Reference = field }));
                connection.WriteBackMappingDefinitions.AddRange(Enumerable.Range(0, spec.WriteBackMappings).Select(_ => new WriteBackMappingDefinition()));

                return connection;
            }

            private static ConnectionSpec Connection(Random random, int seed, int index, bool forcedSecretOption, bool noOptions)
            {
                var optionCount = noOptions ? 0 : random.Next(forcedSecretOption ? 1 : 0, MostOptions + 1);
                var options = Enumerable.Range(0, optionCount)
                    .Select(position => new OptionSpec($"key-{position}", $"value-{seed}-{index}-{position}", (forcedSecretOption && position == 0) || random.Next(2) == 0))
                    .ToList();

                return new ConnectionSpec(
                    $"Connection {seed}-{index}",
                    Systems[random.Next(Systems.Length)],
                    options,
                    [.. Enumerable.Range(0, random.Next(0, 4)).Select(field => $"field-{seed}-{index}-{field}")],
                    random.Next(0, 3));
            }

            private static async Task<IReadOnlyList<ConnectionSpec>> Halved(IReadOnlyList<ConnectionSpec> set, Func<IReadOnlyList<ConnectionSpec>, Task<bool>> stillFails)
            {
                var current = set;
                var smaller = true;

                while (smaller && current.Count > 1)
                {
                    var half = current.Count / 2;
                    IReadOnlyList<ConnectionSpec> first = [.. current.Take(half)];
                    IReadOnlyList<ConnectionSpec> second = [.. current.Skip(half)];
                    if (await stillFails(first))
                    {
                        current = first;
                    }
                    else if (await stillFails(second))
                    {
                        current = second;
                    }
                    else
                    {
                        smaller = false;
                    }
                }

                for (var index = 0; index < current.Count; index++)
                {
                    while (current[index].Options.Count > 1)
                    {
                        var kept = current[index].Options.Take(current[index].Options.Count / 2).ToList();
                        IReadOnlyList<ConnectionSpec> candidate = [.. current.Select((spec, position) => position == index ? spec with { Options = kept } : spec)];
                        if (!await stillFails(candidate))
                        {
                            break;
                        }

                        current = candidate;
                    }
                }

                return current;
            }
        }
    }
}
