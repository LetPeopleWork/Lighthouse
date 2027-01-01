using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>
    /// The levels of the organisation and the notes after an upgrade, asked and changed over GraphQL with no web host.
    /// Alex is System Admin; Ines is signed in and holds no role.
    /// </summary>
    [TestFixture]
    public class LevelsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string PremiumNeeded = "Access Denied: Premium Features Required";

        private const string ThirdLevelNeedsPremium = "More than two levels need a Premium license. Add a Premium license under Settings, then add the level again.";

        private const string ChangedMeanwhile = "Someone changed the levels meanwhile. Load them again and retry.";

        private const string RenameChangedMeanwhile = "Someone else changed the levels at the same time. Read the levels again under Organization, Structure & terms, and rename the level from what is shown there.";

        private const string NoSuchNote = "Read the upgrade notes again under Organization, Structure & terms, and dismiss a type line that is shown there.";

        private const string Levels = "query Levels { levels { level ordinal unitSingular unitPlural itemSingular itemPlural unitCount } }";

        private const string MappedOn = "query Mapped { levels { level mappedOn } }";

        private const string UpgradeNotes = "query Notes { upgradeNotes { needsItemTypes { level unitId unitName connectionName } typesOnBothLevels { connectionId connectionName type } movedItems { referenceId itemName lostByName holderName leftDeliveries } } }";

        private const string Refusal = "{ refusal { reason message } }";

        private static readonly string AddPrograms = Add("Program", "Programs", "Change", "Changes");

        private static readonly string RenameToSquads = Rename(1, "Squad", "Squads", "Task", "Tasks");

        private static readonly string[] EveryChange = ["addLevel", "renameLevel", "removeLevel", "dismissUpgradeNote"];

        private static readonly string[] EveryChangeToTheLevels = ["addLevel", "renameLevel", "removeLevel"];

        private static readonly string[] OnlyAlpha = ["Alpha"];

        private static readonly string[] OnlyTheAddedLevel = ["3|3|Program|Programs|Change|Changes|0"];

        private static readonly string[] LevelMembers = ["level", "ordinal", "unitSingular", "unitPlural", "itemSingular", "itemPlural", "unitCount"];

        private static readonly string[] AlphaAndJira = ["Alpha", "Jira prod"];

        private bool hasPremium;

        private bool someoneElseWrites;

        // --- Reading ---

        [Test]
        public async Task A_signed_in_reader_is_told_the_same_levels_as_over_REST([Values] bool threeLevels)
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            if (threeLevels)
            {
                await GivenALevelOnTopNamedPrograms();
            }

            await GivenAUnit(1, 1);
            await GivenAUnit(1, 2);
            await GivenAUnit(2, 1);
            hasPremium = false;

            var answer = await WhenAsked(Ines, Levels);

            List<string> expected = ["1|1|Team|Teams|Work Item|Work Items|2", "2|2|Portfolio|Portfolios|Feature|Features|1"];
            if (threeLevels)
            {
                expected.Add("3|3|Program|Programs|Change|Changes|0");
            }

            var told = LevelLines(Data(answer, "levels").AsArray());
            using (Assert.EnterMultipleScope())
            {
                Assert.That(told, Is.EqualTo(expected), "WHAT: the levels told differ. WHY: every page names its levels from here. HOW: answer the held levels in their order, with their unit counts.");
                Assert.That(told, Is.EqualTo(await LevelsOverRest()), "WHAT: the levels differ from REST. WHY: a page would name a level differently by moving. HOW: answer from the same query.");
            }
        }

        [Test]
        public async Task A_signed_in_reader_is_told_which_connections_map_each_level_as_over_REST()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            await GivenAConnectionMapping("Jira prod", levelOne: ["Story"], levelTwo: []);
            await GivenAConnectionMapping("Alpha", levelOne: ["Bug"], levelTwo: ["Epic"]);

            var answer = await WhenAsked(Ines, MappedOn);

            var told = Data(answer, "levels").AsArray().Select(level => MappedLine(level!["level"]!.GetValue<int>(), level["mappedOn"]!.AsArray().Select(name => name!.GetValue<string>()))).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(told, Is.EqualTo(new[] { MappedLine(1, AlphaAndJira), MappedLine(2, OnlyAlpha) }), "WHAT: the connections named per level are wrong. WHY: an admin sees which level still needs setting up. HOW: name every connection that maps the level.");
                Assert.That(told, Is.EqualTo(await MappedOnOverRest()), "WHAT: differs from REST. WHY: the table must not change by moving. HOW: answer from the same query.");
            }
        }

        [Test]
        public async Task Levels_that_are_not_built_yet_are_an_ordinary_error_and_are_answered_once_they_are()
        {
            await GivenNothingIsBuiltYet();

            var read = await WhenAsked(Alex, Levels);
            var added = await WhenAsked(Alex, AddPrograms);
            var removed = await WhenAsked(Alex, Remove(2));
            await GivenTheStartUpStepHasRun();
            var readAfterwards = await WhenAsked(Ines, Levels);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Errors(read), Is.Not.Empty, $"WHAT: levels that are not built were answered. WHY: an empty list reads as an organisation without levels; the pages fall back to the built-in words on an error. HOW: answer an error. {read}");
                Assert.That(Errors(added), Is.Not.Empty, $"WHAT: an add before the levels are built was not an error. WHY: nothing is there to add to. HOW: answer an error. {added}");
                Assert.That(Errors(removed), Is.Not.Empty, $"WHAT: a removal before the levels are built was not an error. WHY: nothing is there to remove. HOW: answer an error. {removed}");
                Assert.That(Data(readAfterwards, "levels").AsArray(), Has.Count.EqualTo(2));
            }
        }

        [Test]
        public async Task The_upgrade_notes_are_told_to_a_System_Admin_only_and_as_over_REST()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            var connection = await GivenTheUpgradeLeftNotes();

            var answer = await WhenAsked(Alex, UpgradeNotes);
            var refused = await WhenAsked(Ines, UpgradeNotes);

            var told = NoteLines(Data(answer, "upgradeNotes"));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(told, Is.EqualTo(new[]
                {
                    "needs 1|1|Checkout 1-1|Connection of Checkout 1-1",
                    "needs 2|1|Checkout 2-1|Connection of Checkout 2-1",
                    $"both {connection}|Jira prod|Bug",
                    $"both {connection}|Jira prod|Epic",
                    "moved FTR-1|Pay by card|Loser|Holder|August,July",
                }), "WHAT: the notes told differ. WHY: an admin acts on them after an upgrade. HOW: answer all three lists with every member.");
                Assert.That(told, Is.EqualTo(await NotesOverRest()), "WHAT: the notes differ from REST. WHY: nothing changes for the admin. HOW: answer from the same query.");
                Assert.That(CodeIn(refused), Is.EqualTo("not-allowed"), $"WHAT: the notes were not refused. WHY: they are for a System Admin. HOW: ask for that right. {refused}");
            }
        }

        // --- Who may change ---

        [Test]
        public async Task Someone_without_the_right_changes_nothing_with_or_without_Premium(
            [ValueSource(nameof(EveryChange))] string change, [Values] bool premium)
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            var connection = await GivenTheUpgradeLeftNotes(unitsReadingNoTypes: false);
            hasPremium = premium;
            var asked = change == "dismissUpgradeNote" ? Dismiss(connection, "Epic") : Change(change);
            var before = await WhatIsStored();

            var answer = await WhenAsked(Ines, asked);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodeIn(answer), Is.EqualTo("not-allowed"), $"WHAT: the change was not refused for the missing right. WHY: only a System Admin changes the levels. HOW: ask the right before anything else. {answer}");
                Assert.That(await WhatIsStored(), Is.EqualTo(before), "WHAT: something was stored. WHY: a refusal stores nothing. HOW: refuse before writing.");
            }

            if (premium)
            {
                var byAlex = await WhenAsked(Alex, asked);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(RefusalIn(byAlex, change), Is.EqualTo("none"), "WHAT: the same change is refused for a System Admin. WHY: the refusal above must be about the right alone. HOW: let the admin through.");
                    Assert.That(await WhatIsStored(), Is.Not.EqualTo(before), "WHAT: the admin's change stored nothing. WHY: it was accepted. HOW: store it.");
                }
            }
        }

        // --- Adding ---

        [Test]
        public async Task A_System_Admin_with_Premium_adds_a_named_level_on_top_that_REST_then_answers()
        {
            await GivenTheOrganisationIsSetUp(premium: true);

            var answer = await WhenAsked(Alex, AddPrograms);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "addLevel"), Is.EqualTo("none"));
                Assert.That((await LevelsOverRest()).Skip(2), Is.EqualTo(OnlyTheAddedLevel), "WHAT: the level was not added with its four names. WHY: every page names it. HOW: pass each name to the service as given.");
            }
        }

        [Test]
        public async Task Without_Premium_a_second_level_is_added_and_a_third_is_not()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            var removed = await WhenAsked(Alex, Remove(2));
            Assert.That(RefusalIn(removed, "removeLevel"), Is.EqualTo("none"), "Setting up the scenario: the second level was not removed.");

            var second = await WhenAsked(Alex, AddPrograms);
            var held = await WhatIsStored();
            var third = await WhenAsked(Alex, Add("Goal", "Goals", "Theme", "Themes"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(second, "addLevel"), Is.EqualTo("none"), "WHAT: a second level was refused. WHY: two levels are free. HOW: leave the allowance to the service.");
                Assert.That(held[1], Does.Contain("Program|Programs|Change|Changes"));
                Assert.That(RefusalIn(third, "addLevel"), Is.EqualTo($"NOT_PREMIUM: {ThirdLevelNeedsPremium}"), "WHAT: a third level was not refused with today's sentence. WHY: it needs Premium. HOW: answer the reason with the sentence REST gives.");
                Assert.That(await WhatIsStored(), Is.EqualTo(held), "WHAT: a refused add stored something. WHY: a refusal stores nothing. HOW: refuse before writing.");
            }
        }

        // A released client adds the removed level back over REST with no body; the app always names the level it adds.
        [Test]
        public async Task A_level_is_only_added_with_its_four_names()
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            Assert.That(RefusalIn(await WhenAsked(Alex, Remove(2)), "removeLevel"), Is.EqualTo("none"));
            var before = await WhatIsStored();

            var unnamed = await WhenAsked(Alex, $"mutation M {{ addLevel {Refusal} }}");
            var afterUnnamed = await WhatIsStored();
            var named = await WhenAsked(Alex, AddPrograms);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Errors(unnamed), Is.Not.Empty, $"WHAT: an add without names was taken. WHY: the schema asks for all four, as the app sends them. HOW: make the four arguments required. {unnamed}");
                Assert.That(afterUnnamed, Is.EqualTo(before), "WHAT: an add without names stored a level. WHY: nothing may be named for the admin. HOW: require the names.");
                Assert.That(RefusalIn(named, "addLevel"), Is.EqualTo("none"));
            }
        }

        [TestCase("addLevel", "NOT_ACCEPTED: Give UnitPlural, ItemSingular a name that is not blank and add the level again.")]
        [TestCase("renameLevel", "NOT_ACCEPTED: Give UnitPlural, ItemSingular a name that is not blank and save the rename again.")]
        public async Task A_name_left_blank_is_refused_and_nothing_is_stored(string change, string expected)
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            var before = await WhatIsStored();

            var answer = await WhenAsked(Alex, change == "addLevel" ? Add("Program", "  ", "", "Changes") : Rename(1, "Squad", "  ", "", "Tasks"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, change), Is.EqualTo(expected), "WHAT: the blank names are not refused with today's sentence. WHY: a level needs all four. HOW: answer the missing fields as REST does.");
                Assert.That(await WhatIsStored(), Is.EqualTo(before), "WHAT: a refused change stored something. WHY: a refusal stores nothing. HOW: refuse before writing.");
            }
        }

        // --- Renaming ---

        [TestCase(true)]
        [TestCase(false)]
        public async Task A_level_is_renamed_with_Premium_only(bool premium)
        {
            await GivenTheOrganisationIsSetUp(premium);
            var before = await WhatIsStored();

            var answer = await WhenAsked(Alex, RenameToSquads);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "renameLevel"), Is.EqualTo(premium ? "none" : $"NOT_PREMIUM: {PremiumNeeded}"), "WHAT: wrong answer to a rename. WHY: renaming is a Premium action. HOW: decide it in the service, not in the REST filter.");
                Assert.That((await LevelsOverRest())[0], Is.EqualTo(premium ? "1|1|Squad|Squads|Task|Tasks|0" : "1|1|Team|Teams|Work Item|Work Items|0"));
                Assert.That(await WhatIsStored(), premium ? Is.Not.EqualTo(before) : Is.EqualTo(before));
            }
        }

        [Test]
        public async Task A_level_there_is_not_cannot_be_renamed()
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            var before = await WhatIsStored();

            var answer = await WhenAsked(Alex, Rename(9, "Squad", "Squads", "Task", "Tasks"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "renameLevel"), Does.StartWith("NOT_FOUND: ").And.Contain("rename one of the levels").And.Not.Contain("api/latest"), "WHAT: wrong answer to a rename of no level. WHY: the sentence of today, without the REST address. HOW: answer the reason and that sentence.");
                Assert.That(await WhatIsStored(), Is.EqualTo(before));
            }
        }

        // --- Removing ---

        [TestCase(false)]
        [TestCase(true)]
        public async Task The_empty_top_level_is_removed_also_without_Premium(bool threeLevels)
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            if (threeLevels)
            {
                await GivenALevelOnTopNamedPrograms();
            }

            hasPremium = false;
            var held = await LevelsOverRest();

            var answer = await WhenAsked(Alex, Remove(threeLevels ? 3 : 2));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "removeLevel"), Is.EqualTo("none"), "WHAT: the empty top level was not removed. WHY: removing needs no Premium. HOW: ask for none.");
                Assert.That(await LevelsOverRest(), Is.EqualTo(held.Take(held.Count - 1)), "WHAT: not exactly the top level is gone. WHY: only the top one is removed. HOW: remove that one.");
            }
        }

        [TestCase(false, 1, 0, "NOT_ACCEPTED: The level where the work is done cannot be removed.")]
        [TestCase(true, 2, 0, "NOT_FOUND: Level 2 has a level above it. Only the top level can be removed, once it holds no unit.")]
        [TestCase(false, 9, 0, "NOT_FOUND: There is no level above Teams to remove.")]
        [TestCase(false, 2, 2, "LEVEL_HOLDS_UNITS: Delete the 1 Portfolios first to remove this level.")]
        [TestCase(true, 3, 3, "LEVEL_HOLDS_UNITS: Delete the 1 Programs first to remove this level.")]
        public async Task A_level_that_may_not_be_removed_stays(bool threeLevels, int asked, int unitOnLevel, string expected)
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            if (threeLevels)
            {
                await GivenALevelOnTopNamedPrograms();
            }

            if (unitOnLevel > 0)
            {
                await GivenAUnit(unitOnLevel, 1);
            }

            var before = await WhatIsStored();

            var answer = await WhenAsked(Alex, Remove(asked));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "removeLevel"), Is.EqualTo(expected), "WHAT: wrong answer to a removal. WHY: only the empty top level goes, never the leaf level, and each refusal keeps today's sentence. HOW: answer the reason REST's code stands for.");
                Assert.That(await WhatIsStored(), Is.EqualTo(before), "WHAT: a refused removal changed the levels. WHY: a refusal stores nothing. HOW: refuse before writing.");
            }
        }

        [Test]
        public async Task A_change_overtaken_by_another_is_refused_and_nothing_is_stored([ValueSource(nameof(EveryChangeToTheLevels))] string change)
        {
            await GivenTheOrganisationIsSetUp(premium: true);
            var before = await WhatIsStored();
            someoneElseWrites = true;

            var answer = await WhenAsked(Alex, Change(change));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, change), Is.EqualTo($"NOT_ACCEPTED: {(change == "renameLevel" ? RenameChangedMeanwhile : ChangedMeanwhile)}"), "WHAT: a change that lost to another was not refused with today's sentence. WHY: the admin decided on levels that are gone. HOW: answer the service's outcome.");
                Assert.That(await WhatIsStored(), Is.EqualTo(before));
            }
        }

        // --- The upgrade notes ---

        [Test]
        public async Task A_System_Admin_dismisses_one_type_line_and_the_others_stay()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            var connection = await GivenTheUpgradeLeftNotes();
            var shown = await NotesOverRest();

            var answer = await WhenAsked(Alex, Dismiss(connection, "epic"));
            var after = NoteLines(Data(await WhenAsked(Alex, UpgradeNotes), "upgradeNotes"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "dismissUpgradeNote"), Is.EqualTo("none"));
                Assert.That(after, Is.EqualTo(shown.Where(line => line != $"both {connection}|Jira prod|Epic")), "WHAT: not exactly the dismissed line is gone. WHY: a dismissed note does not come back. HOW: store the dismissal of that connection and type.");
            }
        }

        [Test]
        public async Task A_note_that_is_not_there_cannot_be_dismissed_and_nothing_is_stored()
        {
            await GivenTheOrganisationIsSetUp(premium: false);
            var connection = await GivenTheUpgradeLeftNotes();

            var answer = await WhenAsked(Alex, Dismiss(connection, "Story"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, "dismissUpgradeNote"), Is.EqualTo($"NOT_FOUND: {NoSuchNote}"), "WHAT: wrong answer to a dismissal of no line. WHY: the type is on one level only. HOW: answer the service's outcome.");
                Assert.That(Read(context => context.Set<UpgradeNoteDismissalRecord>().Count()), Is.Zero);
            }
        }

        // --- The replaced REST addresses ---

        [TestCase("get", "/api/v1/Levels")]
        [TestCase("post", "/api/v1/Levels")]
        [TestCase("get", "/api/v1/Levels/mapped-on")]
        [TestCase("delete", "/api/v1/Levels/{level}")]
        [TestCase("put", "/api/v1/Levels/{level}/names")]
        [TestCase("get", "/api/v1/Levels/upgrade-notes")]
        [TestCase("post", "/api/v1/Levels/upgrade-notes/dismissals")]
        public void The_published_API_marks_a_replaced_address_deprecated(string method, string path)
        {
            var operation = PublishedApi()["paths"]?[path]?[method];

            Assert.That(operation, Is.Not.Null, $"WHAT: {method} {path} is not published. WHY: the address must answer as before. HOW: keep it.");
            Assert.That(operation!["deprecated"]?.GetValue<bool>(), Is.True, $"WHAT: {method} {path} is not marked deprecated. WHY: script writers must learn it is going. HOW: mark the action and publish the document again.");
        }

        // --- Given ---

        private async Task GivenNothingIsBuiltYet()
        {
            someoneElseWrites = false;
            var licence = new Mock<ILicenseService>();
            licence.Setup(asked => asked.CanUsePremiumFeatures()).Returns(() => hasPremium);
            hasPremium = true;

            await GivenAccessRulesAreOn(services =>
            {
                services.AddOrganisationSetup();
                services.AddOptionalFeatureAndTerminologySeeding();
                services.AddOrganisationStructure();
                services.AddWorkItems();
                services.AddScoped<OrganisationStructureStore>();
                services.AddScoped<IOrganisationStructureStore>(provider => new AnotherWriterFirst(provider.GetRequiredService<OrganisationStructureStore>(), () => someoneElseWrites));
                services.AddSingleton(licence.Object);
            });
        }

        private async Task GivenTheStartUpStepHasRun()
        {
            using var scope = TheHarness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenTheOrganisationIsSetUp(bool premium)
        {
            await GivenNothingIsBuiltYet();
            await GivenTheStartUpStepHasRun();
            hasPremium = premium;
        }

        private async Task GivenALevelOnTopNamedPrograms()
        {
            using var scope = TheHarness.NewScope();
            var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Change", "Changes"));
            Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), "Setting up the scenario: the third level was not added.");
        }

        private async Task<int> GivenAConnectionMapping(string name, string[] levelOne, string[] levelTwo)
        {
            var connection = new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.Jira };
            await Seed(context => context.Add(connection));

            using var scope = TheHarness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(connection.Id, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = levelOne, [LevelId.Portfolio] = levelTwo }),
                CancellationToken.None);
            return connection.Id;
        }

        private async Task<int> GivenTheUpgradeLeftNotes(bool unitsReadingNoTypes = true)
        {
            if (unitsReadingNoTypes)
            {
                await GivenAUnit(1, 1);
                await GivenAUnit(2, 1);
                await Seed(context =>
                {
                    context.Teams.Single().NeedsItemTypes = true;
                    context.Portfolios.Single().NeedsItemTypes = true;
                });
            }

            await Seed(context => context.Set<ItemMovedAtUpgradeRecord>().AddRange(AMovedItem("July"), AMovedItem("August")));
            return await GivenAConnectionMapping("Jira prod", levelOne: ["Bug", "Epic", "Story"], levelTwo: ["Epic", "Bug"]);
        }

        private static ItemMovedAtUpgradeRecord AMovedItem(string delivery)
            => new() { ItemId = 7, ItemReferenceId = "FTR-1", ItemName = "Pay by card", LostByUnitId = 4, LostByName = "Loser", HolderUnitId = 3, HolderName = "Holder", LeftDeliveryName = delivery };

        // --- When ---

        private static string Add(string unitSingular, string unitPlural, string itemSingular, string itemPlural)
            => $"mutation M {{ addLevel(unitSingular: \"{unitSingular}\", unitPlural: \"{unitPlural}\", itemSingular: \"{itemSingular}\", itemPlural: \"{itemPlural}\") {Refusal} }}";

        private static string Rename(int level, string unitSingular, string unitPlural, string itemSingular, string itemPlural)
            => $"mutation M {{ renameLevel(level: {level}, unitSingular: \"{unitSingular}\", unitPlural: \"{unitPlural}\", itemSingular: \"{itemSingular}\", itemPlural: \"{itemPlural}\") {Refusal} }}";

        private static string Remove(int level) => $"mutation M {{ removeLevel(level: {level}) {Refusal} }}";

        private static string Dismiss(int connectionId, string type)
            => $"mutation M {{ dismissUpgradeNote(connectionId: {connectionId}, type: \"{type}\") {Refusal} }}";

        private static string Change(string change) => change switch
        {
            "addLevel" => AddPrograms,
            "renameLevel" => RenameToSquads,
            _ => Remove(2),
        };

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
            return refusal is null ? "none" : $"{refusal["reason"]!.GetValue<string>()}: {refusal["message"]!.GetValue<string>()}";
        }

        private static JsonArray Errors(string answer) => JsonNode.Parse(answer)?["errors"]?.AsArray() ?? [];

        private static string CodeIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>() ?? "no code";

        private static List<string> LevelLines(JsonArray levels)
            => [.. levels.Select(level => string.Join('|', LevelMembers.Select(member => level![member]!.ToString())))];

        private static string MappedLine(int level, IEnumerable<string> connections) => $"{level}: {string.Join(", ", connections)}";

        private static List<string> NoteLines(JsonNode notes)
        {
            static string Line(JsonNode note, params string[] members)
                => string.Join('|', members.Select(member => note[member] is JsonArray many ? string.Join(',', many.Select(one => one!.ToString())) : note[member]?.ToString()));

            return
            [
                .. notes["needsItemTypes"]!.AsArray().Select(note => $"needs {Line(note!, "level", "unitId", "unitName", "connectionName")}"),
                .. notes["typesOnBothLevels"]!.AsArray().Select(note => $"both {Line(note!, "connectionId", "connectionName", "type")}"),
                .. notes["movedItems"]!.AsArray().Select(note => $"moved {Line(note!, "referenceId", "itemName", "lostByName", "holderName", "leftDeliveries")}"),
            ];
        }

        private static LevelsController OverRest(IServiceProvider services)
            => new(
                services.GetRequiredService<IOrganisationStructureQuery>(),
                services.GetRequiredService<ILevelAdministration>(),
                services.GetRequiredService<IUpgradeNoteDismissal>(),
                Mock.Of<IUnitSettings>());

        private async Task<List<string>> LevelsOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = await OverRest(scope.ServiceProvider).GetLevels(CancellationToken.None);
            var levels = (IEnumerable<LevelDto>)((OkObjectResult)answered.Result!).Value!;
            return [.. levels.Select(level => $"{level.Level}|{level.Ordinal}|{level.UnitSingular}|{level.UnitPlural}|{level.ItemSingular}|{level.ItemPlural}|{level.UnitCount}")];
        }

        private async Task<List<string>> MappedOnOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = await OverRest(scope.ServiceProvider).GetLevelsMappedOn(CancellationToken.None);
            var levels = (IEnumerable<LevelMappedOnDto>)((OkObjectResult)answered.Result!).Value!;
            return [.. levels.Select(level => MappedLine(level.Level, level.MappedOn))];
        }

        private async Task<List<string>> NotesOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = await OverRest(scope.ServiceProvider).GetUpgradeNotes(CancellationToken.None);
            var notes = (UpgradeNotesDto)((OkObjectResult)answered.Result!).Value!;
            return
            [
                .. notes.NeedsItemTypes.Select(note => $"needs {note.Level}|{note.UnitId}|{note.UnitName}|{note.ConnectionName}"),
                .. notes.TypesOnBothLevels.Select(note => $"both {note.ConnectionId}|{note.ConnectionName}|{note.Type}"),
                .. notes.MovedItems.Select(note => $"moved {note.ReferenceId}|{note.ItemName}|{note.LostByName}|{note.HolderName}|{string.Join(',', note.LeftDeliveries)}"),
            ];
        }

        /// <summary>The levels, the words they are written into, and the dismissals.</summary>
        private async Task<List<string>> WhatIsStored()
            => [.. await LevelsOverRest(),
                .. Read(context => context.Set<TerminologyEntry>().OrderBy(word => word.Key).Select(word => $"{word.Key}={word.Value}").ToList()),
                .. Read(context => context.Set<UpgradeNoteDismissalRecord>().Select(dismissed => $"dismissed {dismissed.ConnectionId} {dismissed.Type}").ToList())];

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

        /// <summary>The structure store as it is, except that a save can be lost to somebody who wrote first.</summary>
        private sealed class AnotherWriterFirst(IOrganisationStructureStore store, Func<bool> wroteFirst) : IOrganisationStructureStore
        {
            public Task<OrganisationStructure?> Load(CancellationToken cancellationToken) => store.Load(cancellationToken);

            public Task Save(OrganisationStructure structure, CancellationToken cancellationToken) => store.Save(structure, cancellationToken);

            public Task<StructureForChange?> LoadForChange(CancellationToken cancellationToken) => store.LoadForChange(cancellationToken);

            public Task<bool> SaveIfUnchanged(StructureForChange change, CancellationToken cancellationToken)
                => wroteFirst() ? Task.FromResult(false) : store.SaveIfUnchanged(change, cancellationToken);
        }
    }
}
