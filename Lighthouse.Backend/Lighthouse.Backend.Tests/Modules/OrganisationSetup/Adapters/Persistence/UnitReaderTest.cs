using System.Collections;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// What Organisation set-up and the connection delete read about Teams and Portfolios: the rows of a real
    /// database, a Team and a Portfolio that share a number kept apart, and a connection that two Teams use
    /// answering "in use" instead of failing. The reader is taken from the container by its public contract.
    /// </summary>
    [TestFixture]
    public class UnitReaderTest
    {
        private const int SharedNumber = 7;

        private static readonly string[] ThreeTeamsInNumberOrder = ["3 Billing Crew", "7 Payments Crew", "9 Search Crew"];

        private static readonly string[] TwoPortfoliosInNumberOrder = ["2 Platform Move", "7 Checkout Revamp"];

        private static readonly int[] BillingAndSearchCrewNumbers = [3, 9];

        private static readonly int[] PlatformMoveNumber = [5];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = UnitPorts.NewHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task A_team_and_a_portfolio_that_share_a_number_are_found_apart_with_their_connection_loaded_and_tracked()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.Add(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection));
                context.Features.Add(UnitPorts.AFeature(SharedNumber, "Mobile checkout"));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var team = (Team?)await reader.Ask("FindTeam", SharedNumber);
            var portfolio = (Portfolio?)await reader.Ask("FindPortfolio", SharedNumber);
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team?.Name, Is.EqualTo("Payments Crew"), $"WHAT: Team {SharedNumber} came back as '{team?.Name}'. WHY: a Team and a Portfolio with the same number are different units. HOW: look a Team up in the Team table only.");
                Assert.That(portfolio?.Name, Is.EqualTo("Checkout Revamp"), $"WHAT: Portfolio {SharedNumber} came back as '{portfolio?.Name}'. WHY: a Team and a Portfolio with the same number are different units. HOW: look a Portfolio up in the Portfolio table only.");
                Assert.That(team?.WorkTrackingSystemConnection?.Options, Is.Not.Empty, "WHAT: the Team's connection came without its options. WHY: callers read the connection's settings off the Team they find. HOW: keep the loading the repository gives.");
                Assert.That(team is null ? EntityState.Detached : context.Entry(team).State, Is.EqualTo(EntityState.Unchanged), "WHAT: the Team found is not tracked. WHY: callers change it and save it. HOW: return the tracked row the repository returns.");
                Assert.That(portfolio is null ? EntityState.Detached : context.Entry(portfolio).State, Is.EqualTo(EntityState.Unchanged), "WHAT: the Portfolio found is not tracked. WHY: callers change it and save it. HOW: return the tracked row the repository returns.");
            }
        }

        [Test]
        public async Task A_number_that_only_a_team_uses_finds_no_portfolio_and_no_other_team()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context => context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection)));

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var portfolio = await reader.Ask("FindPortfolio", SharedNumber);
            var otherTeam = await reader.Ask("FindTeam", 404);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio, Is.Null, $"WHAT: Portfolio {SharedNumber} was found although only a Team has that number. WHY: units are numbered per level. HOW: look a Portfolio up in the Portfolio table.");
                Assert.That(otherTeam, Is.Null, "WHAT: Team 404 was found. WHY: nobody uses that number. HOW: answer nothing for a number without a row.");
            }
        }

        [Test]
        public async Task Every_team_and_every_portfolio_is_listed_by_number_with_its_name()
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(9, "Search Crew", connection), UnitPorts.ATeam(3, "Billing Crew", connection), UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.AddRange(UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", connection), UnitPorts.APortfolio(2, "Platform Move", connection));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var teams = ((IEnumerable)(await reader.Ask("AllTeams"))!).Cast<Team>().Select(team => $"{team.Id} {team.Name}");
            var portfolios = ((IEnumerable)(await reader.Ask("AllPortfolios"))!).Cast<Portfolio>().Select(portfolio => $"{portfolio.Id} {portfolio.Name}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EqualTo(ThreeTeamsInNumberOrder), "WHAT: the Teams listed differ from the stored three. WHY: directory and checks read every Team once, in number order. HOW: list the Team table and nothing else.");
                Assert.That(portfolios, Is.EqualTo(TwoPortfoliosInNumberOrder), "WHAT: the Portfolios listed differ from the stored two. WHY: directory and checks read every Portfolio once, in number order. HOW: list the Portfolio table and nothing else.");
            }
        }

        [Test]
        public async Task The_units_stored_on_a_connection_are_only_that_connections_and_come_untracked_with_its_field_definitions()
        {
            var connection = await UnitPorts.AConnection(harness, "Story Points");
            var other = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(UnitPorts.ATeam(3, "Billing Crew", connection), UnitPorts.ATeam(SharedNumber, "Payments Crew", other), UnitPorts.ATeam(9, "Search Crew", connection));
                context.Portfolios.AddRange(UnitPorts.APortfolio(5, "Platform Move", connection), UnitPorts.APortfolio(SharedNumber, "Checkout Revamp", other));
            });

            using var scope = harness.NewScope();
            var reader = UnitPorts.Reader(scope);
            var teams = ((IEnumerable)(await reader.Ask("TeamsStoredOnConnection", connection))!).Cast<Team>().ToList();
            var portfolios = ((IEnumerable)(await reader.Ask("PortfoliosStoredOnConnection", connection))!).Cast<Portfolio>().ToList();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams.Select(team => team.Id), Is.EquivalentTo(BillingAndSearchCrewNumbers), "WHAT: the Teams stored on the connection are not exactly Billing Crew and Search Crew. WHY: the connection check compares what is stored on this connection only. HOW: filter by the connection's number.");
                Assert.That(portfolios.Select(portfolio => portfolio.Id), Is.EquivalentTo(PlatformMoveNumber), "WHAT: the Portfolios stored on the connection are not exactly Platform Move. WHY: the connection check compares what is stored on this connection only. HOW: filter by the connection's number.");
                Assert.That(teams.Select(team => context.Entry(team).State), Is.All.EqualTo(EntityState.Detached), "WHAT: a Team came back tracked. WHY: the check reads the stored copy and must not save it by accident. HOW: read without tracking.");
                Assert.That(teams.SelectMany(team => team.WorkTrackingSystemConnection.AdditionalFieldDefinitions).Select(field => field.DisplayName), Is.All.EqualTo("Story Points"), "WHAT: a Team's connection came without its additional fields. WHY: the check compares the fields a unit stored against the connection's. HOW: include the connection's field definitions.");
            }
        }

        [TestCase(0, 0, false, TestName = "A_connection_no_unit_uses_is_not_in_use")]
        [TestCase(1, 0, true, TestName = "A_connection_one_team_uses_is_in_use")]
        [TestCase(2, 0, true, TestName = "A_connection_two_teams_use_is_in_use")]
        [TestCase(0, 1, true, TestName = "A_connection_one_portfolio_uses_is_in_use")]
        [TestCase(0, 2, true, TestName = "A_connection_two_portfolios_use_is_in_use")]
        public async Task A_connection_is_in_use_when_any_team_or_portfolio_stores_it(int teams, int portfolios, bool expected)
        {
            var asked = await UnitPorts.AConnection(harness);
            await UnitPorts.AUnitsStoredOn(harness, asked, teams, portfolios);

            using var scope = harness.NewScope();
            var inUse = Convert.ToBoolean(await UnitPorts.Reader(scope).Ask("AnyOnConnection", asked));

            Assert.That(inUse, Is.EqualTo(expected), $"WHAT: a connection stored by {teams} Teams and {portfolios} Portfolios answered in use = {inUse}. WHY: the delete check must say yes for one or more units and no for none, and another connection's units are not this one's. HOW: answer with an existence query on this connection.");
        }

        [TestCase(UnitId.TeamLevel, SharedNumber, true, TestName = "A_team_number_is_found_on_the_team_level")]
        [TestCase(UnitId.PortfolioLevel, SharedNumber, false, TestName = "A_team_number_is_not_a_portfolio_on_the_portfolio_level")]
        [TestCase(UnitId.PortfolioLevel, 8, true, TestName = "A_portfolio_number_is_found_on_the_portfolio_level")]
        [TestCase(UnitId.TeamLevel, 8, false, TestName = "A_portfolio_number_is_not_a_team_on_the_team_level")]
        public async Task A_unit_exists_only_on_the_level_it_is_stored_on(string level, int number, bool expected)
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.Add(UnitPorts.ATeam(SharedNumber, "Payments Crew", connection));
                context.Portfolios.Add(UnitPorts.APortfolio(8, "Checkout Revamp", connection));
                context.Features.AddRange(UnitPorts.AFeature(SharedNumber, "Mobile checkout"), UnitPorts.AFeature(8, "Saved baskets"));
            });

            using var scope = harness.NewScope();
            var exists = Convert.ToBoolean(await UnitPorts.Reader(scope).Ask("Exists", new UnitId(level, number)));

            Assert.That(exists, Is.EqualTo(expected), $"WHAT: the {level} unit {number} answered exists = {exists}. WHY: a Team, a Portfolio and a Feature may share a number, so the level decides the table. HOW: look the unit up on its own level only.");
        }

        [TestCase(2, 0, TestName = "Deleting_a_connection_that_two_teams_use_answers_conflict")]
        [TestCase(0, 2, TestName = "Deleting_a_connection_that_two_portfolios_use_answers_conflict")]
        [TestCase(1, 0, TestName = "Deleting_a_connection_that_one_team_uses_answers_conflict")]
        public async Task Deleting_a_connection_that_units_use_is_refused_with_a_conflict(int teams, int portfolios)
        {
            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.AUnitsStoredOn(harness, connection, teams, portfolios);

            using var scope = harness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionController>(scope.ServiceProvider);
            var answer = await Answer(() => controller.DeleteWorkTrackingSystemConnectionAsync(connection));

            Assert.That(answer, Is.InstanceOf<ConflictObjectResult>(), $"WHAT: deleting a connection that {teams} Teams and {portfolios} Portfolios use did not answer 409 conflict: {answer}. WHY: the documented answer is that a connection in use cannot be deleted, never a server error. HOW: ask the unit reader whether any unit uses the connection.");
        }

        private static async Task<object> Answer(Func<Task<ActionResult>> delete)
        {
            try
            {
                return await delete();
            }
            catch (InvalidOperationException failure)
            {
                return $"the delete failed with {failure.GetType().Name}: {failure.Message}";
            }
        }

        /// <summary>Takes the two ports from a container by their public contract and drives them by member name, so a test compiles whether or not the port is in the product yet.</summary>
        internal static class UnitPorts
        {
            private const string ContractsNamespace = "Lighthouse.Backend.Modules.OrganisationSetup.Contracts";

            private const string AdaptersNamespace = "Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence";

            public static ServicePortHarness NewHarness() => new(Register);

            public static Port Reader(IServiceScope scope) => TheContract(scope, "IUnitReader");

            public static Port Store(IServiceScope scope) => TheContract(scope, "IUnitStore");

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

            private static void Register(IServiceCollection services)
            {
                services.AddScoped<TeamRepository>();
                services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
                services.AddScoped<PortfolioRepository>();
                services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
                services.AddSingleton(new Moq.Mock<ILicenseService>().Object);
                services.AddSingleton(new Moq.Mock<IWorkTrackingConnectorFactory>().Object);
                services.AddSingleton(new Moq.Mock<IConnectionSaveService>().Object);

                foreach (var port in new[] { "Reader", "Store" })
                {
                    var contract = typeof(Team).Assembly.GetType($"{ContractsNamespace}.IUnit{port}");
                    var adapter = typeof(Team).Assembly.GetType($"{AdaptersNamespace}.Unit{port}");
                    if (contract is not null && adapter is not null)
                    {
                        services.AddScoped(contract, provider => ActivatorUtilities.CreateInstance(provider, adapter));
                    }
                }
            }

            private static Port TheContract(IServiceScope scope, string contractName)
            {
                var contract = typeof(Team).Assembly.GetType($"{ContractsNamespace}.{contractName}");
                var instance = contract is null ? null : scope.ServiceProvider.GetService(contract);

                return instance is null
                    ? throw new AssertionException($"WHAT: {contractName} cannot be taken from the container. WHY: Organisation set-up reads and writes Teams and Portfolios through this port, not through a repository. HOW: add {ContractsNamespace}.{contractName} and its adapter under {AdaptersNamespace}, and register it in the Organisation set-up module.")
                    : new Port(contract!, instance);
            }

            internal sealed class Port(Type contract, object instance)
            {
                public async Task<object?> Ask(string member, params object[] arguments)
                {
                    var method = contract.GetMethods().FirstOrDefault(candidate => candidate.Name == member && Accepts(candidate, arguments))
                        ?? throw new AssertionException($"WHAT: {contract.Name} has no member {member} taking {arguments.Length} argument(s) of the kind given. WHY: Organisation set-up asks for exactly this. HOW: add {member} to {contract.Name}.");

                    object? result;
                    try
                    {
                        result = method.Invoke(instance, arguments);
                    }
                    catch (TargetInvocationException failure)
                    {
                        ExceptionDispatchInfo.Capture(failure.InnerException!).Throw();
                        throw;
                    }

                    if (result is not Task task)
                    {
                        return result;
                    }

                    await task;

                    return task.GetType().IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
                }

                private static bool Accepts(MethodInfo method, object[] arguments)
                {
                    var parameters = method.GetParameters();

                    return parameters.Length == arguments.Length
                        && parameters.Zip(arguments).All(pair => pair.First.ParameterType.IsInstanceOfType(pair.Second));
                }
            }
        }
    }
}
