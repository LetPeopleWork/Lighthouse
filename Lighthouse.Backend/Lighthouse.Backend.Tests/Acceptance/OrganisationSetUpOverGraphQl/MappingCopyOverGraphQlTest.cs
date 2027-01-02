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
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>
    /// A connection's mapping previewed and copied from another connection over GraphQL, with no web host. The source lists
    /// Story, Bug and Task on the leaf level and Epic and Bug above it; the target lists Story, Spike and Bug and Epic.
    /// Platform Team reads Story and Spike, Ops Team only Spike. Alex is System Admin; Ines is signed in and holds no role.
    /// </summary>
    [TestFixture]
    public class MappingCopyOverGraphQlTest : GraphQlAtThePortTest
    {
        private const int Existing = 0;

        private const string ChangedMeanwhile = "CHANGED_MEANWHILE: The mapping or the units reading it changed since you looked. Load the mapping again and confirm.";

        private const string Refusal = "refusal { reason message }";

        private const string PreviewAsked =
            "preview { targetConnectionId sourceConnectionId targetVersion sourceVersion levels { level unitCount types { name onBothLevels } } "
            + "removed { level type } stopReading { level number name types } leftWithNone { level number name } alreadyTheSame }";

        private static readonly JsonSerializerOptions AsTheApiReads = new(JsonSerializerDefaults.Web);

        private static readonly string[] OnlyTheStory = ["Story"];

        private static readonly string[] OnTheLeafOfTheSource = ["Story", "Bug", "Task"];

        private static readonly string[] AboveTheLeafOfTheSource = ["Epic", "Bug"];

        private static readonly string[] OnTheLeafOfTheTarget = ["Story", "Spike", "Bug"];

        private static readonly string[] AboveTheLeafOfTheTarget = ["Epic"];

        private int source;
        private int target;
        private int platform;
        private int ops;

        // --- The preview ---

        [TestCase(false)]
        [TestCase(true)]
        public async Task The_preview_of_a_copy_says_what_REST_says(bool alreadyTheSame)
        {
            await GivenTwoConnections();
            if (alreadyTheSame)
            {
                await GivenTypes(target, OnTheLeafOfTheSource, AboveTheLeafOfTheSource);
                await GivenTheUnitsReadOnlyTheStory();
            }

            var answered = PreviewIn(await WhenAsked(Alex, Preview(target, source)));

            var overRest = await PreviewOverRest();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answered.ToJsonString(), Is.EqualTo(AsTheSchemaNamesIt(overRest)), "WHAT: the preview differs from the one REST answers. WHY: the admin confirms exactly what it names. HOW: answer the versions, the lists, the removed types and both groups of units from the same read.");
                Assert.That(
                    (overRest.AlreadyTheSame, overRest.Removed.Count, overRest.StopReading.Count, overRest.LeftWithNone.Count),
                    Is.EqualTo(alreadyTheSame ? (true, 0, 0, 0) : (false, 1, 2, 1)),
                    "Setting up the scenario: the compared preview does not show what the row is about.");
            }
        }

        // --- The copy ---

        [Test]
        public async Task A_copy_stores_exactly_the_previewed_lists_and_leaves_the_rest_of_the_target_alone()
        {
            await GivenTwoConnections();
            await GivenDefaultsOnTheTarget();
            var previewed = await PreviewOverRest();
            var defaultsBefore = await DefaultsOf(target);

            var copied = await WhenAsked(Alex, Copy(target, source, previewed.TargetVersion, previewed.SourceVersion, platform, ops));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(copied, "copyMapping"), Is.EqualTo("none"), "WHAT: a copy confirmed as previewed was refused. WHY: nothing moved. HOW: hand the two versions and the units on as named.");
                Assert.That(ListsOf((await StoredMapping(target)).Levels), Is.EqualTo(ListsOf(previewed.Levels)), "WHAT: the target lists other types than previewed. WHY: the admin agreed to exactly these. HOW: copy from the named source onto the named target.");
                Assert.That(await DefaultsOf(target), Is.EqualTo(defaultsBefore), "WHAT: the defaults of the target changed. WHY: only the item types are copied. HOW: write the lists only.");
                Assert.That(TypesReadBy(platform), Is.EqualTo(OnlyTheStory), "WHAT: a unit does not read what the preview left it. WHY: it stops reading only the removed type. HOW: let the service narrow it.");
                Assert.That(TypesReadBy(ops), Is.Empty, "WHAT: the unit left with none still reads a type. WHY: its only type is removed. HOW: let the service narrow it.");
            }
        }

        private static IEnumerable<TestCaseData> PairsThatCannotBeCopied()
        {
            yield return new TestCaseData("Jira target", "Jira target", "The mapping cannot be copied from a connection onto itself, so nothing was changed. Pick another connection of the same kind of tracker as the source.")
                .SetName("A_connection_is_not_copied_onto_itself");
            yield return new TestCaseData("Jira target", "Azure DevOps", "Copy a mapping only from a connection to the same kind of tracker.")
                .SetName("A_mapping_is_not_copied_from_another_kind_of_tracker");
            yield return new TestCaseData("Linear target", "Linear source", "Linear does not use types; nothing to map.")
                .SetName("A_mapping_is_not_copied_where_the_tracker_has_no_item_types");
        }

        [TestCaseSource(nameof(PairsThatCannotBeCopied))]
        public async Task A_pair_that_cannot_be_copied_is_refused_for_the_preview_and_the_copy(string onto, string from, string sentence)
        {
            await GivenTwoConnections();
            var (ontoId, fromId) = (ConnectionNamed(onto), ConnectionNamed(from));
            var before = await EverythingStored();

            var preview = await WhenAsked(Alex, Preview(ontoId, fromId));
            var copy = await WhenAsked(Alex, Copy(ontoId, fromId, await VersionOf(ontoId), await VersionOf(fromId)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(preview, "mappingCopyPreview"), Is.EqualTo($"NOT_ACCEPTED: {sentence}"), "WHAT: the preview is not refused in today's words. WHY: the admin learns why nothing can be copied. HOW: refuse in the payload with the sentence of the service.");
                Assert.That(Data(preview, "mappingCopyPreview")["preview"], Is.Null, "WHAT: a refused preview still shows one. WHY: there is nothing to confirm. HOW: answer the refusal alone.");
                Assert.That(RefusalIn(copy, "copyMapping"), Is.EqualTo($"NOT_ACCEPTED: {sentence}"), "WHAT: the copy is not refused in today's words. WHY: the admin learns why nothing was copied. HOW: answer the sentence for the outcome of the service.");
                Assert.That(await EverythingStored(), Is.EqualTo(before), "WHAT: a refused copy stored something. WHY: a refusal stores nothing. HOW: leave the decision to the service.");
            }
        }

        private static IEnumerable<TestCaseData> CopiesThatAreRefused()
        {
            yield return new TestCaseData("already the same", "NOT_ACCEPTED: The mapping is already the same.").SetName("A_copy_that_would_change_nothing_is_refused");
            yield return new TestCaseData("older target version", ChangedMeanwhile).SetName("A_copy_decided_before_the_target_changed_is_refused");
            yield return new TestCaseData("older source version", ChangedMeanwhile).SetName("A_copy_decided_before_the_source_changed_is_refused");
            yield return new TestCaseData("one unit fewer", ChangedMeanwhile).SetName("A_copy_confirmed_for_other_units_than_stop_reading_is_refused");
        }

        [TestCaseSource(nameof(CopiesThatAreRefused))]
        public async Task A_copy_that_no_longer_holds_is_refused_and_stores_nothing(string why, string refusal)
        {
            await GivenTwoConnections();
            if (why == "already the same")
            {
                await GivenTypes(target, OnTheLeafOfTheSource, AboveTheLeafOfTheSource);
            }

            var previewed = await PreviewOverRest();
            if (why == "older target version")
            {
                await GivenSomeoneAdded(target, "Task");
            }

            if (why == "older source version")
            {
                await GivenSomeoneAdded(source, "Chore");
            }

            int[] confirmed = why switch
            {
                "one unit fewer" => [platform],
                "already the same" => [],
                _ => [platform, ops],
            };
            var before = await EverythingStored();

            var copy = await WhenAsked(Alex, Copy(target, source, previewed.TargetVersion, previewed.SourceVersion, confirmed));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(copy, "copyMapping"), Is.EqualTo(refusal), "WHAT: the copy is not refused with its reason and today's sentence. WHY: the page reads the preview again on a change in between. HOW: answer the reason and the sentence for the outcome of the service.");
                Assert.That(await EverythingStored(), Is.EqualTo(before), "WHAT: a refused copy stored something. WHY: a refusal stores nothing. HOW: hand on both versions and the confirmed units.");
            }
        }

        [Test]
        public async Task A_copy_that_another_save_overtakes_is_refused_as_changed_meanwhile()
        {
            var anotherSave = new AnotherSaveOfAUnit();
            await GivenTwoConnections(services => services.AddScoped<IUnitStore>(provider => anotherSave.Beating(provider)));
            var previewed = await PreviewOverRest();
            var before = await EverythingStored();
            anotherSave.Of = platform;

            var copy = await WhenAsked(Alex, Copy(target, source, previewed.TargetVersion, previewed.SourceVersion, platform, ops));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(anotherSave.CameFirst, Is.True, "Setting up the scenario: the other save did not get in before the copy was saved.");
                Assert.That(RefusalIn(copy, "copyMapping"), Is.EqualTo(ChangedMeanwhile), "WHAT: an overtaken copy is not refused as changed meanwhile. WHY: a unit saved during the copy must not show as an unexpected error. HOW: answer the overtaken save as the other changes do.");
                Assert.That(await EverythingStored(), Is.EqualTo(before), "WHAT: an overtaken copy stored something. WHY: a refusal stores nothing. HOW: save the lists and the units in one transaction.");
            }
        }

        // --- A connection there is not ---

        [TestCase(9999, Existing, 9999)]
        [TestCase(Existing, 9998, 9998)]
        [TestCase(9999, 9998, 9999)]
        public async Task The_refusal_names_the_connection_that_does_not_exist(int onto, int from, int named)
        {
            await GivenTwoConnections();
            var (ontoId, fromId) = (onto == Existing ? target : onto, from == Existing ? source : from);
            var sentence = $"There is no connection {named}, so it has no mapping. It may have been deleted meanwhile; load the connections again and pick one of them.";

            var preview = await WhenAsked(Alex, Preview(ontoId, fromId));
            var copy = await WhenAsked(Alex, Copy(ontoId, fromId, "read", "read"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That((CodeIn(preview), MessageIn(preview)), Is.EqualTo(("not-found", sentence)), $"WHAT: the preview does not name the missing connection. WHY: the admin must know which one to pick again. HOW: let the module say which is missing. {preview}");
                Assert.That(RefusalIn(copy, "copyMapping"), Is.EqualTo($"NOT_FOUND: {sentence}"), "WHAT: the copy does not name the missing connection. WHY: the admin must know which one to pick again. HOW: let the module say which is missing.");
            }
        }

        // --- The right ---

        [Test]
        public async Task Only_a_System_Admin_previews_or_copies_whether_or_not_the_connections_exist()
        {
            await GivenTwoConnections();
            var previewed = await PreviewOverRest();
            var before = await EverythingStored();

            var codes = new List<string>();
            foreach (var (onto, from) in new[] { (target, source), (9999, source), (target, 9998) })
            {
                codes.Add(CodeIn(await WhenAsked(Ines, Preview(onto, from))));
                codes.Add(CodeIn(await WhenAsked(Ines, Copy(onto, from, previewed.TargetVersion, previewed.SourceVersion, platform, ops))));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(codes, Is.All.EqualTo("not-allowed"), "WHAT: someone without the right was not stopped first. WHY: only a System Admin previews or copies, and the answer must not tell which connections exist. HOW: ask for the right before anything is looked up.");
                Assert.That(await EverythingStored(), Is.EqualTo(before), "WHAT: something was stored for someone without the right. WHY: only a System Admin changes a mapping. HOW: stop before the service.");
            }
        }

        // --- The replaced REST addresses ---

        [TestCase("get", "/{connectionId}/copy-preview")]
        [TestCase("post", "/{connectionId}/copies")]
        public void The_published_API_marks_a_replaced_address_deprecated(string method, string path)
        {
            var operation = PublishedApi()["paths"]?[$"/api/v1/connection-mappings{path}"]?[method];

            Assert.That(operation, Is.Not.Null, $"WHAT: {method} {path} is not published. WHY: the address must answer as before. HOW: keep it.");
            Assert.That(operation!["deprecated"]?.GetValue<bool>(), Is.True, $"WHAT: {method} {path} is not marked deprecated. WHY: script writers must learn it is going. HOW: mark the action and publish the document again.");
        }

        // --- Given ---

        private async Task GivenTheSetUp(Action<IServiceCollection>? standIns = null)
        {
            await GivenAccessRulesAreOn(services =>
            {
                services.AddOrganisationSetup();
                services.AddOptionalFeatureAndTerminologySeeding();
                services.AddOrganisationStructure();
                services.AddWorkItems();
                services.AddSingleton(Mock.Of<IDomainEventHandler<ConnectionFetchShapeChanged>>());
                standIns?.Invoke(services);
            });

            using var scope = TheHarness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenTwoConnections(Action<IServiceCollection>? standIns = null)
        {
            await GivenTheSetUp(standIns);
            source = await GivenAConnection("Jira source", WorkTrackingSystems.Jira);
            target = await GivenAConnection("Jira target", WorkTrackingSystems.Jira);
            await GivenAConnection("Azure DevOps", WorkTrackingSystems.AzureDevOps);
            await GivenAConnection("Linear source", WorkTrackingSystems.Linear);
            await GivenAConnection("Linear target", WorkTrackingSystems.Linear);
            await GivenTypes(source, OnTheLeafOfTheSource, AboveTheLeafOfTheSource);
            await GivenTypes(target, OnTheLeafOfTheTarget, AboveTheLeafOfTheTarget);
            platform = await GivenAUnitOnTheTarget("Platform Team", "Story", "Spike");
            ops = await GivenAUnitOnTheTarget("Ops Team", "Spike");
        }

        private async Task<int> GivenAConnection(string name, WorkTrackingSystems tracker)
        {
            var connection = new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = tracker };
            await Seed(context => context.Add(connection));
            return connection.Id;
        }

        private async Task<int> GivenAUnitOnTheTarget(string name, params string[] types)
        {
            var unit = new Team
            {
                Name = name,
                WorkTrackingSystemConnectionId = target,
                DataRetrievalValue = "project = PAY",
                WorkItemTypes = [.. types],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };
            await Seed(context => context.Teams.Add(unit));
            return unit.Id;
        }

        private async Task GivenTypes(int connection, string[] onTheLeaf, string[] above)
        {
            using var scope = TheHarness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(connection, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = onTheLeaf, [LevelId.Portfolio] = above }),
                CancellationToken.None);
        }

        private Task GivenTheUnitsReadOnlyTheStory() => Seed(context =>
        {
            foreach (var unit in context.Teams)
            {
                unit.WorkItemTypes = ["Story"];
            }
        });

        private async Task GivenDefaultsOnTheTarget()
        {
            var field = new AdditionalFieldDefinition { DisplayName = "Points", Reference = "points" };
            await Seed(context => context.WorkTrackingSystemConnections.Include(one => one.AdditionalFieldDefinitions).Single(one => one.Id == target).AdditionalFieldDefinitions.Add(field));
            await Seed(context => context.WorkTrackingSystemConnections.Include(one => one.AdditionalFieldDefinitions).Single(one => one.Id == target)
                .SetDefaultsOn(LevelId.Team, new Lighthouse.Backend.Models.LevelDefaults(ParentSources.Of([ParentSourceEntry.TrackerParent]).List!, new EstimationBundle(field.Id, "points", false, []), null, null, null)));
        }

        private async Task GivenSomeoneAdded(int connection, string type)
        {
            var version = await VersionOf(connection);
            using var scope = TheHarness.NewScope();
            var added = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Add(connection, LevelId.Team, type, version);
            Assert.That(added, Is.InstanceOf<MappingWriteOutcome.Done>(), "Setting up the scenario: the other change was not stored.");
        }

        // --- When ---

        private static string Preview(int onto, int from)
            => $"query Q {{ mappingCopyPreview(connectionId: {onto}, from: {from}) {{ {PreviewAsked} {Refusal} }} }}";

        private static string Copy(int onto, int from, string targetVersion, string sourceVersion, params int[] confirmed)
            => $"mutation M {{ copyMapping(connectionId: {onto}, from: {from}, targetVersion: \"{targetVersion}\", sourceVersion: \"{sourceVersion}\", confirmedUnits: [{string.Join(", ", confirmed.Select(unit => $"{{ level: 1, number: {unit} }}"))}]) {{ {Refusal} }} }}";

        // --- Reading the answer ---

        private static JsonNode Data(string answer, string field)
        {
            var root = JsonNode.Parse(answer)!;
            // Thrown rather than asserted, so that a scenario that collects several failures stops at this one.
            return root["errors"] is null && root["data"]?[field] is { } answered
                ? answered
                : throw new AssertionException($"WHAT: {field} was not answered. WHY: the app previews and copies here. HOW: offer it on the schema. {answer}");
        }

        private static JsonNode PreviewIn(string answer)
        {
            var payload = Data(answer, "mappingCopyPreview");
            return payload["refusal"] is null && payload["preview"] is { } preview
                ? preview
                : throw new AssertionException($"WHAT: no preview was answered. WHY: the two connections can be copied. HOW: answer the preview without a refusal. {answer}");
        }

        private static string RefusalIn(string answer, string field)
        {
            var refusal = Data(answer, field)["refusal"];
            return refusal is null ? "none" : $"{refusal["reason"]!.GetValue<string>()}: {refusal["message"]!.GetValue<string>()}";
        }

        private static string CodeIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>() ?? "no code";

        private static string MessageIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["message"]?.GetValue<string>() ?? "no error";

        // --- The same over REST, and what is stored ---

        private async Task<T> OverRest<T>(Func<ConnectionMappingsController, Task<ActionResult<T>>> ask)
        {
            using var scope = TheHarness.NewScope();
            var services = scope.ServiceProvider;
            var answered = await ask(new ConnectionMappingsController(services.GetRequiredService<IConnectionMappingAdministration>(), services.GetRequiredService<ILevelDefaultsAdministration>()).AnsweringWithProblemDetails());
            return (T)((OkObjectResult)answered.Result!).Value!;
        }

        private Task<MappingCopyPreviewDto> PreviewOverRest() => OverRest<MappingCopyPreviewDto>(rest => rest.GetCopyPreview(target, source));

        private Task<ConnectionMappingDto> StoredMapping(int connection) => OverRest<ConnectionMappingDto>(rest => rest.GetMapping(connection));

        private async Task<string> VersionOf(int connection) => (await StoredMapping(connection)).Version;

        private async Task<string> DefaultsOf(int connection)
            => JsonSerializer.Serialize((await StoredMapping(connection)).Levels.Select(level => level.Defaults), AsTheApiReads);

        private static string ListsOf(IEnumerable<MappedLevelDto> levels)
            => string.Join(" | ", levels.Select(level => $"{level.Level}: {string.Join(", ", level.Types.Select(type => type.Name))}"));

        /// <summary>What REST answers, written the way the schema names it.</summary>
        private static string AsTheSchemaNamesIt(MappingCopyPreviewDto preview) => JsonSerializer.Serialize(
            new
            {
                preview.TargetConnectionId,
                preview.SourceConnectionId,
                preview.TargetVersion,
                preview.SourceVersion,
                Levels = preview.Levels.Select(level => new { level.Level, level.UnitCount, Types = level.Types.Select(type => new { type.Name, type.OnBothLevels }) }),
                Removed = preview.Removed.Select(removed => new { removed.Level, removed.Type }),
                StopReading = preview.StopReading.Select(unit => new { unit.Level, Number = unit.Id, unit.Name, unit.Types }),
                LeftWithNone = preview.LeftWithNone.Select(unit => new { unit.Level, Number = unit.Id, unit.Name }),
                preview.AlreadyTheSame,
            },
            AsTheApiReads);

        private async Task<string> EverythingStored()
        {
            var stored = new List<string>();
            foreach (var connection in Read(context => context.WorkTrackingSystemConnections.OrderBy(one => one.Id).Select(one => one.Id).ToList()))
            {
                stored.Add(JsonSerializer.Serialize(await StoredMapping(connection), AsTheApiReads));
            }

            stored.AddRange(new[] { platform, ops }.Select(unit => string.Join(", ", TypesReadBy(unit))));
            return string.Join('\n', stored);
        }

        private List<string> TypesReadBy(int unit) => Read(context => context.Teams.Single(one => one.Id == unit).WorkItemTypes);

        private int ConnectionNamed(string name) => Read(context => context.WorkTrackingSystemConnections.Single(one => one.Name == name).Id);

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

        /// <summary>
        /// Someone else's save of one unit, landing after the copy has read the unit and before the copy saves it. It goes
        /// through the copy's own database connection, because SQLite lets no second one write while the copy holds its
        /// transaction; the conflict that follows is the database's own.
        /// </summary>
        private sealed class AnotherSaveOfAUnit
        {
            public int? Of { get; set; }

            public bool CameFirst { get; private set; }

            public IUnitStore Beating(IServiceProvider services)
            {
                var real = new UnitStore(services.GetRequiredService<IRepository<Team>>(), services.GetRequiredService<IRepository<Portfolio>>());
                var context = services.GetRequiredService<LighthouseAppContext>();
                var store = new Mock<IUnitStore>(MockBehavior.Strict);
                store.Setup(port => port.SaveChanges()).Returns(async () =>
                {
                    if (Of is { } unit)
                    {
                        CameFirst = await context.Teams.Where(team => team.Id == unit)
                            .ExecuteUpdateAsync(team => team.SetProperty(stored => stored.ConcurrencyToken, Guid.NewGuid())) == 1;
                    }

                    await real.SaveChanges();
                });
                return store.Object;
            }
        }
    }
}
