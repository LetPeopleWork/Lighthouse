using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>
    /// The organisation's words, its switches and how old each level's data may get, asked and changed over GraphQL with no
    /// web host. Alex is System Admin; Ines is signed in and holds no role.
    /// </summary>
    [TestFixture]
    public class WordsSwitchesAndFreshnessOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string PremiumNeeded = "Access Denied: Premium Features Required";

        private const string OrderingSwitch = "FeatureOrdering";

        private const string UsageSwitch = "UsageData";

        private const string FreeSwitch = "CompactLists";

        private const string Words = "query Words { terminology { key value defaultValue description namesALevel } }";

        private const string Switches = "query Switches { optionalFeatures { key name description enabled isPremium isPreview } }";

        private const string Freshness = "query Freshness { dataFreshness { level maxAgeMinutes } }";

        private const string RefreshEverything = "mutation RefreshEveryUnit { refreshEveryUnit { refusal { reason message } } }";

        private static readonly string[] AsANewInstallation = ["1: 240", "2: 240"];

        private static readonly string[] LevelTwoSetApart = ["1: 240", "2: 90"];

        // Each would go through for a System Admin with Premium: it differs from what is stored, and what it names exists.
        private static readonly string[] EveryChange =
        [
            "mutation M { saveTerminology(terms: [{ key: \"blocked\", value: \"Impeded\" }]) { refusal { reason message } } }",
            "mutation M { setOptionalFeature(key: \"CompactLists\", enabled: true) { refusal { reason message } } }",
            "mutation M { setDataFreshness(level: 1, maxAgeMinutes: 30) { refusal { reason message } } }",
            RefreshEverything,
        ];

        private readonly List<UnitId> refreshesAskedFor = [];

        private readonly List<FeatureOrderingPolicy> orderingChangesAnnounced = [];

        // --- Reading ---

        [Test]
        public async Task A_signed_in_reader_is_told_the_same_words_as_over_REST()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            await GivenTheWordIsStored("blocked", "Impeded");

            var answer = await WhenAsked(Ines, Words);

            var told = Data(answer, "terminology").AsArray().Select(word => WordLine(
                Text(word!, "key"), Text(word!, "value"), Text(word!, "defaultValue"), Text(word!, "description"), word!["namesALevel"]!.GetValue<bool>())).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(told, Does.Contain(WordLine("blocked", "Impeded", "Blocked", DescriptionOf("blocked"), false)), "WHAT: the organisation's own word is not told. WHY: every page shows it. HOW: answer the stored words.");
                Assert.That(told, Is.EqualTo(WordsOverRest()), "WHAT: the words differ from REST. WHY: a page would change its words by moving. HOW: answer from the same service.");
            }
        }

        [Test]
        public async Task A_signed_in_reader_is_told_the_same_switches_as_over_REST()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            await GivenAFreeSwitch(enabled: true);

            var answer = await WhenAsked(Ines, Switches);

            var told = Data(answer, "optionalFeatures").AsArray().Select(one => SwitchLine(
                Text(one!, "key"), Text(one!, "name"), Text(one!, "description"), one!["enabled"]!.GetValue<bool>(), one["isPremium"]!.GetValue<bool>(), one["isPreview"]!.GetValue<bool>())).ToList();
            var overRest = SwitchesOverRest();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(overRest, Has.Count.EqualTo(3), "Setting up the scenario: the two seeded switches and the free one.");
                Assert.That(told, Is.EquivalentTo(overRest), "WHAT: the switches differ from REST. WHY: the settings page would show another state. HOW: answer the stored rows.");
            }
        }

        [Test]
        public async Task A_System_Admin_is_told_the_freshness_of_every_level_as_over_REST()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            await GivenTheFreshnessOfLevel(2, 90);

            var answer = await WhenAsked(Alex, Freshness);

            var told = Data(answer, "dataFreshness").AsArray().Select(one => $"{one!["level"]}: {one["maxAgeMinutes"]}").ToList();
            var overRest = await FreshnessOverRest();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(overRest, Is.EqualTo(LevelTwoSetApart), "Setting up the scenario: each level holds its own value.");
                Assert.That(told, Is.EquivalentTo(overRest), "WHAT: the freshness differs from REST. WHY: the settings page would show another value. HOW: answer the value of each level.");
            }
        }

        [Test]
        public async Task Someone_without_the_right_is_not_told_the_freshness()
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Ines, Freshness);

            Assert.That(CodeIn(answer), Is.EqualTo("not-allowed"), $"WHAT: freshness was not refused. WHY: REST gives it to a System Admin only. HOW: ask for that right. {answer}");
        }

        // --- Who may change ---

        [Test]
        public async Task Someone_without_the_right_changes_nothing_with_or_without_Premium(
            [ValueSource(nameof(EveryChange))] string change, [Values] bool premium)
        {
            await GivenTheOrganisationIsSetUp(premium);
            await GivenAFreeSwitch(enabled: false);
            await GivenAUnit(1, 1);

            var answer = await WhenAsked(Ines, change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodeIn(answer), Is.EqualTo("not-allowed"), $"WHAT: the change was not refused for the missing right. WHY: only a System Admin changes the set-up, and a viewer is not sent to buy a licence. HOW: ask the right before anything else. {answer}");
                Assert.That(StoredWord("blocked"), Is.Empty);
                Assert.That(SwitchIsOn(FreeSwitch), Is.False);
                Assert.That(await FreshnessOverRest(), Is.EqualTo(AsANewInstallation));
                Assert.That(refreshesAskedFor, Is.Empty);
            }
        }

        // --- Words ---

        [Test]
        public async Task A_System_Admin_with_Premium_changes_a_word_that_REST_then_answers()
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Alex, "mutation M { saveTerminology(terms: [{ key: \"blocked\", value: \"Impeded\" }]) { refusal { reason message } } }");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "saveTerminology"), Is.EqualTo("none"), "WHAT: the save was refused. WHY: a System Admin with Premium may change words. HOW: store them.");
                Assert.That(WordsOverRest(), Does.Contain(WordLine("blocked", "Impeded", "Blocked", DescriptionOf("blocked"), false)), "WHAT: the new word is not stored. WHY: every page would keep the old one. HOW: save it.");
            }
        }

        [Test]
        public async Task Without_Premium_no_word_is_changed_and_the_answer_says_Premium_is_missing()
        {
            await GivenTheOrganisationIsSetUp(premium: false);

            var answer = await WhenAsked(Alex, "mutation M { saveTerminology(terms: [{ key: \"blocked\", value: \"Impeded\" }]) { refusal { reason message } } }");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "saveTerminology"), Is.EqualTo($"NOT_PREMIUM: {PremiumNeeded}"), "WHAT: the refusal does not say Premium is missing. WHY: the reader must tell it from a missing right. HOW: answer it from the service.");
                Assert.That(StoredWord("blocked"), Is.Empty, "WHAT: a refused change was stored. WHY: words are a Premium change. HOW: refuse before storing.");
            }
        }

        [Test]
        public async Task A_word_that_names_a_level_is_refused_and_nothing_of_the_request_is_stored()
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Alex, "mutation M { saveTerminology(terms: [{ key: \"blocked\", value: \"Impeded\" }, { key: \"team\", value: \"Crew\" }]) { refusal { reason message } } }");

            var refusal = RefusalIn(answer, "saveTerminology");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Does.StartWith("NOT_ACCEPTED: ").And.Contain("The words team name a level, so Terminology does not change them; nothing of the request was saved."), "WHAT: the reason or the sentence of today is missing. WHY: it tells which word to leave out. HOW: send both.");
                Assert.That(refusal, Does.Not.Contain("api/latest"), "WHAT: the refusal names a REST address. WHY: this caller does not use REST. HOW: leave the address out.");
                Assert.That(StoredWord("blocked"), Is.Empty, "WHAT: a part of a refused request was stored. WHY: a refused change stores nothing. HOW: check before storing.");
            }
        }

        // --- Switches ---

        [TestCase(UsageSwitch, true)]
        [TestCase(FreeSwitch, true)]
        [TestCase(FreeSwitch, false)]
        public async Task A_switch_the_licence_allows_is_switched_and_REST_then_answers_it(string key, bool premium)
        {
            await GivenTheOrganisationIsSetUp(premium);
            await GivenAFreeSwitch(enabled: false);

            var answer = await WhenAsked(Alex, SetSwitch(key, enabled: true));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "setOptionalFeature"), Is.EqualTo("none"), "WHAT: the switch was refused. WHY: this licence allows it. HOW: switch it.");
                Assert.That(SwitchIsOn(key), Is.True, "WHAT: the switch is not stored. WHY: the page would show it off again. HOW: store it.");
            }
        }

        [Test]
        public async Task A_Premium_switch_without_Premium_stays_as_it_is()
        {
            await GivenTheOrganisationIsSetUp(premium: false);

            var answer = await WhenAsked(Alex, SetSwitch(UsageSwitch, enabled: true));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "setOptionalFeature"), Is.EqualTo($"NOT_PREMIUM: {PremiumNeeded}"), "WHAT: a Premium switch was not refused for Premium. WHY: REST refuses it with these words. HOW: decide it in the service both use.");
                Assert.That(SwitchIsOn(UsageSwitch), Is.False, "WHAT: a refused switch was stored. WHY: it is a Premium switch. HOW: refuse before storing.");
            }
        }

        [Test]
        public async Task Switching_who_orders_the_Features_has_them_forecast_again()
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Alex, SetSwitch(OrderingSwitch, enabled: true));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "setOptionalFeature"), Is.EqualTo("none"));
                Assert.That(orderingChangesAnnounced, Is.EqualTo(new[] { FeatureOrderingPolicy.ManualOrder }), "WHAT: the change of order was not announced once. WHY: the forecasts would keep the old order. HOW: switch through the switch's own step, not by storing the row.");
            }
        }

        [Test]
        public async Task A_switch_that_does_not_exist_is_refused()
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Alex, SetSwitch("NoSuchSwitch", enabled: true));

            var refusal = RefusalIn(answer, "setOptionalFeature");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Does.StartWith("NOT_FOUND: "), $"WHAT: the unknown switch was not refused as not found. WHY: REST answers not found. HOW: refuse a key that has no row in the answer. {answer}");
                Assert.That(StoredSwitchKeys(), Does.Not.Contain("NoSuchSwitch"));
            }
        }

        // --- Freshness ---

        [TestCase(1, false)]
        [TestCase(45, true)]
        public async Task The_freshness_of_one_level_is_saved_and_the_other_keeps_its_own(int minutes, bool premium)
        {
            await GivenTheOrganisationIsSetUp(premium);

            var answer = await WhenAsked(Alex, SetFreshness(level: 1, minutes));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "setDataFreshness"), Is.EqualTo("none"), "WHAT: a valid value was refused. WHY: one minute or more is accepted, with or without Premium. HOW: store it.");
                Assert.That(await FreshnessOverRest(), Is.EqualTo(new[] { $"1: {minutes}", "2: 240" }), "WHAT: REST answers other values. WHY: one level was changed. HOW: save that level only.");
            }
        }

        [TestCase(1, 0, "NOT_ACCEPTED", "At least 1 minute")]
        [TestCase(7, 30, "NOT_FOUND", "There is no level 7.")]
        public async Task A_freshness_that_cannot_be_kept_is_refused_with_the_sentence_of_today(int level, int minutes, string reason, string sentence)
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Alex, SetFreshness(level, minutes));

            var refusal = RefusalIn(answer, "setDataFreshness");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Does.StartWith($"{reason}: {sentence}"), "WHAT: the reason or the sentence of today is missing. WHY: it says what to change. HOW: send the reason and the sentence the save answers.");
                Assert.That(refusal, Does.Not.Contain("api/latest"), "WHAT: the refusal names a REST address. WHY: this caller does not use REST. HOW: leave the address out.");
                Assert.That(await FreshnessOverRest(), Is.EqualTo(AsANewInstallation), "WHAT: a refused value changed a level. WHY: a refused change stores nothing. HOW: refuse before storing.");
            }
        }

        // --- Updating every unit ---

        [Test]
        public async Task Updating_every_unit_asks_for_each_once_and_the_leaf_units_first()
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            var upper = await GivenAUnit(2, 5);
            var first = await GivenAUnit(1, 1);
            var second = await GivenAUnit(1, 3);

            var answer = await WhenAsked(Alex, RefreshEverything);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "refreshEveryUnit"), Is.EqualTo("none"));
                Assert.That(refreshesAskedFor, Is.EquivalentTo(new[] { first, second, upper }), "WHAT: not every unit was asked once. WHY: one click updates everything. HOW: use the refresh of every unit.");
                Assert.That(refreshesAskedFor.LastOrDefault(), Is.EqualTo(upper), "WHAT: a level was asked before the one below it. WHY: it reads what that one fetched. HOW: go from the leaf level up.");
            }
        }

        [Test]
        public async Task Without_Premium_no_unit_is_updated_and_the_answer_says_Premium_is_missing()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            await GivenAUnit(1, 1);

            var answer = await WhenAsked(Alex, RefreshEverything);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "refreshEveryUnit"), Is.EqualTo($"NOT_PREMIUM: {PremiumNeeded}"), "WHAT: the refusal does not say Premium is missing. WHY: updating everything is a Premium action. HOW: answer it from the service.");
                Assert.That(refreshesAskedFor, Is.Empty, "WHAT: a unit was updated although refused. WHY: nothing happens on a refusal. HOW: refuse before asking.");
            }
        }

        // --- The replaced REST addresses ---

        [TestCase("get", "/api/v1/Terminology/all")]
        [TestCase("put", "/api/v1/Terminology")]
        [TestCase("get", "/api/v1/OptionalFeatures")]
        [TestCase("get", "/api/v1/OptionalFeatures/{featureKey}")]
        [TestCase("post", "/api/v1/OptionalFeatures/{featureKey}")]
        [TestCase("get", "/api/v1/AppSettings/DataFreshness")]
        [TestCase("put", "/api/v1/AppSettings/DataFreshness")]
        [TestCase("get", "/api/v1/AppSettings/FeatureOrdering")]
        [TestCase("put", "/api/v1/AppSettings/FeatureOrdering")]
        [TestCase("post", "/api/v1/Levels/refresh")]
        public void The_published_API_marks_a_replaced_address_deprecated(string method, string path)
        {
            var operation = PublishedApi()["paths"]?[path]?[method];

            Assert.That(operation, Is.Not.Null, $"WHAT: {method} {path} is not published. WHY: the address must answer as before. HOW: keep it.");
            Assert.That(operation!["deprecated"]?.GetValue<bool>(), Is.True, $"WHAT: {method} {path} is not marked deprecated. WHY: script writers must learn it is going. HOW: mark the action obsolete and publish the document again.");
        }

        // --- Given ---

        private async Task GivenTheOrganisationIsSetUp(bool premium)
        {
            refreshesAskedFor.Clear();
            orderingChangesAnnounced.Clear();
            var refresh = new Mock<IUnitRefresh>();
            refresh.Setup(asked => asked.TriggerUpdate(It.IsAny<UnitId>())).Callback<UnitId>(refreshesAskedFor.Add);
            var ordering = new Mock<IDomainEventHandler<FeatureOrderingPolicyChanged>>();
            ordering.Setup(told => told.HandleAsync(It.IsAny<FeatureOrderingPolicyChanged>(), It.IsAny<CancellationToken>()))
                .Callback<FeatureOrderingPolicyChanged, CancellationToken>((change, _) => orderingChangesAnnounced.Add(change.Policy))
                .Returns(Task.CompletedTask);

            await GivenAccessRulesAreOn(services =>
            {
                services.AddOrganisationSetup();
                services.AddOptionalFeatureAndTerminologySeeding();
                services.AddOrganisationStructure();
                services.AddWorkItems();
                services.AddSingleton(refresh.Object);
                services.AddSingleton(ordering.Object);
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures() == premium));
            });

            using var scope = TheHarness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private Task GivenTheWordIsStored(string key, string value)
            => Seed(context => context.Set<TerminologyEntry>().Single(word => word.Key == key).Value = value);

        private Task GivenAFreeSwitch(bool enabled)
            => Seed(context => context.Add(new OptionalFeature { Id = 0, Key = FreeSwitch, Name = "Compact lists", Description = "Shows shorter lists.", Enabled = enabled, IsPremium = false, IsPreview = true }));

        private async Task GivenTheFreshnessOfLevel(int level, int minutes)
        {
            using var scope = TheHarness.NewScope();
            var levels = await scope.ServiceProvider.GetRequiredService<ILevelFreshnessSettings>().All(CancellationToken.None);
            Assert.That(levels.Keys.Select(held => held.ToNumber()), Does.Contain(level), "Setting up the scenario: the level is not built.");
            var controller = ActivatorUtilities.CreateInstance<AppSettingsController>(scope.ServiceProvider);
            var saved = await controller.UpdateDataFreshness(new DataFreshnessDto { LevelId = level, MaxAgeMinutes = minutes }, CancellationToken.None);
            Assert.That(saved, Is.InstanceOf<OkResult>(), "Setting up the scenario: the value was not saved.");
        }

        // --- When ---

        private static string SetSwitch(string key, bool enabled)
            => $"mutation M {{ setOptionalFeature(key: \"{key}\", enabled: {(enabled ? "true" : "false")}) {{ refusal {{ reason message }} }} }}";

        private static string SetFreshness(int level, int minutes)
            => $"mutation M {{ setDataFreshness(level: {level}, maxAgeMinutes: {minutes}) {{ refusal {{ reason message }} }} }}";

        // --- Reading the answer and what is stored ---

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
            return refusal is null ? "none" : $"{Text(refusal, "reason")}: {Text(refusal, "message")}";
        }

        private static string CodeIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>() ?? "no code";

        private static string Text(JsonNode node, string member) => node[member]!.GetValue<string>();

        private static string WordLine(string key, string value, string defaultValue, string description, bool namesALevel)
            => $"{key}|{value}|{defaultValue}|{description}|{namesALevel}";

        private static string SwitchLine(string key, string name, string description, bool enabled, bool isPremium, bool isPreview)
            => $"{key}|{name}|{description}|{enabled}|{isPremium}|{isPreview}";

        private List<string> WordsOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = ActivatorUtilities.CreateInstance<TerminologyController>(scope.ServiceProvider).GetAllTerminology();
            var words = (IEnumerable<TerminologyEntry>)((OkObjectResult)answered.Result!).Value!;
            return [.. words.Select(word => WordLine(word.Key, word.Value, word.DefaultValue, word.Description, word.NamesALevel))];
        }

        private List<string> SwitchesOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = ActivatorUtilities.CreateInstance<OptionalFeaturesController>(scope.ServiceProvider).GetAll();
            var switches = (IEnumerable<OptionalFeature>)((OkObjectResult)answered.Result!).Value!;
            return [.. switches.Select(one => SwitchLine(one.Key, one.Name, one.Description, one.Enabled, one.IsPremium, one.IsPreview))];
        }

        private async Task<List<string>> FreshnessOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = await ActivatorUtilities.CreateInstance<AppSettingsController>(scope.ServiceProvider).GetDataFreshness(CancellationToken.None);
            var values = (IEnumerable<DataFreshnessDto>)((OkObjectResult)answered.Result!).Value!;
            return [.. values.OrderBy(value => value.LevelId).Select(value => $"{value.LevelId}: {value.MaxAgeMinutes}")];
        }

        private string DescriptionOf(string key) => Read(context => context.Set<TerminologyEntry>().Single(word => word.Key == key).Description);

        private string StoredWord(string key) => Read(context => context.Set<TerminologyEntry>().Single(word => word.Key == key).Value);

        private bool SwitchIsOn(string key) => Read(context => context.Set<OptionalFeature>().Single(one => one.Key == key).Enabled);

        private List<string> StoredSwitchKeys() => Read(context => context.Set<OptionalFeature>().Select(one => one.Key).ToList());

        private T Read<T>(Func<LighthouseAppContext, T> step)
        {
            using var scope = TheHarness.NewScope();
            return step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private static JsonNode PublishedApi()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "openapi", "v1.json")) && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.Backend", "openapi", "v1.json")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The published API document was not found above the test assembly.");
            var beside = Path.Combine(directory!.FullName, "openapi", "v1.json");
            return JsonNode.Parse(File.ReadAllText(File.Exists(beside) ? beside : Path.Combine(directory.FullName, "Lighthouse.Backend", "openapi", "v1.json")))!;
        }
    }
}
