using System.Security.Claims;
using System.Text.Json;
using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Host;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// Building the schema is the dear part of a scenario, so the scenarios share one. Each still answers from its own
    /// database and stand-ins, knows only the fields it added itself and keeps its own log.
    /// </summary>
    [TestFixture]
    public class CasesShareOneGraphQlSchemaTest
    {
        private const int Leaf = 1;

        private const int Upper = 2;

        private const int Seven = 7;

        private readonly List<ACase> cases = [];

        [TearDown]
        public async Task RemoveWhatEveryCaseMade()
        {
            foreach (var one in cases)
            {
                await one.RemoveTheScenariosDatabase();
            }

            cases.Clear();
        }

        [Test]
        public async Task Cases_alive_at_the_same_time_are_answered_without_a_schema_built_from_their_own_services()
        {
            var firstLog = new LoggersAskedFor();
            var secondLog = new LoggersAskedFor();
            var first = await ACaseWithAReport("Only in the first", services => services.AddSingleton<ILoggerProvider>(firstLog));
            var second = await ACaseWithAReport("Only in the second", services => services.AddSingleton<ILoggerProvider>(secondLog));

            var firstAnswer = await first.AsksForTheReports();
            var secondAnswer = await second.AsksForTheReports();

            // The schema takes a logger for unexpected errors while it is built, from the services it is built from.
            var ofTheSchema = typeof(UnexpectedGraphQlErrors).FullName;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstAnswer, Does.Contain("Only in the first"), $"WHAT: the first case was answered {firstAnswer}. WHY: the rows below are about a case that was answered. HOW: answer each case from its own services.");
                Assert.That(secondAnswer, Does.Contain("Only in the second"), $"WHAT: the second case was answered {secondAnswer}. WHY: the rows below are about a case that was answered. HOW: answer each case from its own services.");
                Assert.That(firstLog.Categories, Is.Not.Empty, "WHAT: the first case's log was asked for no logger at all. WHY: the row below would then see nothing. HOW: keep the logger provider of the case among its services.");
                Assert.That(firstLog.Categories, Has.None.EqualTo(ofTheSchema), "WHAT: a schema was built from the first case's services. WHY: building it is the dear part, and one built schema serves every case that adds nothing. HOW: ask the shared schema and hand the case's services over with the request.");
                Assert.That(secondLog.Categories, Has.None.EqualTo(ofTheSchema), "WHAT: a schema was built from the second case's services. WHY: building it is the dear part, and one built schema serves every case that adds nothing. HOW: ask the shared schema and hand the case's services over with the request.");
            }
        }

        [Test]
        public async Task Tests_that_only_read_the_schema_are_handed_the_same_one()
        {
            var once = await TheSchemaLighthouseBuilds.With();

            var again = await TheSchemaLighthouseBuilds.With();

            Assert.That(ReferenceEquals(once, again), Is.True, "WHAT: the schema was built again for a second reader. WHY: a test that adds nothing reads the one schema all cases share. HOW: build it once and hand out that one when nothing is added.");
        }

        [Test]
        public async Task Each_case_is_answered_from_its_own_database_and_its_own_stand_ins()
        {
            var nothingToList = new Mock<IReportQueries>();
            nothingToList.Setup(queries => queries.List(It.IsAny<ReportOwner>())).Returns(ReportOutcome<ReportList>.NotFound());
            var first = await ACaseWithAReport("Only in the first");
            var second = await ACaseWithAReport("Only in the second");
            var standingIn = await ACaseWithAReport("Behind the stand-in", services => services.AddSingleton(nothingToList.Object));

            var firstAnswer = await first.AsksForTheReports();
            var standInAnswer = await standingIn.AsksForTheReports();
            var secondAnswer = await second.AsksForTheReports();
            var firstAgain = await first.AsksForTheReports();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstAnswer, Does.Contain("Only in the first").And.Not.Contain("Only in the second"), $"WHAT: the first case was answered {firstAnswer}. WHY: a case reads its own database only. HOW: hand the case's services over with each request.");
                Assert.That(secondAnswer, Does.Contain("Only in the second").And.Not.Contain("Only in the first"), $"WHAT: the second case was answered {secondAnswer}. WHY: a case reads its own database only. HOW: hand the case's services over with each request.");
                Assert.That(standInAnswer, Does.Contain("not-found").And.Not.Contain("Behind the stand-in"), $"WHAT: the case with a stand-in was answered {standInAnswer}. WHY: a case that puts a stand-in in place of a service gets it. HOW: let the request resolve services from its own case.");
                Assert.That(firstAgain, Is.EqualTo(firstAnswer), $"WHAT: after the other cases had asked, the first was answered {firstAgain}. WHY: a stand-in or data of another case must not reach it. HOW: keep nothing of a case in what the cases share.");
            }
        }

        [Test]
        public async Task A_field_one_case_added_is_unknown_to_the_other()
        {
            const string query = "{ unitByAnotherWay { reports { reports { name } } } }";
            var adding = await ACaseWithAReport("Reached the other way", level: Upper, moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());
            var plain = await ACaseWithAReport("Reached the other way", level: Upper);

            var withTheField = await adding.Asks(query);
            var without = await plain.Asks(query);

            var refused = JsonElement.Parse(without);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(withTheField, Does.Contain("Reached the other way").And.Not.Contain("errors"), $"WHAT: the case that added a field was answered {withTheField}. WHY: a case that adds to the schema gets its addition. HOW: build a schema of its own for a case that adds to it.");
                Assert.That(refused.TryGetProperty("errors", out _) && !refused.TryGetProperty("data", out _) && without.Contains("unitByAnotherWay", StringComparison.Ordinal), Is.True, $"WHAT: the case that added nothing was answered {without}. WHY: a field another case added must be unknown to it. HOW: never add to the shared schema.");
            }
        }

        [Test]
        public async Task An_unexpected_error_is_in_the_log_of_the_case_it_happened_in_only()
        {
            // Both cases are inside their request before either of them fails, as when classes run in parallel.
            using var bothAreAsking = new Barrier(2);
            var first = await ACaseWithAReport("First", services => services.AddSingleton(QueriesThatBreak("broke in the first case", bothAreAsking)));
            var second = await ACaseWithAReport("Second", services => services.AddSingleton(QueriesThatBreak("broke in the second case", bothAreAsking)));

            await Task.WhenAll(Task.Run(first.AsksForTheReports), Task.Run(second.AsksForTheReports));

            var firstSaid = string.Join(" | ", first.Errors);
            var secondSaid = string.Join(" | ", second.Errors);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstSaid, Does.Contain("broke in the first case").And.Not.Contain("broke in the second case"), $"WHAT: the first case's log says: {firstSaid}. WHY: a case's log holds its own errors, all of them and no other's. HOW: pass each line of the shared schema to the case that is asking, named per request.");
                Assert.That(secondSaid, Does.Contain("broke in the second case").And.Not.Contain("broke in the first case"), $"WHAT: the second case's log says: {secondSaid}. WHY: a case's log holds its own errors, all of them and no other's. HOW: pass each line of the shared schema to the case that is asking, named per request.");
            }
        }

        private static IReportQueries QueriesThatBreak(string cause, Barrier bothAreAsking)
        {
            var queries = new Mock<IReportQueries>();
            queries.Setup(asked => asked.List(It.IsAny<ReportOwner>())).Returns<ReportOwner>(_ =>
                throw new InvalidOperationException(bothAreAsking.SignalAndWait(TimeSpan.FromSeconds(10)) ? cause : "the other case never asked"));
            return queries.Object;
        }

        private async Task<ACase> ACaseWithAReport(string name, Action<IServiceCollection>? standIns = null, Action<IRequestExecutorBuilder>? moreSchema = null, int level = Leaf)
        {
            var one = new ACase();
            cases.Add(one);
            await one.Has(level, name, standIns, moreSchema);
            return one;
        }

        /// <summary>One scenario of its own, so that a test can hold several at once. It has no tests, so none is found in it.</summary>
        private sealed class ACase : GraphQlAtThePortTest
        {
            private int level;

            public IReadOnlyCollection<string> Errors => ErrorsLogged;

            public async Task Has(int unitLevel, string report, Action<IServiceCollection>? standIns, Action<IRequestExecutorBuilder>? moreSchema)
            {
                level = unitLevel;
                await GivenAccessRulesAreOn(standIns, moreSchema);
                await GivenAUnit(level, Seven, new ReportToStore(1, report));
            }

            public Task<string> AsksForTheReports() => WhenTheReportsAreAsked(AlexWhoMayReadAll, level, Seven);

            public Task<string> Asks(string query) => WhenAsked(AlexWhoMayReadAll, query);

            private static ClaimsPrincipal AlexWhoMayReadAll => Alex;
        }

        /// <summary>Notes which loggers a case's log is asked for, and writes nothing.</summary>
        private sealed class LoggersAskedFor : ILoggerProvider, ILogger
        {
            public System.Collections.Concurrent.ConcurrentQueue<string> Categories { get; } = new();

            public ILogger CreateLogger(string categoryName)
            {
                Categories.Enqueue(categoryName);
                return this;
            }

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => false;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                // Only which loggers are asked for matters here.
            }

            public void Dispose()
            {
                // Nothing is held.
            }
        }
    }
}
