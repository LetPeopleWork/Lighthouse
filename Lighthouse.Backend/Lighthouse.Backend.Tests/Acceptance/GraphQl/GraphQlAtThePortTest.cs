using System.Globalization;
using System.IO.Pipelines;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using HotChocolate.Transport.Formatters;
using HotChocolate.Types;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// Asks the GraphQL schema in process, with no web host: the schema Lighthouse itself builds, the real access rules, the
    /// real report services and a database per scenario. Alex is System Admin and may read every unit; Ines reads only what
    /// a scenario gives her. It is nine in the morning of Friday 2 Oct 2026 in Zurich.
    /// </summary>
    public abstract class GraphQlAtThePortTest
    {
        protected const string ReportsOfOneUnit =
            "query UnitReports($level: Int!, $number: Int!) { unit(level: $level, number: $number) { level number reports { reports { id name templateKey createdOn thenRebuildable } } reportCreation { blockedByLimit freeLimit } } }";

        /// <summary>The list alone, for every scenario that is not about what may still be created.</summary>
        protected const string ReportsListedOfOneUnit =
            "query UnitReports($level: Int!, $number: Int!) { unit(level: $level, number: $number) { level number reports { reports { id name templateKey createdOn thenRebuildable } } } }";

        protected const string OneReportOfOneUnit =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { id name templateKey createdOn concurrencyToken shownMetricKeys thenAndNow { thenWindow { start end lengthDays } nowWindow { start end lengthDays } thenRebuildable metrics { key atThen { number value sampleSize absentReason } atNow { number value sampleSize absentReason } } } } refusal { reason earliestStart } } } }";

        protected static readonly ClaimsPrincipal Alex = SignedIn("oidc|alex-chen");

        protected static readonly ClaimsPrincipal Ines = SignedIn("oidc|ines-moreau");

        protected static readonly ClaimsPrincipal Nobody = new(new ClaimsIdentity());

        private readonly ErrorsKept log = new();

        private ServicePortHarness? harness;

        // The schema runs in a container of its own, built from the same registrations over the same database: what holds the
        // schema can only be disposed asynchronously, and the harness disposes its container synchronously.
        private ServiceProvider? whereTheSchemaRuns;

        [TearDown]
        public async Task RemoveTheScenariosDatabase()
        {
            if (whereTheSchemaRuns is not null)
            {
                await whereTheSchemaRuns.DisposeAsync();
                whereTheSchemaRuns = null;
            }

            harness?.Dispose();
            harness = null;
            log.Entries.Clear();
        }

        protected IReadOnlyCollection<string> ErrorsLogged => log.Entries;

        // --- Given ---

        /// <summary>Sign-in and the access rules are on. What a scenario stands in for, or adds to the schema, it names here.</summary>
        protected async Task GivenAccessRulesAreOn(Action<IServiceCollection>? standIns = null, Action<IRequestExecutorBuilder>? moreSchema = null)
        {
            Compose(rulesOn: true, premium: true, standIns, moreSchema);
            await Seed(context => context.UserProfiles.AddRange(AProfileOf(Alex, "Alex Chen"), AProfileOf(Ines, "Ines Moreau")));

            // Until a System Admin exists, everyone may set the installation up, so no role on a unit would matter.
            var made = await Access(port => port.GrantSystemAdminAsync(ProfileOf(Alex)));
            Assert.That(made.Succeeded, Is.True, made.Message);
        }

        protected void GivenAccessRulesAreOffAndNoPremiumLicence() => GivenAccessRulesAreOff(premium: false);

        protected void GivenAccessRulesAreOff(bool premium) => Compose(rulesOn: false, premium, null, null);

        protected async Task<UnitId> GivenAUnit(int level, int number, params ReportToStore[] reports)
        {
            var unit = new UnitId(LevelId.FromNumber(level), number);
            await Seed(context =>
            {
                if (unit.Level.IsUpper)
                {
                    context.Portfolios.Add(AnUpperUnit(unit));
                }
                else
                {
                    context.Teams.Add(ALeafUnit(unit));
                }
            });

            foreach (var report in reports)
            {
                using var scope = TheHarness.NewScope();
                var store = scope.ServiceProvider.GetRequiredService<IReportWriter>();
                var added = report.On(unit);
                store.Add(added);
                await store.Save();

                // A new row is given a token of its own, so a scenario's token is written afterwards.
                if (report.ConcurrencyToken is { } token)
                {
                    added.ConcurrencyToken = token;
                    await store.Save();
                }
            }

            return unit;
        }

        protected async Task GivenInesMayRead(UnitId unit)
        {
            var profile = ProfileOf(Ines);
            var given = await Access(port => unit.Level.IsUpper
                ? port.SetPortfolioMemberRoleAsync(profile, unit.Number, UserRole.Viewer)
                : port.SetTeamMemberRoleAsync(profile, unit.Number, UserRole.Viewer));
            Assert.That(given.Succeeded, Is.True, given.Message);
        }

        protected async Task GivenInesMayChange(UnitId unit)
        {
            var profile = ProfileOf(Ines);
            var given = await Access(port => unit.Level.IsUpper
                ? port.SetPortfolioMemberRoleAsync(profile, unit.Number, UserRole.PortfolioAdmin)
                : port.SetTeamMemberRoleAsync(profile, unit.Number, UserRole.TeamAdmin));
            Assert.That(given.Succeeded, Is.True, given.Message);
        }

        /// <summary>A report made the way a user makes one, so Then holds every metric this version captures.</summary>
        protected async Task<int> GivenAReportMadeFor(UnitId unit, string name, params string[] shownMetricKeys)
        {
            using var scope = TheHarness.NewScope();
            var made = await scope.ServiceProvider.GetRequiredService<IReportCommands>().Create(
                new ReportOwner(unit),
                new NewReport(ThenAndNowTemplate.TemplateKey, name, shownMetricKeys, new NewThenAndNow(new DateOnly(2026, 7, 31), 30, null)));
            Assert.That(made.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report was not made: {made.Code}");
            return made.Value!.Id;
        }

        // --- When ---

        /// <summary>The whole answer as text, written the way the address writes it. Each request gets a scope of its own.</summary>
        protected async Task<string> WhenAsked(ClaimsPrincipal who, string query, IReadOnlyDictionary<string, object?>? variables = null)
        {
            await using var scope = whereTheSchemaRuns!.CreateAsyncScope();
            var executor = await scope.ServiceProvider.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync();
            var request = OperationRequestBuilder.New().SetDocument(query).SetUser(who).SetServices(scope.ServiceProvider);
            if (variables is not null)
            {
                request.SetVariableValues(variables);
            }

            await using var result = await executor.ExecuteAsync(request.Build());
            using var text = new MemoryStream();
            var writer = PipeWriter.Create(text, new StreamPipeWriterOptions(leaveOpen: true));
            await new JsonResultFormatter().FormatAsync(result, writer, ExecutionResultFormatFlags.None, CancellationToken.None);
            await writer.CompleteAsync();
            return Encoding.UTF8.GetString(text.ToArray());
        }

        protected Task<string> WhenTheReportsAreAsked(ClaimsPrincipal who, int level, int number)
            => WhenAsked(who, ReportsListedOfOneUnit, new Dictionary<string, object?> { ["level"] = level, ["number"] = number });

        protected Task<string> WhenTheReportIsAsked(ClaimsPrincipal who, int level, int number, int id)
            => WhenAsked(who, OneReportOfOneUnit, new Dictionary<string, object?> { ["level"] = level, ["number"] = number, ["id"] = id });

        /// <summary>What the report queries of the application answer for the same question, with no schema between.</summary>
        protected ReportOutcome<ReportRead> WhatTheServicePortAnswers(UnitId unit, int id)
        {
            using var scope = TheHarness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportQueries>().Get(new ReportOwner(unit), id);
        }

        // --- Reading the answer ---

        /// <summary>One line that says what a client learns: the reports it was given, or the codes it was refused with.</summary>
        protected static string WhatItSays(string answer)
        {
            var root = JsonElement.Parse(answer);
            var unit = root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object && data.TryGetProperty("unit", out var asked) ? asked : default;
            if (root.TryGetProperty("errors", out var errors))
            {
                var held = unit.ValueKind switch
                {
                    JsonValueKind.Null => "null",
                    JsonValueKind.Undefined => "missing",
                    _ => "filled",
                };
                return $"unit {held}, refused with {string.Join(", ", errors.EnumerateArray().Select(CodeOf))}";
            }

            var names = unit.GetProperty("reports").GetProperty("reports").EnumerateArray().Select(report => report.GetProperty("name").GetString());
            return $"level {unit.GetProperty("level")} number {unit.GetProperty("number")}: [{string.Join(", ", names)}]";
        }

        /// <summary>A sample answer both sides are tested with: this side compares with it, the frontend's tests read it.</summary>
        protected static string TheSample(string file)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(System.IO.Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return File.ReadAllText(System.IO.Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "reports", "samples", file));
        }

        private static string? CodeOf(JsonElement error)
            => error.TryGetProperty("extensions", out var more) && more.TryGetProperty("code", out var code) ? code.GetString() : "no code";

        // --- Behind the steps ---

        protected ServicePortHarness TheHarness => harness ?? throw new InvalidOperationException("The scenario says first whether access rules are on.");

        private void Compose(bool rulesOn, bool premium, Action<IServiceCollection>? standIns, Action<IRequestExecutorBuilder>? moreSchema)
            => harness = new ServicePortHarness(services =>
            {
                foreach (var registration in ReportsAtThePortTest.WhatItRegisters)
                {
                    services.Add(registration);
                }

                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = rulesOn, GroupClaimName = "groups" }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures() == premium));
                services.AddSingleton<ILoggerProvider>(log);
                standIns?.Invoke(services);

                var schema = Program.AddGraphQlSchema(services);
                moreSchema?.Invoke(schema);
                whereTheSchemaRuns = services.BuildServiceProvider();
            });

        protected async Task Seed(Action<LighthouseAppContext> add)
        {
            using var scope = TheHarness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            add(context);
            await context.SaveChangesAsync();
        }

        private async Task<T> Access<T>(Func<IRbacAdministrationService, Task<T>> step)
        {
            using var scope = TheHarness.NewScope();
            return await step(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>());
        }

        private int ProfileOf(ClaimsPrincipal who)
        {
            var subject = who.FindFirst("sub")!.Value;
            using var scope = TheHarness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().UserProfiles.Single(profile => profile.Subject == subject).Id;
        }

        private static ClaimsPrincipal SignedIn(string subject) => new(new ClaimsIdentity([new Claim("sub", subject)], "oidc"));

        private static UserProfile AProfileOf(ClaimsPrincipal who, string name)
            => new() { Subject = who.FindFirst("sub")!.Value, SubjectClaimType = "sub", DisplayName = name };

        private static Team ALeafUnit(UnitId unit) => new()
        {
            Id = unit.Number,
            Name = NameOf(unit),
            StoredOn = AConnectionOf(unit),
            DataRetrievalValue = "project = PAY",
            WorkItemTypes = ["User Story"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            DoneItemsCutoffDays = 365,
        };

        private static Portfolio AnUpperUnit(UnitId unit)
        {
            var stored = new Portfolio
            {
                Id = unit.Number,
                Name = NameOf(unit),
                StoredOn = AConnectionOf(unit),
                DataRetrievalValue = "project = PAY",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                DoneItemsCutoffDays = 365,
            };
            if (unit.Level != LevelId.Portfolio)
            {
                stored.PlaceOnUpperLevel(unit.Level);
            }

            return stored;
        }

        private static string NameOf(UnitId unit) => $"Checkout {unit.Level.ToNumber()}-{unit.Number}";

        private static WorkTrackingSystemConnection AConnectionOf(UnitId unit)
            => new() { Name = $"Connection of {NameOf(unit)}", WorkTrackingSystem = WorkTrackingSystems.Jira };

        /// <summary>A report as a scenario names it: a Then and Now report whose Then can still be rebuilt, unless it says otherwise.</summary>
        protected sealed record ReportToStore(int Id, string Name)
        {
            public string Template { get; init; } = ThenAndNowTemplate.TemplateKey;

            public DateOnly CreatedOn { get; init; } = new(2026, 9, 1);

            public DateOnly ThenStartsOn { get; init; } = new(2026, 6, 1);

            public Guid? ConcurrencyToken { get; init; }

            public string[] ShownMetricKeys { get; init; } = [];

            /// <summary>What Then froze, per metric, as the report keeps it; none unless a scenario names some.</summary>
            public Dictionary<string, JsonObject>? Captures { get; init; }

            public Report On(UnitId unit)
            {
                var report = Report.For(new ReportOwner(unit), Template, Name, CreatedOn.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc));
                report.Id = Id;
                report.TemplatePayloadJson = new ThenAndNowPayload { ThenWindow = new ReportWindow(ThenStartsOn, ThenStartsOn.AddDays(29), 30), Captures = Captures }.ToJson();
                report.ShownMetricKeysJson = JsonSerializer.Serialize(ShownMetricKeys);
                return report;
            }
        }

        /// <summary>Keeps what is logged as an error, with its exception, so a scenario can see that the cause is not lost.</summary>
        private sealed class ErrorsKept : ILoggerProvider, ILogger
        {
            public List<string> Entries { get; } = [];

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    Entries.Add(string.Create(CultureInfo.InvariantCulture, $"{formatter(state, exception)} {exception}"));
                }
            }

            public void Dispose()
            {
                // Nothing is held: the entries end with the scenario.
            }
        }
    }

    /// <summary>A field a later change could add: it hands out a unit and leaves the checking to what is read from it.</summary>
    [ExtendObjectType("Query")]
    internal sealed class AnotherWayToAUnit
    {
        [ChecksAccessItself("Hands out only the key of a unit; what is read from it is checked there.")]
        public UnitId GetUnitByAnotherWay() => UnitId.ForPortfolio(7);
    }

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
