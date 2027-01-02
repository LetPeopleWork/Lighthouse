using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.API.Integration.ConfigureOncePerConnection
{
    /// <summary>
    /// A real host over a fresh database, signed in as a System Admin, holding the Payments department's connection
    /// "Jira DC – Payments". Fraud Signals and Ops Tooling name no Parent Override Field; Ledger names "Caused by" as its
    /// own. A second connection, "Jira DC – Treasury", has a field of its own, so a value from the wrong connection can be
    /// told apart.
    ///
    /// The connection is saved through the route the connection page uses, with the body the page sends: the connection as
    /// the list read returned it, with the admin's edit applied. A unit's settings are read and saved through their own
    /// route, the way the settings page does. No save here starts an update, so the tracker is a stand-in that is never
    /// asked for an item.
    /// </summary>
    public abstract class ConnectionDefaultsAcceptanceTest : IntegrationFixture
    {
        protected const string JiraDcPayments = "Jira DC – Payments";
        protected const string JiraDcTreasury = "Jira DC – Treasury";

        protected const string FraudSignals = "Fraud Signals";
        protected const string OpsTooling = "Ops Tooling";
        protected const string Ledger = "Ledger";

        protected const string CausedBy = "Caused by";
        protected const string ParentLink = "Parent Link";
        protected const string StoryPoints = "Story Points";
        protected const string Points = "Points";
        protected const string TreasuryCausedBy = "Treasury Caused by";

        private const string ConnectionsRoute = "/api/latest/worktrackingsystemconnections";
        private const string JsonMediaType = "application/json";
        private const string AdditionalFieldDefinitions = "additionalFieldDefinitions";
        private const string DisplayName = "displayName";
        private const string DefaultsMember = "defaults";

        private static readonly TimeSpan LongEnoughForAnyUpdateToFinish = TimeSpan.FromSeconds(30);

        private static readonly (string DisplayName, string Reference)[] ThePaymentsFields =
        [
            (CausedBy, "customfield_10500"),
            (ParentLink, "customfield_10014"),
            (StoryPoints, "customfield_10016"),
        ];

        private readonly Dictionary<string, int> connectionIds = [];
        private readonly Dictionary<string, int> teamIds = [];

        private TestWebApplicationFactory<Program> rootFactory = null!;
        private readonly Mock<ILicenseService> licence = new();

        protected WebApplicationFactory<Program> Factory { get; private set; } = null!;

        protected HttpClient Client { get; private set; } = null!;

        protected HttpStatusCode SaveAnswer { get; private set; }

        protected string SaveAnswerBody { get; private set; } = string.Empty;

        /// <summary>A default the connection holds for every leaf unit that follows it.</summary>
        public enum ConnectionDefault
        {
            TeamsParentOverrideField,
            TeamsEstimation,
        }

        /// <summary>A setting a unit either follows from its connection or holds as its own.</summary>
        public enum OwnerSetting
        {
            ParentOverrideField,
            Estimation,
        }

        // Starting a host costs more than most scenarios take, so a fixture starts one and every scenario gets
        // its own database, clock, licence answer and connection inside it instead.
        [OneTimeSetUp]
        public void StartTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeSetUp);

            var licenceService = licence.Object;
            var tracker = new Mock<IWorkTrackingConnector>();
            tracker.Setup(connector => connector.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            var connectorFactory = new Mock<IWorkTrackingConnectorFactory>();
            connectorFactory
                .Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()))
                .Returns(tracker.Object);

            rootFactory = new TestWebApplicationFactory<Program>();
            Factory = TestWebApplicationFactory<Program>.WithTestAuthentication(rootFactory).WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ILicenseService>();
                    services.AddScoped(_ => licenceService);

                    services.RemoveAll<IWorkTrackingConnectorFactory>();
                    services.AddScoped(_ => connectorFactory.Object);
                });
            });

            Factory.StartServer();
        }

        [SetUp]
        public async Task StartLighthouseForThePaymentsDepartment()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            connectionIds.Clear();
            teamIds.Clear();
            SaveAnswer = default;
            SaveAnswerBody = string.Empty;

            licence.Reset();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            rootFactory.Clock.Reset();
            rootFactory.UseFreshDatabase();
            Factory.ForgetTheCachedMetrics();

            Client = Factory.CreateClient();
            Client.AsSystemAdmin();

            using var scope = Factory.Services.CreateScope();

            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            await SeedThePaymentsDepartment();
        }

        [TearDown]
        public async Task StopLighthouse()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            try
            {
                await TheQueueGoesIdle();
            }
            finally
            {
                using (var scope = Factory.Services.CreateScope())
                {
                    await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.EnsureDeletedAsync();
                }

                Client?.Dispose();
                Client = null!;
            }
        }

        [OneTimeTearDown]
        public void StopTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeTearDown);

            Factory?.Dispose();
            rootFactory?.Dispose();
        }

        // --- Given ---

        protected async Task GivenTheDefaultIs(ConnectionDefault theDefault, string fieldName)
        {
            await SaveTheConnection(read => DefaultsOf(read)[TheMember(theDefault)] = TheFieldIdIn(read, fieldName));
            ThenTheSaveIsAccepted();
        }

        protected async Task GivenTheTeamsEstimationDefaultIs(string fieldName, string unit)
        {
            await SaveTheConnection(read => DefaultsOf(read)[TheMember(ConnectionDefault.TeamsEstimation)] = AnEstimationBundle(TheFieldIdIn(read, fieldName), unit));
            ThenTheSaveIsAccepted();
        }

        /// <summary>The connection as an admin's page read it, kept to be saved later by that admin.</summary>
        protected Task<JsonObject> GivenAnAdminOpenedTheConnection() => TheConnectionAsThePageReadsIt(JiraDcPayments);

        // --- When: the System Admin saves the connection ---

        protected Task WhenTheAdminRemovesTheField(string fieldName)
            => SaveTheConnection(read => FieldsOf(read).Remove(TheField(FieldsOf(read), fieldName)));

        /// <summary>The admin saves the copy of the connection they opened earlier, with this field removed.</summary>
        protected async Task WhenThatAdminRemovesTheField(JsonObject openedEarlier, string fieldName)
        {
            FieldsOf(openedEarlier).Remove(TheField(FieldsOf(openedEarlier), fieldName));
            await Put(JiraDcPayments, openedEarlier);
        }

        // --- When: an owner's admin saves a unit's settings ---

        /// <summary>An owner saved with a field of another connection as its own value.</summary>
        protected async Task WhenTheOwnersAdminSavesAFieldOf(string owner, string connection, string fieldName)
        {
            var settings = await TheSettingsOf(owner);
            settings["parentOverrideAdditionalFieldDefinitionId"] = TheFieldIdIn(await TheConnectionAsThePageReadsIt(connection), fieldName);
            settings["parentOverrideSource"] = "Own";
            await PutTheOwner(owner, settings);
        }

        /// <summary>An owner saved with one setting's source sent as a number no version of Lighthouse defines.</summary>
        protected async Task WhenTheOwnersAdminSendsTheSourceAsTheNumber(string owner, int source, OwnerSetting setting)
        {
            var settings = await TheSettingsOf(owner);
            settings[$"{TheOwnerMember(setting)}Source"] = source;
            await PutTheOwner(owner, settings);
        }

        // --- Then ---

        protected void ThenTheSaveIsAccepted()
            => Assert.That(SaveAnswer, Is.EqualTo(HttpStatusCode.OK), $"The save was refused: {SaveAnswerBody}");

        protected void ThenTheSaveIsRefusedWith(HttpStatusCode refusal)
            => Assert.That(SaveAnswer, Is.EqualTo(refusal), $"The save answered {(int)SaveAnswer}: {SaveAnswerBody}");

        /// <summary>The refusal the page shows, read from the answer's code and message.</summary>
        protected (string? Code, string? Message) TheRefusal()
        {
            var answer = JsonNode.Parse(string.IsNullOrWhiteSpace(SaveAnswerBody) ? "{}" : SaveAnswerBody) as JsonObject;
            return (answer?["code"]?.ToString(), answer?["message"]?.ToString() ?? answer?["detail"]?.ToString());
        }

        /// <summary>What the owner's settings page shows for the setting: where it comes from, and what it reads.</summary>
        protected async Task<(string? Source, string? DefaultName, string? Reads)> WhatTheSettingsPageShows(string owner, OwnerSetting setting)
        {
            var settings = await TheSettingsOf(owner);
            var member = TheOwnerMember(setting);
            var effective = settings[$"{member}AdditionalFieldDefinitionId"]?.GetValue<int?>();

            return (settings[$"{member}Source"]?.ToString(), settings[$"{member}DefaultName"]?.ToString(), await TheFieldNamed(JiraDcPayments, effective));
        }

        /// <summary>The same page, as a Team admin without connection rights reads it.</summary>
        protected async Task<(string? Source, string? DefaultName, string? Tracker)> WhatTheTeamAdminSees(string team, OwnerSetting setting)
        {
            var member = TheOwnerMember(setting);
            using var teamAdmin = Factory.CreateClient().AsTeamAdmin(teamIds[team]);
            using var response = await teamAdmin.GetAsync(new Uri($"{TheOwnersRoute(team)}/settings", UriKind.Relative));
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);
            var settings = JsonNode.Parse(body)!.AsObject();

            return (settings[$"{member}Source"]?.ToString(), settings[$"{member}DefaultName"]?.ToString(), settings["workTrackingSystem"]?.ToString());
        }

        protected async Task<(string? FieldName, string? Unit, string? Source, string? DefaultName)> WhatTheEstimationReadsFor(string owner)
        {
            var settings = await TheSettingsOf(owner);

            return (
                await TheFieldNamed(JiraDcPayments, settings["estimationAdditionalFieldDefinitionId"]?.GetValue<int?>()),
                settings["estimationUnit"]?.ToString(),
                settings["estimationSource"]?.ToString(),
                settings["estimationDefaultName"]?.ToString());
        }

        protected async Task<string?> TheDefaultNamedOnTheConnection(ConnectionDefault theDefault)
        {
            var read = await TheConnectionAsThePageReadsIt(JiraDcPayments);
            Assert.That(read[DefaultsMember], Is.InstanceOf<JsonObject>(), "The connection page reads the connection's defaults.");
            var named = read[DefaultsMember]?[TheMember(theDefault)];
            return named is null ? null : TheFieldNamedIn(read, JiraDcPayments, named.GetValue<int?>());
        }

        protected async Task<IReadOnlyList<string>> TheFieldsOfTheConnection(string connection)
        {
            var read = await TheConnectionAsThePageReadsIt(connection);
            return [.. FieldsOf(read).Select(field => field?[DisplayName]?.ToString() ?? string.Empty)];
        }

        // --- Seeding (preconditions only, never the expected outcome) ---

        private async Task SeedThePaymentsDepartment()
        {
            await SeedConnection(JiraDcPayments, ThePaymentsFields);
            await SeedConnection(JiraDcTreasury, (TreasuryCausedBy, "customfield_10500"));

            await SeedTeam(FraudSignals, ownParentOverride: null);
            await SeedTeam(OpsTooling, ownParentOverride: null);
            await SeedTeam(Ledger, ownParentOverride: CausedBy);
        }

        private async Task SeedConnection(string name, params (string DisplayName, string Reference)[] fields)
        {
            using var scope = Factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>();

            var connection = new WorkTrackingSystemConnection
            {
                Name = name,
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraDataCenter,
            };

            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.Url, Value = "https://jira.payments.example", IsSecret = false });
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.Username, Value = "priya@payments.example", IsSecret = false });
            connection.AdditionalFieldDefinitions.AddRange(fields.Select(field => new AdditionalFieldDefinition { DisplayName = field.DisplayName, Reference = field.Reference }));

            repository.Add(connection);
            await repository.Save();
            connectionIds[name] = connection.Id;
            ConnectionLevelTypes.Map(Factory.Services, connection.Id, LevelId.Team, "Story");
        }

        private async Task SeedTeam(string name, string? ownParentOverride)
        {
            using var scope = Factory.Services.CreateScope();
            var services = scope.ServiceProvider;
            var connection = services.GetRequiredService<IRepository<WorkTrackingSystemConnection>>().GetById(connectionIds[JiraDcPayments])!;

            var team = new Team
            {
                Name = name,
                StoredOn = connection,
                DoneItemsCutoffDays = 365,
                DataRetrievalValue = $"project = {name.Replace(' ', '_')}",
                WorkItemTypes = ["Story"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };

            // A Team that names nothing follows the connection's default, which is where a new Team starts.
            if (ownParentOverride is not null)
            {
                team.OwnParentOverride(TheFieldOn(connection, ownParentOverride));
            }

            var repository = services.GetRequiredService<IRepository<Team>>();
            repository.Add(team);
            await repository.Save();
            teamIds[name] = team.Id;
        }

        private static int TheFieldOn(WorkTrackingSystemConnection connection, string displayName)
            => connection.AdditionalFieldDefinitions.First(field => field.DisplayName == displayName).Id;

        // --- The saves, as the pages send them ---

        private async Task SaveTheConnection(Action<JsonObject> edit)
        {
            var read = await TheConnectionAsThePageReadsIt(JiraDcPayments);
            edit(read);
            await Put(JiraDcPayments, read);
        }

        private async Task Put(string connection, JsonObject body)
        {
            var route = $"{ConnectionsRoute}/{connectionIds[connection]}?startUpdates=false";

            using var content = AsJson(body);
            using var response = await Client.PutAsync(new Uri(route, UriKind.Relative), content);

            SaveAnswer = response.StatusCode;
            SaveAnswerBody = await response.Content.ReadAsStringAsync();
        }

        private async Task PutTheOwner(string owner, JsonObject settings)
        {
            using var content = AsJson(settings);
            using var response = await Client.PutAsync(new Uri(TheOwnersRoute(owner), UriKind.Relative), content);

            SaveAnswer = response.StatusCode;
            SaveAnswerBody = await response.Content.ReadAsStringAsync();
        }

        private async Task<JsonObject> TheConnectionAsThePageReadsIt(string connection)
        {
            using var response = await Client.GetAsync(new Uri(ConnectionsRoute, UriKind.Relative));
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);

            var read = JsonNode.Parse(body)!.AsArray()
                .OfType<JsonObject>()
                .FirstOrDefault(candidate => candidate["id"]?.GetValue<int>() == connectionIds[connection]);

            Assert.That(read, Is.Not.Null, $"{connection} is not among the connections: {body}");
            return read!;
        }

        private async Task<JsonObject> TheSettingsOf(string owner)
        {
            using var response = await Client.GetAsync(new Uri($"{TheOwnersRoute(owner)}/settings", UriKind.Relative));
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);
            return JsonNode.Parse(body)!.AsObject();
        }

        private string TheOwnersRoute(string owner) => $"/api/latest/teams/{teamIds[owner]}";

        private static int TheFieldIdIn(JsonObject connectionRead, string fieldName)
            => TheField(FieldsOf(connectionRead), fieldName)["id"]!.GetValue<int>();

        /// <summary>The name the connection page shows for one of the connection's Additional Fields.</summary>
        private async Task<string?> TheFieldNamed(string connection, int? fieldId)
            => fieldId is null ? null : TheFieldNamedIn(await TheConnectionAsThePageReadsIt(connection), connection, fieldId);

        private static string? TheFieldNamedIn(JsonObject connectionRead, string connection, int? fieldId)
            => fieldId is null
                ? null
                : FieldsOf(connectionRead).OfType<JsonObject>().FirstOrDefault(field => field["id"]?.GetValue<int>() == fieldId)?[DisplayName]?.GetValue<string>()
                    ?? $"<field {fieldId} is not on {connection}>";

        private static JsonObject AnEstimationBundle(int fieldId, string unit) => new()
        {
            ["additionalFieldDefinitionId"] = fieldId,
            ["unit"] = unit,
            ["useNonNumericEstimation"] = false,
            ["estimationCategoryValues"] = new JsonArray(),
        };

        private static JsonObject DefaultsOf(JsonObject read)
        {
            if (read[DefaultsMember] is not JsonObject defaults)
            {
                defaults = [];
                read[DefaultsMember] = defaults;
            }

            return defaults;
        }

        private static string TheMember(ConnectionDefault theDefault) => theDefault switch
        {
            ConnectionDefault.TeamsParentOverrideField => "parentOverrideForTeams",
            ConnectionDefault.TeamsEstimation => "estimationForTeams",
            _ => throw new ArgumentOutOfRangeException(nameof(theDefault), theDefault, null),
        };

        private static string TheOwnerMember(OwnerSetting setting) => setting switch
        {
            OwnerSetting.ParentOverrideField => "parentOverride",
            OwnerSetting.Estimation => "estimation",
            _ => throw new ArgumentOutOfRangeException(nameof(setting), setting, null),
        };

        private static JsonArray FieldsOf(JsonObject read) => read[AdditionalFieldDefinitions]!.AsArray();

        private static JsonObject TheField(JsonArray fields, string displayName)
            => fields.OfType<JsonObject>().First(field => field[DisplayName]?.GetValue<string>() == displayName);

        private static StringContent AsJson(JsonObject body) => new(body.ToJsonString(), Encoding.UTF8, JsonMediaType);

        private async Task TheQueueGoesIdle()
            => await SharedHostCleanup.WaitUntilTheQueueIsIdleOrFail(Factory.Services, LongEnoughForAnyUpdateToFinish);
    }
}
