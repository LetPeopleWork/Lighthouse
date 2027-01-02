using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>
    /// The item types a connection lists per level and the defaults of each level, asked and changed over GraphQL with no
    /// web host. The organisation has three levels: Teams, Portfolios and Programs. Alex is System Admin; Ines is signed
    /// in and holds no role.
    /// </summary>
    [TestFixture]
    public class ItemTypesAndLevelDefaultsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const int NoSuchConnection = 9999;

        private const string ChangedMeanwhile = "CHANGED_MEANWHILE: The mapping or the units reading it changed since you looked. Load the mapping again and confirm.";

        private const string Refusal = "{ refusal { reason message } }";

        private const string MappingAsked =
            "connectionId usesItemTypes version levels { level unitCount writesBack types { name onBothLevels } defaultsVersion offeredDefaults "
            + "defaults { parentSources { kind additionalFieldId } estimation { additionalFieldId unit useNonNumericEstimation estimationCategoryValues } "
            + "dependencyField sizeEstimateField featureOwnerField } }";

        private static readonly string[] EveryChange = ["setStartingTypes", "addItemType", "removeItemType", "saveLevelDefaults"];

        private static readonly string[] OnlyTheBug = ["Bug"];

        private static readonly string[] OnlyTheStory = ["Story"];

        private static readonly JsonSerializerOptions AsTheApiReads = new(JsonSerializerDefaults.Web);

        private readonly List<ConnectionFetchShapeChanged> updatesAskedFor = [];

        // --- Reading ---

        [Test]
        public async Task A_signed_in_reader_is_told_the_same_mapping_and_defaults_as_over_REST()
        {
            await GivenThreeLevels();
            var filled = await GivenAConnectionWithEveryDefault();
            var (withAUnit, _) = await GivenAUnitThatReads("User Story");
            var untouched = new List<int>();
            foreach (var tracker in Enum.GetValues<WorkTrackingSystems>())
            {
                untouched.Add(await GivenAConnection(tracker));
            }

            Assert.That((await LevelOf(withAUnit, 1)).UnitCount, Is.GreaterThan(0), "Setting up the scenario: one of the compared connections has a unit.");

            var answers = new Dictionary<int, JsonNode>();
            foreach (var connection in untouched.Prepend(withAUnit).Prepend(filled))
            {
                answers[connection] = Data(await WhenAsked(Ines, MappingOf(connection)), "connectionMapping");
            }

            using (Assert.EnterMultipleScope())
            {
                foreach (var (connection, answer) in answers)
                {
                    Assert.That(Comparable(answer), Is.EqualTo(await MappingOverRest(connection)), "WHAT: the mapping differs from the one REST answers. WHY: both say what is stored, for everybody signed in. HOW: answer the types, the offered settings and every default of each level from the same reads.");
                }

                Assert.That(answers[filled].ToJsonString(), Does.Contain("\"points\"").And.Contain("\"weeks\"").And.Contain("Initiative"), "Setting up the scenario: the filled connection shows its types and the defaults of two levels.");
            }
        }

        [Test]
        public async Task A_connection_or_a_level_there_is_not_is_an_error_that_says_so()
        {
            await GivenThreeLevels();
            var connection = await GivenAConnection(WorkTrackingSystems.Jira);

            var mapping = await WhenAsked(Ines, MappingOf(NoSuchConnection));
            var readers = await WhenAsked(Alex, ReadersOf(NoSuchConnection, 1, "Bug"));
            var ofNoLevel = await WhenAsked(Alex, ReadersOf(connection, 9, "Bug"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { CodeIn(mapping), CodeIn(readers), CodeIn(ofNoLevel) }, Is.All.EqualTo("not-found"), $"WHAT: something missing is not said to be missing. WHY: the page must not show an empty mapping, or that nobody reads the type. HOW: fail the read with this code. {mapping} {readers} {ofNoLevel}");
                Assert.That(MessageIn(ofNoLevel), Does.StartWith("There is no level 9, so nothing on it was read or changed.").And.Not.Contain("api/latest"), "WHAT: the missing level is not named in today's words, without the REST address. WHY: that address is going. HOW: say to read the levels, not where.");
            }
        }

        [Test]
        public async Task A_signed_in_reader_is_proposed_the_same_types_for_each_tracker_as_over_REST()
        {
            await GivenThreeLevels();
            var trackers = Enum.GetValues<WorkTrackingSystems>();

            var answers = new List<string>();
            foreach (var tracker in trackers)
            {
                var proposed = Data(await WhenAsked(Ines, $"query Q {{ itemTypeProposals(tracker: {InTheSchema(tracker.ToString())}) {{ level types }} }}"), "itemTypeProposals");
                answers.Add(proposed.ToJsonString());
            }

            var overRest = new List<string>();
            foreach (var tracker in trackers)
            {
                overRest.Add(await OverRest(async rest => JsonSerializer.Serialize(ValueOf(await rest.GetProposals(tracker)), AsTheApiReads)));
            }

            Assert.That(answers, Is.EqualTo(overRest), "WHAT: other types are proposed than over REST. WHY: a new connection starts with them. HOW: ask the mapping service for the tracker that was named.");
        }

        // --- The right ---

        [Test]
        public async Task Only_a_System_Admin_learns_who_reads_a_type_or_changes_anything_whether_or_not_the_connection_exists()
        {
            await GivenThreeLevels();
            var (connection, _) = await GivenAUnitThatReads("User Story");
            var before = await MappingOverRest(connection);

            var codes = new List<string>();
            foreach (var target in new[] { connection, NoSuchConnection })
            {
                codes.Add(CodeIn(await WhenAsked(Ines, ReadersOf(target, 1, "User Story"))));
                foreach (var change in EveryChange)
                {
                    codes.Add(CodeIn(await WhenAsked(Ines, await ChangeOf(change, target))));
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(codes, Is.All.EqualTo("not-allowed"), "WHAT: someone without the right was not stopped first. WHY: only a System Admin may ask or change this, and the answer must not tell which connections exist. HOW: ask for the right before anything is looked up.");
                Assert.That(await MappingOverRest(connection), Is.EqualTo(before), "WHAT: something was stored for someone without the right. WHY: only a System Admin changes a mapping. HOW: stop before the service.");
            }
        }

        // --- Changing the item types ---

        [Test]
        public async Task A_type_is_added_and_one_is_removed_for_exactly_the_units_the_admin_was_shown()
        {
            await GivenThreeLevels();
            var (connection, unit) = await GivenAUnitThatReads("User Story");

            var added = await WhenAsked(Alex, Add(connection, 1, "  Bug ", await VersionOf(connection)));
            var readers = Data(await WhenAsked(Alex, ReadersOf(connection, 1, "User Story")), "mappingReaders");
            var removed = await WhenAsked(Alex, Remove(connection, 1, "User Story", await VersionOf(connection), unit));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(added, "addItemType"), Is.EqualTo("none"));
                Assert.That(readers.ToJsonString(), Is.EqualTo("""[{"level":1,"number":1,"name":"Checkout 1-1"}]"""), "WHAT: the units that stop reading are not named. WHY: the admin confirms exactly these. HOW: answer the level, the number and the name of each.");
                Assert.That(RefusalIn(removed, "removeItemType"), Is.EqualTo("none"));
                Assert.That(await TypesOn(connection, 1), Is.EqualTo(OnlyTheBug), "WHAT: the level lists other types than the added one. WHY: one was added and the other removed. HOW: pass the level and the type to the service.");
                Assert.That(Read(context => context.Teams.Single().WorkItemTypes), Is.Empty, "WHAT: the unit still reads the removed type. WHY: the admin was told that it stops. HOW: hand the confirmed units to the service.");
            }
        }

        [Test]
        public async Task The_types_chosen_for_a_new_connection_are_stored_once()
        {
            await GivenThreeLevels();
            var connection = await GivenAConnection(WorkTrackingSystems.Jira);

            var first = await WhenAsked(Alex, StartWith(connection, "Story", "Epic"));
            var second = await WhenAsked(Alex, StartWith(connection, "Task", "Theme"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(first, "setStartingTypes"), Is.EqualTo("none"));
                Assert.That(RefusalIn(second, "setStartingTypes"), Is.EqualTo(ChangedMeanwhile), "WHAT: a second choice was not refused. WHY: types an admin stored are never replaced this way. HOW: answer the refusal of the service.");
                Assert.That(await TypesOn(connection, 1), Is.EqualTo(OnlyTheStory), "WHAT: other types are stored than the ones chosen first. WHY: they are stored once. HOW: pass the chosen list of each level.");
            }
        }

        [Test]
        public async Task A_change_of_types_that_cannot_be_made_is_refused_with_its_reason_in_todays_words()
        {
            await GivenThreeLevels();
            var jira = await GivenAConnection(WorkTrackingSystems.Jira);
            var serviceNow = await GivenAConnection(WorkTrackingSystems.ServiceNow);
            var cards = await GivenAConnection(WorkTrackingSystems.KanbanAsCode);
            await GivenTypes(jira, ["Story"], ["Epic"]);
            var version = await VersionOf(jira);
            var before = await EverythingStoredFor(jira, serviceNow, cards);

            (string Change, string Question, string Expected)[] refused =
            [
                ("addItemType", Add(NoSuchConnection, 1, "Bug", version), $"NOT_FOUND: There is no connection {NoSuchConnection}, so it has no mapping. It may have been deleted meanwhile; load the connections again and pick one of them."),
                ("addItemType", Add(jira, 1, "   ", version), "NOT_ACCEPTED: The item type has no name, so nothing was changed. Give the type a name that is not blank and send it again."),
                ("addItemType", Add(jira, 1, "STORY", version), "NOT_ACCEPTED: Story is already on this level, so nothing was added. A level lists each type once."),
                ("removeItemType", Remove(jira, 1, "Bug", version), "NOT_ACCEPTED: Bug is not on this level, so nothing was removed. Load the mapping again and remove a type the level lists."),
                ("addItemType", Add(cards, 1, "Card", await VersionOf(cards)), "NOT_ACCEPTED: Linear does not use types; nothing to map."),
                ("addItemType", Add(serviceNow, 2, "Epic", await VersionOf(serviceNow)), "NOT_ACCEPTED: ServiceNow fills the levels up to the Team level only, so this level takes no item types from this connection and nothing was changed. Map types on the Team level or a level below it, and read this level through a connection to a tracker that fills it."),
                ("addItemType", Add(jira, 1, "Bug", "an older version"), ChangedMeanwhile),
                ("removeItemType", Remove(jira, 1, "Story", version, new UnitId(LevelId.Team, 77)), ChangedMeanwhile),
                ("removeItemType", Remove(jira, 1, "Story", "an older version"), ChangedMeanwhile),
            ];
            var answered = new List<string>();
            foreach (var (change, question, _) in refused)
            {
                answered.Add(RefusalIn(await WhenAsked(Alex, question), change));
            }

            var noSuchLevel = RefusalIn(await WhenAsked(Alex, Add(jira, 9, "Bug", version)), "addItemType");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answered, Is.EqualTo(refused.Select(one => one.Expected)), "WHAT: a refusal has another reason or other words than today. WHY: the page tells a change by someone else from a wrong request, and scripts show the words. HOW: answer each outcome of the service with its reason and sentence.");
                Assert.That(noSuchLevel, Does.StartWith("NOT_FOUND: There is no level 9, so nothing on it was read or changed.").And.Not.Contain("api/latest"), "WHAT: a missing level is not refused with today's words, without the REST address. WHY: that address is going. HOW: say to read the levels, not where.");
                Assert.That(await EverythingStoredFor(jira, serviceNow, cards), Is.EqualTo(before), "WHAT: a refused change stored something. WHY: a refusal stores nothing. HOW: leave the decision to the service.");
            }
        }

        // --- Saving the defaults of a level ---

        [Test]
        public async Task A_save_of_defaults_keeps_what_it_leaves_out_and_clears_what_it_sends_empty()
        {
            await GivenThreeLevels();
            var connection = await GivenAConnectionWithEveryDefault();
            var (points, depends, size, owner) = (FieldNamed("Story Points"), FieldNamed("Depends On"), FieldNamed("Feature Size"), FieldNamed("Owning Unit"));

            var saved = await WhenAsked(Alex, SaveDefaults(connection, 2, await DefaultsVersionOf(connection, 2), $"dependencyField: null, estimation: null, parentSources: [{{ kind: ADDITIONAL_FIELD, additionalFieldId: {points} }}, {{ kind: TRACKER_PARENT }}]"));
            var afterSaved = await DefaultsOn(connection, 2);
            var moved = await WhenAsked(Alex, SaveDefaults(connection, 2, await DefaultsVersionOf(connection, 2), $"dependencyField: {size}, sizeEstimateField: {owner}, featureOwnerField: {depends}"));
            var afterMoved = await DefaultsOn(connection, 2);
            var cleared = await WhenAsked(Alex, SaveDefaults(connection, 2, await DefaultsVersionOf(connection, 2), "sizeEstimateField: null, featureOwnerField: null"));
            var afterCleared = await DefaultsOn(connection, 2);
            var untouched = await GivenAConnection(WorkTrackingSystems.Jira);
            var first = await WhenAsked(Alex, SaveDefaults(untouched, 1, null, $"estimation: {{ additionalFieldId: {await GivenAField(untouched)}, unit: \"days\", useNonNumericEstimation: true, estimationCategoryValues: [\"S\", \"M\"] }}"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { saved, moved, cleared }.Select(answer => RefusalIn(answer, "saveLevelDefaults")), Is.All.EqualTo("none"));
                Assert.That(afterSaved, Is.EqualTo($"parents [{points}, own]; estimation none; dependency none; size {size}; owner {owner}"), "WHAT: a setting that was left out changed, or one sent as null was kept. WHY: a page sends only the setting it edits. HOW: tell a missing setting from one sent as null.");
                Assert.That(afterMoved, Is.EqualTo($"parents [{points}, own]; estimation none; dependency {size}; size {owner}; owner {depends}"), "WHAT: a field was not stored for the setting it was sent for. WHY: each setting reads a field of its own. HOW: pass each of the three on to its own setting.");
                Assert.That(afterCleared, Is.EqualTo($"parents [{points}, own]; estimation none; dependency {size}; size none; owner none"), "WHAT: the size or the owner sent as null was kept, or the dependency left out was lost. WHY: null clears and leaving out keeps, for every setting. HOW: tell the two apart for each.");
                Assert.That(RefusalIn(first, "saveLevelDefaults"), Is.EqualTo("none"), "WHAT: the first save on a level was refused. WHY: nothing is stored there, so there is no version to name. HOW: take a missing version as nothing stored.");
                Assert.That(await DefaultsOn(untouched, 1), Does.Contain("days, categories S/M"), "WHAT: a part of the estimation was lost. WHY: its parts belong together. HOW: pass on all four.");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task The_units_that_follow_a_changed_default_are_updated_only_when_the_admin_asks_for_it(bool startUpdates)
        {
            await GivenThreeLevels();
            var (connection, _) = await GivenAUnitThatReads("User Story");
            var field = await GivenAField(connection);

            var saved = await WhenAsked(Alex, SaveDefaults(connection, 1, null, $"parentSources: [{{ kind: ADDITIONAL_FIELD, additionalFieldId: {field} }}]", startUpdates));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(saved, "saveLevelDefaults"), Is.EqualTo("none"));
                Assert.That(updatesAskedFor, Has.Count.EqualTo(startUpdates ? 1 : 0), "WHAT: the units were updated although the admin chose otherwise. WHY: the admin answers that question on every save. HOW: pass the answer to the service.");
            }
        }

        [Test]
        public async Task Defaults_that_cannot_be_kept_are_refused_with_every_reason_and_none_is_saved()
        {
            await GivenThreeLevels();
            var connection = await GivenAConnection(WorkTrackingSystems.Csv);
            var before = await MappingOverRest(connection);

            var refused = RefusalIn(
                await WhenAsked(Alex, SaveDefaults(connection, 1, null, "dependencyField: 5, estimation: { additionalFieldId: 4711, useNonNumericEstimation: false, estimationCategoryValues: [] }, parentSources: [{ kind: TRACKER_PARENT }]")),
                "saveLevelDefaults");
            var overRest = await RefusalOverRest(connection, 1, """{"dependencyField":5,"estimation":{"additionalFieldDefinitionId":4711},"parentSources":[{"kind":"TrackerParent"}]}""");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused, Is.EqualTo($"NOT_ACCEPTED: {overRest}"), "WHAT: the refusal differs from the one REST gives. WHY: the admin reads the same words. HOW: answer the sentences of all refusals of the service.");
                Assert.That(refused, Does.Contain("cannot hold the Teams level's Parent sources default").And.Contain("Estimation default names a field this connection does not have").And.Contain("The Teams level has no Dependency Field. Nothing was saved."), "WHAT: a reason is missing. WHY: the admin corrects all of them at once. HOW: name each one.");
                Assert.That(await MappingOverRest(connection), Is.EqualTo(before), "WHAT: a refused save stored something. WHY: the defaults are saved as a whole or not at all. HOW: leave the decision to the service.");
            }
        }

        [Test]
        public async Task Defaults_are_refused_when_somebody_changed_them_meanwhile_or_there_is_nothing_to_save_them_on()
        {
            await GivenThreeLevels();
            var connection = await GivenAConnectionWithEveryDefault();
            var before = await MappingOverRest(connection);
            var older = Guid.NewGuid().ToString();

            var stale = RefusalIn(await WhenAsked(Alex, SaveDefaults(connection, 2, older, "dependencyField: null")), "saveLevelDefaults");
            var unnamed = RefusalIn(await WhenAsked(Alex, SaveDefaults(connection, 2, null, "dependencyField: null")), "saveLevelDefaults");
            var noConnection = RefusalIn(await WhenAsked(Alex, SaveDefaults(NoSuchConnection, 2, older, "dependencyField: null")), "saveLevelDefaults");
            var noLevel = RefusalIn(await WhenAsked(Alex, SaveDefaults(connection, 9, older, "dependencyField: null")), "saveLevelDefaults");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { stale, unnamed }, Is.All.EqualTo(ChangedMeanwhile), "WHAT: a save over newer defaults was not refused as one. WHY: the page then says that someone changed this meanwhile. HOW: answer this reason for the outcome of the service.");
                Assert.That(noConnection, Does.StartWith($"NOT_FOUND: There is no connection {NoSuchConnection}"));
                Assert.That(noLevel, Does.StartWith("NOT_FOUND: There is no level 9").And.Not.Contain("api/latest"));
                Assert.That(await MappingOverRest(connection), Is.EqualTo(before), "WHAT: a refused save stored something. WHY: a refusal stores nothing. HOW: leave the decision to the service.");
            }
        }

        // --- The names of the schema ---

        [Test]
        public async Task The_defaults_of_a_connection_speak_of_leaf_and_non_leaf_units()
        {
            var schema = (await TheSchemaLighthouseBuilds.With()).ToString();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema, Does.Contain("parentSourcesForNonLeafUnits").And.Contain("PARENT_SOURCES_FOR_NON_LEAF_UNITS"), "WHAT: the settings above the leaf units have another name. WHY: every unit is a leaf unit or a non-leaf unit. HOW: rename the fields and the values together.");
                Assert.That(schema, Does.Not.Contain("ForUpperUnits").And.Not.Contain("FOR_UPPER_UNITS"), "WHAT: the old word is still in the schema. WHY: two words for one thing mislead. HOW: rename every field and value that carries it.");
            }
        }

        // --- The replaced REST addresses ---

        [TestCase("get", "/proposals")]
        [TestCase("get", "/{connectionId}")]
        [TestCase("put", "/{connectionId}/starting-types")]
        [TestCase("get", "/{connectionId}/levels/{level}/readers")]
        [TestCase("post", "/{connectionId}/levels/{level}/types")]
        [TestCase("post", "/{connectionId}/levels/{level}/removals")]
        [TestCase("put", "/{connectionId}/levels/{level}/defaults")]
        public void The_published_API_marks_a_replaced_address_deprecated(string method, string path)
        {
            var operation = PublishedApi()["paths"]?[$"/api/v1/connection-mappings{path}"]?[method];

            Assert.That(operation, Is.Not.Null, $"WHAT: {method} {path} is not published. WHY: the address must answer as before. HOW: keep it.");
            Assert.That(operation!["deprecated"]?.GetValue<bool>(), Is.True, $"WHAT: {method} {path} is not marked deprecated. WHY: script writers must learn it is going. HOW: mark the action and publish the document again.");
        }

        // --- Given ---

        private async Task GivenThreeLevels()
        {
            updatesAskedFor.Clear();
            await GivenAccessRulesAreOn(services =>
            {
                services.AddOrganisationSetup();
                services.AddOptionalFeatureAndTerminologySeeding();
                services.AddOrganisationStructure();
                services.AddWorkItems();
                services.AddSingleton<IDomainEventHandler<ConnectionFetchShapeChanged>>(new UpdatesKept(updatesAskedFor));
            });

            using var scope = TheHarness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Change", "Changes"));
            Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), "Setting up the scenario: the third level was not added.");
        }

        private async Task<int> GivenAConnection(WorkTrackingSystems tracker)
        {
            var connection = new WorkTrackingSystemConnection { Name = $"{tracker} prod", WorkTrackingSystem = tracker };
            await Seed(context => context.Add(connection));
            return connection.Id;
        }

        private async Task<int> GivenAField(int connection, string name = "Story Points")
        {
            var field = new AdditionalFieldDefinition { DisplayName = name, Reference = name };
            await Seed(context => context.WorkTrackingSystemConnections.Include(one => one.AdditionalFieldDefinitions).Single(one => one.Id == connection).AdditionalFieldDefinitions.Add(field));
            return field.Id;
        }

        private async Task GivenTypes(int connection, params string[][] perLevel)
        {
            using var scope = TheHarness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(connection, perLevel.Select((types, index) => (Level: LevelId.FromNumber(index + 1), types)).ToDictionary(one => one.Level, one => (IReadOnlyList<string>)one.types)),
                CancellationToken.None);
        }

        /// <summary>Each kind of default is set on the level right above the leaf, and the two that every level takes on the others.</summary>
        private async Task<int> GivenAConnectionWithEveryDefault()
        {
            var connection = await GivenAConnection(WorkTrackingSystems.Jira);
            var field = await GivenAField(connection);
            var (depends, size, owner) = (await GivenAField(connection, "Depends On"), await GivenAField(connection, "Feature Size"), await GivenAField(connection, "Owning Unit"));
            await GivenTypes(connection, ["Story", "Bug"], ["Epic", "Bug"], ["Initiative"]);
            var parents = ParentSources.Of([ParentSourceEntry.Field(field), ParentSourceEntry.TrackerParent]).List!;
            await Seed(context =>
            {
                var stored = context.WorkTrackingSystemConnections.Include(one => one.AdditionalFieldDefinitions).Single(one => one.Id == connection);
                stored.SetDefaultsOn(LevelId.Team, new Lighthouse.Backend.Models.LevelDefaults(parents, new EstimationBundle(field, "points", false, []), null, null, null));
                stored.SetDefaultsOn(LevelId.Portfolio, new Lighthouse.Backend.Models.LevelDefaults(null, new EstimationBundle(field, "size", true, ["S", "M", "L"]), depends, size, owner));
                stored.SetDefaultsOn(LevelId.FromNumber(3), new Lighthouse.Backend.Models.LevelDefaults(parents, new EstimationBundle(field, "weeks", false, []), null, null, null));
            });
            return connection;
        }

        /// <summary>A unit on the leaf level of a connection of its own, which lists the type there.</summary>
        private async Task<(int Connection, UnitId Unit)> GivenAUnitThatReads(string type)
        {
            var unit = await GivenAUnit(1, 1);
            var connection = Read(context => context.WorkTrackingSystemConnections.Single(one => one.Name == "Connection of Checkout 1-1").Id);
            await GivenTypes(connection, [type]);
            return (connection, unit);
        }

        // --- When ---

        private static string MappingOf(int connection) => $"query Q {{ connectionMapping(connectionId: {connection}) {{ {MappingAsked} }} }}";

        private static string ReadersOf(int connection, int level, string type) => $"query Q {{ mappingReaders(connectionId: {connection}, level: {level}, type: \"{type}\") {{ level number name }} }}";

        private static string StartWith(int connection, string onTheFirst, string onTheSecond)
            => $"mutation M {{ setStartingTypes(connectionId: {connection}, levels: [{{ level: 1, types: [\"{onTheFirst}\"] }}, {{ level: 2, types: [\"{onTheSecond}\"] }}]) {Refusal} }}";

        private static string Add(int connection, int level, string type, string version)
            => $"mutation M {{ addItemType(connectionId: {connection}, level: {level}, type: \"{type}\", version: \"{version}\") {Refusal} }}";

        private static string Remove(int connection, int level, string type, string version, params UnitId[] confirmed)
            => $"mutation M {{ removeItemType(connectionId: {connection}, level: {level}, type: \"{type}\", version: \"{version}\", confirmedUnits: [{string.Join(", ", confirmed.Select(unit => $"{{ level: {unit.Level.ToNumber()}, number: {unit.Number} }}"))}]) {Refusal} }}";

        private static string SaveDefaults(int connection, int level, string? version, string settings, bool startUpdates = false)
            => $"mutation M {{ saveLevelDefaults(connectionId: {connection}, level: {level}, edit: {{ {(version is null ? string.Empty : $"version: \"{version}\", ")}startUpdates: {(startUpdates ? "true" : "false")}, {settings} }}) {Refusal} }}";

        private async Task<string> ChangeOf(string change, int connection) => change switch
        {
            "setStartingTypes" => StartWith(connection, "Task", "Theme"),
            "addItemType" => Add(connection, 1, "Task", connection == NoSuchConnection ? "none" : await VersionOf(connection)),
            "removeItemType" => Remove(connection, 1, "User Story", connection == NoSuchConnection ? "none" : await VersionOf(connection), new UnitId(LevelId.Team, 1)),
            "saveLevelDefaults" => SaveDefaults(connection, 1, null, "parentSources: [{ kind: TRACKER_PARENT }]"),
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "No such change."),
        };

        // --- Reading the answer ---

        private static JsonNode Data(string answer, string field)
        {
            var root = JsonNode.Parse(answer)!;
            // Thrown rather than asserted, so that a scenario that collects several failures stops at this one.
            return root["errors"] is null && root["data"]?[field] is { } answered
                ? answered
                : throw new AssertionException($"WHAT: {field} was not answered. WHY: the app reads and changes it here. HOW: offer it on the schema. {answer}");
        }

        private static string RefusalIn(string answer, string change)
        {
            var refusal = Data(answer, change)["refusal"];
            return refusal is null ? "none" : $"{refusal["reason"]!.GetValue<string>()}: {refusal["message"]!.GetValue<string>()}";
        }

        private static string CodeIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>() ?? "no code";

        private static string MessageIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["message"]?.GetValue<string>() ?? "no error";

        private static string InTheSchema(string name) => JsonNamingPolicy.SnakeCaseUpper.ConvertName(name);

        /// <summary>The offered settings in the order of their names, since their order means nothing.</summary>
        private static string Comparable(JsonNode mapping)
        {
            var copy = mapping.DeepClone();
            foreach (var level in copy["levels"]!.AsArray())
            {
                level!["offeredDefaults"] = new JsonArray([.. level["offeredDefaults"]!.AsArray().Select(one => one!.GetValue<string>()).Order(StringComparer.Ordinal).Select(one => (JsonNode)one)]);
            }

            return copy.ToJsonString();
        }

        // --- The same over REST ---

        private async Task<T> OverRest<T>(Func<ConnectionMappingsController, Task<T>> ask)
        {
            using var scope = TheHarness.NewScope();
            var services = scope.ServiceProvider;
            return await ask(new ConnectionMappingsController(services.GetRequiredService<IConnectionMappingAdministration>(), services.GetRequiredService<ILevelDefaultsAdministration>()).AnsweringWithProblemDetails());
        }

        private static T ValueOf<T>(ActionResult<T> answered) => (T)((OkObjectResult)answered.Result!).Value!;

        private Task<ConnectionMappingDto> StoredMapping(int connection) => OverRest(async rest => ValueOf(await rest.GetMapping(connection)));

        private async Task<string> VersionOf(int connection) => (await StoredMapping(connection)).Version;

        private async Task<MappedLevelDto> LevelOf(int connection, int level) => (await StoredMapping(connection)).Levels.Single(one => one.Level == level);

        private async Task<string?> DefaultsVersionOf(int connection, int level) => (await LevelOf(connection, level)).DefaultsVersion;

        private async Task<IEnumerable<string>> TypesOn(int connection, int level) => (await LevelOf(connection, level)).Types.Select(type => type.Name);

        private async Task<string> DefaultsOn(int connection, int level)
        {
            static string Field(int? id) => id?.ToString() ?? "none";
            var held = (await LevelOf(connection, level)).Defaults!;
            var estimation = held.Estimation is { } bundle ? $"{bundle.AdditionalFieldDefinitionId} in {bundle.Unit}{(bundle.UseNonNumericEstimation == true ? $", categories {string.Join('/', bundle.EstimationCategoryValues!)}" : string.Empty)}" : "none";
            return $"parents [{string.Join(", ", (held.ParentSources ?? []).Select(entry => entry.AdditionalFieldDefinitionId?.ToString() ?? "own"))}]; estimation {estimation}; dependency {Field(held.DependencyField)}; size {Field(held.SizeEstimateField)}; owner {Field(held.FeatureOwnerField)}";
        }

        private async Task<string> EverythingStoredFor(params int[] connections)
        {
            var mappings = new List<string>();
            foreach (var connection in connections)
            {
                mappings.Add(await MappingOverRest(connection));
            }

            return string.Join('\n', mappings);
        }

        private Task<string> RefusalOverRest(int connection, int level, string body) => OverRest(async rest =>
        {
            var refused = await rest.SetLevelDefaults(connection, level, JsonSerializer.Deserialize<LevelDefaultsSaveDto>(body, AsTheApiReads)!);
            return refused.TheProblem()!.Detail!;
        });

        /// <summary>What REST answers, written the way the schema names it.</summary>
        private async Task<string> MappingOverRest(int connection)
        {
            var mapping = await StoredMapping(connection);
            return JsonSerializer.Serialize(
                new
                {
                    mapping.ConnectionId,
                    mapping.UsesItemTypes,
                    mapping.Version,
                    Levels = mapping.Levels.Select(level => new
                    {
                        level.Level,
                        level.UnitCount,
                        WritesBack = level.WriteBackScope is not null,
                        Types = level.Types.Select(type => new { type.Name, type.OnBothLevels }),
                        level.DefaultsVersion,
                        OfferedDefaults = (level.Defaults?.Held ?? new HashSet<SharedSetting>()).Select(setting => InTheSchema(setting.ToString())).Order(StringComparer.Ordinal),
                        Defaults = level.Defaults is not { } held ? null : new
                        {
                            ParentSources = held.ParentSources?.Select(entry => new { Kind = InTheSchema(entry.Kind!.Value.ToString()), AdditionalFieldId = entry.AdditionalFieldDefinitionId }),
                            Estimation = held.Estimation is not { } bundle ? null : new { AdditionalFieldId = bundle.AdditionalFieldDefinitionId, bundle.Unit, bundle.UseNonNumericEstimation, bundle.EstimationCategoryValues },
                            held.DependencyField,
                            held.SizeEstimateField,
                            held.FeatureOwnerField,
                        },
                    }),
                },
                AsTheApiReads);
        }

        private int FieldNamed(string name) => Read(context => context.Set<AdditionalFieldDefinition>().Single(field => field.DisplayName == name).Id);

        private T Read<T>(Func<LighthouseAppContext, T> step)
        {
            using var scope = TheHarness.NewScope();
            return step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private static JsonNode PublishedApi()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.Backend", "openapi", "v1.json")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The published API document was not found above the test assembly.");
            return JsonNode.Parse(File.ReadAllText(Path.Combine(directory!.FullName, "Lighthouse.Backend", "openapi", "v1.json")))!;
        }

        private sealed class UpdatesKept(List<ConnectionFetchShapeChanged> seen) : IDomainEventHandler<ConnectionFetchShapeChanged>
        {
            public Task HandleAsync(ConnectionFetchShapeChanged domainEvent, CancellationToken cancellationToken)
            {
                seen.Add(domainEvent);
                return Task.CompletedTask;
            }
        }
    }
}
