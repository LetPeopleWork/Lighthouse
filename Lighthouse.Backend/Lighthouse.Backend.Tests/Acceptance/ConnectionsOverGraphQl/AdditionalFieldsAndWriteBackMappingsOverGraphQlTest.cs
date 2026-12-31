using System.Data.Common;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using WhenSomeoneElseSaves = Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl.CreatingCheckingAndEditingConnectionsOverGraphQlTest.WhenSomeoneElseSaves;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// A System Admin edits the additional fields and the write-back mappings of a connection over GraphQL. A mapping names its
    /// level by number: 1 is the leaf level, 2 the one above. Only the tracker's answers and the licence are made up.
    /// </summary>
    [TestFixture]
    public class AdditionalFieldsAndWriteBackMappingsOverGraphQlTest : ConnectionsWithAStandInTracker
    {
        private const int Payments = 7;

        private const int Bare = 8;

        private const int LeafLevel = 1;

        private const int UpperLevel = 2;

        private const int StoryPoints = 601;

        private const int CausedBy = 602;

        private const int TheTrackersOwn = 603;

        private const int FixVersion = 604;

        private const int AgeOnLeafUnits = 701;

        private const int ForecastOnUpperUnits = 702;

        private const string StoredSecret = "made-up-secret-of-payments";

        private const string FieldQuestion = "id displayName reference isPredefined";

        private const string MappingQuestion = "id level valueSource additionalFieldId targetValueType dateFormat";

        private const string SaveFields =
            $"mutation SaveAdditionalFields($connectionId: Int!, $edit: AdditionalFieldsEdit!) {{ saveAdditionalFields(connectionId: $connectionId, edit: $edit) {{ fields {{ {FieldQuestion} }} version refusal {{ reason message }} }} }}";

        private const string SaveMappings =
            $"mutation SaveWriteBackMappings($connectionId: Int!, $level: Int!, $edit: WriteBackMappingsEdit!) {{ saveWriteBackMappings(connectionId: $connectionId, level: $level, edit: $edit) {{ mappings {{ {MappingQuestion} }} version refusal {{ reason message }} }} }}";

        private static readonly string[] StoredFieldsOfPayments =
        [
            "601 Story Points=customfield_1",
            "602 Caused by=customfield_2",
            "603 The tracker's own=own (the tracker's)",
            "604 Fix Version=customfield_4",
        ];

        private const string StoredAge = "701 level 1 WORK_ITEM_AGE_CYCLE_TIME -> 601 DATE";

        private const string StoredForecast = "702 level 2 FORECAST_PERCENTILE85 -> 602 FORMATTED_TEXT yyyy-MM-dd";

        private static readonly string[] StoredMappingsOfPayments = [StoredAge, StoredForecast];

        public enum WhatIsSaved
        {
            Fields,
            Mappings,
        }

        public enum WhyNothingIsStored
        {
            AFieldBeyondThePlan,
            AFieldInUseIsRemoved,
            TheTrackerDoesNotKnowAField,
            AMappingBeyondThePlan,
            AMappingOntoTheTrackersOwnField,
        }

        private readonly UnitsAskedToRefresh refreshes = new();

        private readonly CountedCommands commands = new();

        private bool premium = true;

        [SetUp]
        public async Task GivenAConnectionWithFieldsAndMappingsOnBothLevels()
        {
            premium = true;
            refreshes.Seen.Clear();
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
            await GivenConnectionsCanBeChanged(services =>
            {
                services.AddSingleton(licence.Object);
                services.AddSingleton<IDomainEventHandler<ConnectionFetchShapeChanged>>(refreshes);
                services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(commands));
            });

            var payments = AConnection(Payments, "Payments", WorkTrackingSystems.Jira, "jira.cloud",
                Plain("Jira Url", "https://payments.atlassian.net"), Secret("Api Token", Sealed(StoredSecret)));
            payments.AdditionalFieldDefinitions.AddRange(
            [
                AField(StoryPoints, "Story Points", "customfield_1"),
                AField(CausedBy, "Caused by", "customfield_2"),
                AField(TheTrackersOwn, "The tracker's own", "own", isPredefined: true),
                AField(FixVersion, "Fix Version", "customfield_4"),
            ]);
            payments.WriteBackMappingDefinitions.AddRange(
            [
                new WriteBackMappingDefinition { Id = AgeOnLeafUnits, AppliesTo = WriteBackAppliesTo.Team, ValueSource = WriteBackValueSource.WorkItemAgeCycleTime, AdditionalFieldDefinitionId = StoryPoints },
                new WriteBackMappingDefinition { Id = ForecastOnUpperUnits, AppliesTo = WriteBackAppliesTo.Portfolio, ValueSource = WriteBackValueSource.ForecastPercentile85, AdditionalFieldDefinitionId = CausedBy, TargetValueType = WriteBackTargetValueType.FormattedText, DateFormat = "yyyy-MM-dd" },
            ]);
            await GivenConnections(payments, AConnection(Bare, "Billing", WorkTrackingSystems.Jira, "jira.cloud"));
        }

        // --- Reading ---

        [Test]
        public async Task The_fields_and_mappings_are_the_stored_ones_in_the_list_in_one_connection_and_over_REST()
        {
            var listed = await WhenAsked(Alex, $"query Connections {{ connections {{ id version additionalFields {{ {FieldQuestion} }} writeBackMappings {{ {MappingQuestion} }} }} }}");
            var one = await WhenAsked(Alex, $"query Connection($id: Int!) {{ connection(id: $id) {{ id version additionalFields {{ {FieldQuestion} }} writeBackMappings {{ {MappingQuestion} }} }} }}", new Dictionary<string, object?> { ["id"] = Payments });

            var (restFields, restMappings) = await WhatRestReads(Payments);
            var inTheList = JsonNode.Parse(listed)?["data"]?["connections"]?.AsArray();
            var payments = inTheList?.FirstOrDefault(each => each!["id"]!.GetValue<int>() == Payments);
            var bare = inTheList?.FirstOrDefault(each => each!["id"]!.GetValue<int>() == Bare);
            var alone = JsonNode.Parse(one)?["data"]?["connection"];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(FieldsIn(payments?["additionalFields"], listed), Is.EqualTo(StoredFieldsOfPayments), "WHAT: the list does not hold the stored fields. WHY: the mapping tab is built from it. HOW: add additionalFields to Connection.");
            Assert.That(MappingsIn(payments?["writeBackMappings"], listed), Is.EqualTo(StoredMappingsOfPayments), "WHAT: the list does not hold the stored mappings with their level by number. WHY: each level lists its own. HOW: add writeBackMappings to Connection, 1 for the leaf level and 2 for the one above.");
            Assert.That(FieldsIn(bare?["additionalFields"], listed), Is.Empty, "WHAT: a connection without fields was given some. WHY: each connection has its own. HOW: answer the fields of that connection.");
            Assert.That(MappingsIn(bare?["writeBackMappings"], listed), Is.Empty, "WHAT: a connection without mappings was given some. WHY: each connection has its own. HOW: answer the mappings of that connection.");
            Assert.That(FieldsIn(alone?["additionalFields"], one), Is.EqualTo(StoredFieldsOfPayments), "WHAT: one connection answers other fields. WHY: it is the same connection. HOW: answer both from the same field.");
            Assert.That(MappingsIn(alone?["writeBackMappings"], one), Is.EqualTo(StoredMappingsOfPayments), "WHAT: one connection answers other mappings. WHY: it is the same connection. HOW: answer both from the same field.");
            Assert.That(restFields, Is.EqualTo(StoredFieldsOfPayments), "WHAT: REST answers other fields than the written-out ones. WHY: both ways must give the same. HOW: keep the REST answer as it was.");
            Assert.That(restMappings, Is.EqualTo(StoredMappingsOfPayments), "WHAT: REST answers other mappings than the written-out ones. WHY: both ways must give the same. HOW: keep the REST answer as it was.");
            Assert.That(alone?["version"]?.GetValue<string>(), Is.EqualTo(VersionOfPayments()), "WHAT: the read gives another version than the stored one. WHY: the next save would be refused. HOW: answer the connection's version.");
        }

        [Test]
        public async Task The_list_reads_the_fields_and_mappings_of_30_connections_with_as_many_database_commands_as_of_3()
        {
            const string Question = "query Connections { connections { id additionalFields { id } writeBackMappings { id } } }";
            await GivenConnectionsWithFieldsAndMappings(from: 101, count: 1);
            await WhenAsked(Alex, Question);
            commands.Count = 0;
            var few = await WhenAsked(Alex, Question);
            var commandsForFew = commands.Count;
            await GivenConnectionsWithFieldsAndMappings(from: 102, count: 27);
            commands.Count = 0;

            var many = await WhenAsked(Alex, Question);

            var commandsForMany = commands.Count;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(FieldsAndMappingsCounted(few), Is.EqualTo("3 connections, 6 fields, 3 mappings"), "WHAT: the list of 3 is wrong. WHY: the cost counts only for a right answer. HOW: answer each connection with its fields and mappings.");
            Assert.That(FieldsAndMappingsCounted(many), Is.EqualTo("30 connections, 60 fields, 30 mappings"), "WHAT: the list of 30 is wrong. WHY: the cost counts only for a right answer. HOW: answer each connection with its fields and mappings.");
            Assert.That(commandsForFew, Is.GreaterThan(0), "WHAT: no database command was counted. WHY: a count that sees nothing proves no cost. HOW: read through the database context whose commands are counted.");
            Assert.That(commandsForMany, Is.EqualTo(commandsForFew), $"WHAT: 30 connections took {commandsForMany} commands and 3 took {commandsForFew}. WHY: a command per connection makes the page slow. HOW: load fields and mappings once per request.");
        }

        // --- Rights ---

        [TestCase(WhatIsSaved.Fields, false)]
        [TestCase(WhatIsSaved.Fields, true)]
        [TestCase(WhatIsSaved.Mappings, false)]
        [TestCase(WhatIsSaved.Mappings, true)]
        public async Task A_caller_without_the_right_of_a_System_Admin_is_refused_alike_for_a_stored_and_a_missing_connection(WhatIsSaved what, bool isAdminOfAUnit)
        {
            var unit = await GivenAUnitOn(Payments, LeafLevel, 11);
            await (isAdminOfAUnit ? GivenInesMayChange(unit) : GivenInesMayRead(unit));
            var version = VersionOfPayments();

            var stored = await WhenItIsSaved(what, Ines, Payments, version);
            var missing = await WhenItIsSaved(what, Ines, NotStored, version);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((RefusalIn(stored), RefusalIn(missing)), Is.EqualTo(("not-allowed", "not-allowed")), "WHAT: the two were not refused in the same way. WHY: nobody else may find out which connections exist. HOW: ask for the right before looking for the connection.");
            Assert.That(TheTracker.Questions, Is.Empty, "WHAT: the tracker was asked for someone who is not allowed to. WHY: nothing may leave the server for them. HOW: ask for the right first.");
            ThenNothingWasStored(version);
        }

        [TestCase(WhatIsSaved.Fields)]
        [TestCase(WhatIsSaved.Mappings)]
        public async Task A_save_on_a_connection_that_does_not_exist_is_answered_as_not_found(WhatIsSaved what)
        {
            var version = VersionOfPayments();

            var answer = await WhenItIsSaved(what, Alex, NotStored, version);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusalIn(answer), Is.EqualTo("not-found"), "WHAT: the answer does not say that the connection is missing. WHY: someone may have deleted it while the page was open. HOW: answer not-found, as a read does.");
            Assert.That(TheTracker.Questions, Is.Empty, "WHAT: a tracker was asked about a connection that is gone. WHY: there is nothing to check. HOW: look for it first.");
            ThenNothingWasStored(version);
        }

        // --- Saving ---

        [Test]
        public async Task Saved_fields_are_answered_with_a_new_version_that_the_next_save_is_accepted_with_and_no_secret_leaves()
        {
            var version = VersionOfPayments();
            var linesBefore = EverythingLogged.Count;

            var answer = await WhenTheFieldsAreSaved(Alex, Payments, version, startUpdates: false,
                Field(StoryPoints, "Estimate", "customfield_1"), Field(CausedBy, "Caused by", "customfield_2"), Field(null, "Severity", "customfield_5"));

            var saved = JsonNode.Parse(answer)?["data"]?["saveAdditionalFields"];
            var severity = FieldsStored().FirstOrDefault(line => line.Contains(" Severity=", StringComparison.Ordinal));
            var expected = new[] { "601 Estimate=customfield_1", "602 Caused by=customfield_2", "603 The tracker's own=own (the tracker's)", severity ?? "Severity was not added" };
            var newVersion = saved?["version"]?.GetValue<string>();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(FieldsStored(), Is.EqualTo(expected), $"WHAT: the fields are not stored as sent; the answer was {answer}. WHY: a save is the whole list, where a field without id is new. HOW: keep the id of a sent one and add the others.");
                Assert.That(severity, Does.Not.StartWith("-").And.Not.StartWith("0 "), "WHAT: the new field has no id of its own. WHY: a mapping must be able to name it. HOW: let the database give it one.");
                Assert.That(FieldsIn(saved?["fields"], answer), Is.EqualTo(expected), "WHAT: the answer is not what is stored. WHY: the page shows the answer. HOW: answer the fields after the save.");
                Assert.That(newVersion, Is.EqualTo(VersionOfPayments()).And.Not.EqualTo(version), "WHAT: the answer does not name the new version. WHY: the next save must name it. HOW: answer the stored version.");
                Assert.That(TheTracker.Questions, Has.One.Contains($"Api Token={StoredSecret}").And.Contains("Severity"), "WHAT: the tracker was not asked about the new list with the stored secret. WHY: it must know the fields. HOW: check before storing.");
                Assert.That(answer, Does.Not.Contain(StoredSecret).And.Not.Contains(Sealed(StoredSecret)), "WHAT: the secret is in the answer. WHY: a secret never leaves the server. HOW: answer fields and version only.");
                Assert.That(EverythingLogged, Has.Count.GreaterThan(linesBefore), "WHAT: the save logged nothing. WHY: a log that holds nothing cannot show that the secret is left out. HOW: keep the lines of every level.");
                Assert.That(EverythingLogged, Has.None.Contains(StoredSecret).And.None.Contains(Sealed(StoredSecret)), "WHAT: the secret was logged. WHY: logs are read by more people than may read secrets. HOW: log no options.");
            }

            var again = await WhenTheFieldsAreSaved(Alex, Payments, newVersion ?? version, startUpdates: false,
                Field(StoryPoints, "Estimate", "customfield_1"), Field(CausedBy, "Caused by", "customfield_2"));
            Assert.That(FieldsStored(), Is.EqualTo(expected.Take(3)), $"WHAT: a save with the answered version was not stored; the answer was {again}. WHY: the admin's own save must not count as someone else's. HOW: answer the version that was stored.");
        }

        [TestCase(true, "leaf 11, upper 21")]
        [TestCase(false, "")]
        public async Task The_units_of_the_connection_are_refreshed_after_a_saved_field_exactly_when_the_save_says_so(bool startUpdates, string refreshed)
        {
            await GivenAUnitOn(Payments, LeafLevel, 11);
            await GivenAUnitOn(Payments, UpperLevel, 21);

            var answer = await WhenTheFieldsAreSaved(Alex, Payments, VersionOfPayments(), startUpdates,
                [.. FieldsOfPayments(), Field(null, "Severity", "customfield_5")]);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(FieldsStored(), Has.Some.Contains(" Severity="), $"WHAT: the field was not added; the answer was {answer}. WHY: nothing stands against it. HOW: store the fields.");
            Assert.That(refreshes.Asked, Is.EqualTo(refreshed), "WHAT: the wrong units were told to refresh. WHY: the admin decides whether to update now. HOW: hand startUpdates to the save.");
        }

        [Test]
        public async Task Saving_each_level_in_turn_changes_only_its_own_mappings_and_answers_a_version_that_the_next_save_takes()
        {
            var version = VersionOfPayments();

            var leaf = await WhenTheMappingsAreSaved(Alex, Payments, LeafLevel, version,
                Mapping(AgeOnLeafUnits, "SLE_RISK", StoryPoints), Mapping(null, "FEATURE_SIZE", FixVersion));

            var added = MappingsStored().FirstOrDefault(line => line.Contains("FEATURE_SIZE", StringComparison.Ordinal)) ?? "the new mapping was not added";
            var afterTheLeafSave = new[] { "701 level 1 SLE_RISK -> 601 DATE", StoredForecast, added };
            var leafVersion = JsonNode.Parse(leaf)?["data"]?["saveWriteBackMappings"]?["version"]?.GetValue<string>();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(MappingsStored(), Is.EquivalentTo(afterTheLeafSave), $"WHAT: a save of level 1 did not change exactly the leaf level's mappings; the answer was {leaf}. WHY: the other level's stay. HOW: take level 1 as the leaf level.");
                Assert.That(added, Does.Match(@"^[1-9]\d* level 1 FEATURE_SIZE -> 604 DATE$"), "WHAT: the new mapping has no id or is on the wrong level. WHY: a mapping without id is new. HOW: add it on the named level.");
                Assert.That(MappingsIn(JsonNode.Parse(leaf)?["data"]?["saveWriteBackMappings"]?["mappings"], leaf), Is.EquivalentTo(afterTheLeafSave), "WHAT: the answer is not what is stored. WHY: the page shows the answer. HOW: answer all mappings after the save.");
                Assert.That(leafVersion, Is.EqualTo(VersionOfPayments()).And.Not.EqualTo(version), "WHAT: the answer does not name the new version. WHY: the next save must name it. HOW: answer the stored version.");
            }

            var upper = await WhenTheMappingsAreSaved(Alex, Payments, UpperLevel, leafVersion ?? version,
                Mapping(ForecastOnUpperUnits, "FORECAST_PERCENTILE70", CausedBy, "FORMATTED_TEXT", "dd.MM.yyyy"));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(MappingsStored(), Is.EquivalentTo(new[] { afterTheLeafSave[0], "702 level 2 FORECAST_PERCENTILE70 -> 602 FORMATTED_TEXT dd.MM.yyyy", added }),
                $"WHAT: a save of level 2 did not change exactly the upper level's mappings; the answer was {upper}. WHY: the leaf level's stay. HOW: take level 2 as the level above and accept the answered version.");
            Assert.That(refreshes.Asked, Is.Empty, "WHAT: units were refreshed for a mapping. WHY: no tracker reads mappings. HOW: start no update.");
        }

        [TestCase(0)]
        [TestCase(3)]
        public async Task A_level_that_takes_no_write_back_is_an_invalid_request_and_nothing_is_stored(int level)
        {
            var version = VersionOfPayments();

            var answer = await WhenTheMappingsAreSaved(Alex, Payments, level, version, Mapping(null, "FEATURE_SIZE", FixVersion));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusalIn(answer), Is.EqualTo("invalid-request"), "WHAT: the level was not refused as an invalid request. WHY: only levels 1 and 2 are written back, and another number must not be stored as one of them. HOW: refuse it before saving.");
            ThenNothingWasStored(version);
        }

        // --- Refusals ---

        [TestCase(WhyNothingIsStored.AFieldBeyondThePlan, "NOT_PREMIUM", null)]
        [TestCase(WhyNothingIsStored.AFieldInUseIsRemoved, "FIELD_IN_USE", "\"Story Points\" cannot be removed. A write-back mapping writes to it. Nothing was saved.")]
        [TestCase(WhyNothingIsStored.TheTrackerDoesNotKnowAField, "NOT_ACCEPTED", "Jira does not know the field Severity.")]
        [TestCase(WhyNothingIsStored.AMappingBeyondThePlan, "NOT_PREMIUM", null)]
        [TestCase(WhyNothingIsStored.AMappingOntoTheTrackersOwnField, "NOT_ACCEPTED", "The field 'The tracker's own' is supplied by the work tracking system, so nothing can be written into it.")]
        public async Task A_refused_save_says_why_and_stores_nothing(WhyNothingIsStored why, string reason, string? sentence)
        {
            await GivenAUnitOn(Payments, LeafLevel, 11);
            var version = VersionOfPayments();

            var answer = await WhenARefusedSaveIsSent(why, version);

            var payload = JsonNode.Parse(answer)?["data"]?.AsObject().Single().Value;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(payload?["refusal"]?["reason"]?.GetValue<string>(), Is.EqualTo(reason), $"WHAT: the save was not refused for this reason; the answer was {answer}. WHY: the page shows what to do by it. HOW: answer the reason in the payload.");
            if (sentence is not null)
            {
                Assert.That(payload?["refusal"]?["message"]?.GetValue<string>(), Is.EqualTo(sentence), "WHAT: the refusal does not carry today's sentence. WHY: it names the field to change. HOW: hand the sentence on as it is.");
            }

            Assert.That((payload?["fields"], payload?["mappings"], payload?["version"]), Is.EqualTo(((JsonNode?)null, (JsonNode?)null, (JsonNode?)null)), "WHAT: a refused save also answers a stored list. WHY: the page would take it as saved. HOW: answer the refusal alone.");
            ThenNothingWasStored(version);
        }

        [TestCase(WhatIsSaved.Fields, WhenSomeoneElseSaves.BeforeTheSaveArrives)]
        [TestCase(WhatIsSaved.Fields, WhenSomeoneElseSaves.WhileTheSaveIsStored)]
        [TestCase(WhatIsSaved.Mappings, WhenSomeoneElseSaves.BeforeTheSaveArrives)]
        [TestCase(WhatIsSaved.Mappings, WhenSomeoneElseSaves.WhileTheSaveIsStored)]
        public async Task A_save_on_a_connection_changed_meanwhile_is_refused_and_the_other_persons_change_stays(WhatIsSaved what, WhenSomeoneElseSaves when)
        {
            await GivenAUnitOn(Payments, LeafLevel, 11);
            var version = VersionOfPayments();
            if (when == WhenSomeoneElseSaves.BeforeTheSaveArrives)
            {
                await AnotherAdmin.SavesNow(TheHarness);
            }
            else
            {
                SomeoneElse.SavesDuringTheNextSave();
            }

            var answer = await WhenItIsSaved(what, Alex, Payments, version);

            var payload = JsonNode.Parse(answer)?["data"]?.AsObject().Single().Value;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(payload?["refusal"]?["reason"]?.GetValue<string>(), Is.EqualTo("CHANGED_MEANWHILE"), $"WHAT: the save was not refused as outdated; the answer was {answer}. WHY: it would undo the other person's change. HOW: compare the version, also when the change lands while the save is stored.");
            Assert.That(WhatIsStored()[0], Does.StartWith($"7 {AnotherAdmin.NameTheyGave} "), "WHAT: the other person's change is gone. WHY: a refused save writes nothing. HOW: store nothing of an outdated save.");
            Assert.That(FieldsStored(), Is.EqualTo(StoredFieldsOfPayments), "WHAT: the fields changed. WHY: the save was refused. HOW: store nothing.");
            Assert.That(MappingsStored(), Is.EquivalentTo(StoredMappingsOfPayments), "WHAT: the mappings changed. WHY: the save was refused. HOW: store nothing.");
            Assert.That(refreshes.Asked, Is.Empty, "WHAT: units were refreshed by a refused save. WHY: nothing was stored. HOW: refresh after a stored save only.");
        }

        // --- What the app sends ---

        private static Dictionary<string, object?> Field(int? id, string name, string reference)
        {
            var field = new Dictionary<string, object?> { ["displayName"] = name, ["reference"] = reference };
            if (id is not null)
            {
                field["id"] = id;
            }

            return field;
        }

        private static Dictionary<string, object?>[] FieldsOfPayments()
            =>
            [
                Field(StoryPoints, "Story Points", "customfield_1"),
                Field(CausedBy, "Caused by", "customfield_2"),
                Field(TheTrackersOwn, "The tracker's own", "own"),
                Field(FixVersion, "Fix Version", "customfield_4"),
            ];

        private static Dictionary<string, object?> Mapping(int? id, string valueSource, int fieldId, string targetValueType = "DATE", string? dateFormat = null)
        {
            var mapping = new Dictionary<string, object?> { ["valueSource"] = valueSource, ["additionalFieldId"] = fieldId, ["targetValueType"] = targetValueType, ["dateFormat"] = dateFormat };
            if (id is not null)
            {
                mapping["id"] = id;
            }

            return mapping;
        }

        private Task<string> WhenTheFieldsAreSaved(ClaimsPrincipal who, int connection, string version, bool startUpdates, params Dictionary<string, object?>[] fields)
            => WhenAsked(who, SaveFields, new Dictionary<string, object?>
            {
                ["connectionId"] = connection,
                ["edit"] = new Dictionary<string, object?> { ["version"] = version, ["fields"] = fields, ["startUpdates"] = startUpdates },
            });

        private Task<string> WhenTheMappingsAreSaved(ClaimsPrincipal who, int connection, int level, string version, params Dictionary<string, object?>[] mappings)
            => WhenAsked(who, SaveMappings, new Dictionary<string, object?>
            {
                ["connectionId"] = connection,
                ["level"] = level,
                ["edit"] = new Dictionary<string, object?> { ["version"] = version, ["mappings"] = mappings },
            });

        /// <summary>A save that would change something, were it accepted.</summary>
        private Task<string> WhenItIsSaved(WhatIsSaved what, ClaimsPrincipal who, int connection, string version)
            => what == WhatIsSaved.Fields
                ? WhenTheFieldsAreSaved(who, connection, version, startUpdates: true, [.. FieldsOfPayments(), Field(null, "Severity", "customfield_5")])
                : WhenTheMappingsAreSaved(who, connection, LeafLevel, version, Mapping(null, "FEATURE_SIZE", FixVersion));

        private Task<string> WhenARefusedSaveIsSent(WhyNothingIsStored why, string version)
        {
            switch (why)
            {
                case WhyNothingIsStored.AFieldBeyondThePlan:
                    premium = false;
                    return WhenItIsSaved(WhatIsSaved.Fields, Alex, Payments, version);
                case WhyNothingIsStored.AFieldInUseIsRemoved:
                    return WhenTheFieldsAreSaved(Alex, Payments, version, startUpdates: true, [.. FieldsOfPayments().Skip(1)]);
                case WhyNothingIsStored.TheTrackerDoesNotKnowAField:
                    TheTracker.Answers = _ => Task.FromResult(ConnectionValidationResult.Failure("field_not_found", "Jira does not know the field Severity."));
                    return WhenItIsSaved(WhatIsSaved.Fields, Alex, Payments, version);
                case WhyNothingIsStored.AMappingBeyondThePlan:
                    premium = false;
                    return WhenItIsSaved(WhatIsSaved.Mappings, Alex, Payments, version);
                default:
                    return WhenTheMappingsAreSaved(Alex, Payments, LeafLevel, version, Mapping(null, "FEATURE_SIZE", TheTrackersOwn));
            }
        }

        // --- What is stored and what is answered ---

        private void ThenNothingWasStored(string version)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(FieldsStored(), Is.EqualTo(StoredFieldsOfPayments), "WHAT: the stored fields changed. WHY: nothing may be stored. HOW: refuse before storing.");
            Assert.That(MappingsStored(), Is.EquivalentTo(StoredMappingsOfPayments), "WHAT: the stored mappings changed. WHY: nothing may be stored. HOW: refuse before storing.");
            Assert.That(VersionOfPayments(), Is.EqualTo(version), "WHAT: the version moved. WHY: an open page would be refused for no reason. HOW: store nothing.");
            Assert.That(refreshes.Asked, Is.Empty, "WHAT: units were refreshed. WHY: nothing was stored. HOW: refresh after a stored save only.");
        }

        private WorkTrackingSystemConnection PaymentsAsStored(IServiceScope scope)
            => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<WorkTrackingSystemConnection>().AsNoTracking()
                .Include(one => one.AdditionalFieldDefinitions)
                .Include(one => one.WriteBackMappingDefinitions)
                .Single(one => one.Id == Payments);

        private string[] FieldsStored()
        {
            using var scope = TheHarness.NewScope();
            return [.. PaymentsAsStored(scope).AdditionalFieldDefinitions.OrderBy(field => field.Id)
                .Select(field => FieldLine(field.Id, field.DisplayName, field.Reference, field.IsPredefined))];
        }

        private string[] MappingsStored()
        {
            using var scope = TheHarness.NewScope();
            return [.. PaymentsAsStored(scope).WriteBackMappingDefinitions.OrderBy(mapping => mapping.Id)
                .Select(mapping => MappingLine(mapping.Id, LevelOf(mapping.AppliesTo), SchemaName(mapping.ValueSource), mapping.AdditionalFieldDefinitionId, SchemaName(mapping.TargetValueType), mapping.DateFormat))];
        }

        private string VersionOfPayments()
        {
            using var scope = TheHarness.NewScope();
            return $"{PaymentsAsStored(scope).ConcurrencyToken}";
        }

        private async Task<(string[] Fields, string[] Mappings)> WhatRestReads(int connection)
        {
            using var scope = TheHarness.NewScope();
            var request = new ControllerContext { HttpContext = new DefaultHttpContext() };
            var fieldsController = ActivatorUtilities.CreateInstance<ConnectionAdditionalFieldsController>(scope.ServiceProvider);
            var mappingsController = ActivatorUtilities.CreateInstance<ConnectionWriteBackMappingsController>(scope.ServiceProvider);
            fieldsController.ControllerContext = request;
            mappingsController.ControllerContext = request;
            var fields = (ConnectionAdditionalFieldsDto)((OkObjectResult)(await fieldsController.Get(connection)).Result!).Value!;
            var mappings = (ConnectionWriteBackMappingsDto)((OkObjectResult)(await mappingsController.Get(connection)).Result!).Value!;
            return (
                [.. fields.Fields.OrderBy(field => field.Id).Select(field => FieldLine(field.Id, field.DisplayName, field.Reference, field.IsPredefined))],
                [.. mappings.Mappings.OrderBy(mapping => mapping.Id).Select(mapping => MappingLine(mapping.Id, LevelOf(mapping.AppliesTo), SchemaName(mapping.ValueSource), mapping.AdditionalFieldDefinitionId, SchemaName(mapping.TargetValueType), mapping.DateFormat))]);
        }

        private static string[] FieldsIn(JsonNode? fields, string answer)
            => fields is JsonArray listed
                ? [.. listed.OrderBy(field => field!["id"]!.GetValue<int>()).Select(field => FieldLine(field!["id"]!.GetValue<int>(), field["displayName"]!.GetValue<string>(), field["reference"]!.GetValue<string>(), field["isPredefined"]!.GetValue<bool>()))]
                : [answer];

        private static string[] MappingsIn(JsonNode? mappings, string answer)
            => mappings is JsonArray listed
                ? [.. listed.OrderBy(mapping => mapping!["id"]!.GetValue<int>()).Select(mapping => MappingLine(mapping!["id"]!.GetValue<int>(), mapping["level"]!.GetValue<int>(), mapping["valueSource"]!.GetValue<string>(), mapping["additionalFieldId"]?.GetValue<int>(), mapping["targetValueType"]!.GetValue<string>(), mapping["dateFormat"]?.GetValue<string>()))]
                : [answer];

        private static string FieldsAndMappingsCounted(string answer)
            => JsonNode.Parse(answer)?["data"]?["connections"] is JsonArray listed
                ? $"{listed.Count} connections, {listed.Sum(one => one!["additionalFields"]!.AsArray().Count)} fields, {listed.Sum(one => one!["writeBackMappings"]!.AsArray().Count)} mappings"
                : answer;

        private static string FieldLine(int id, string name, string reference, bool isPredefined)
            => $"{id} {name}={reference}{(isPredefined ? " (the tracker's)" : "")}";

        private static string MappingLine(int id, int level, string valueSource, int? fieldId, string targetValueType, string? dateFormat)
            => $"{id} level {level} {valueSource} -> {fieldId} {targetValueType}{(dateFormat is null ? "" : $" {dateFormat}")}";

        private static int LevelOf(WriteBackAppliesTo appliesTo) => appliesTo == WriteBackAppliesTo.Team ? LeafLevel : UpperLevel;

        private static string SchemaName(Enum member) => member.ToString() switch
        {
            nameof(WriteBackValueSource.WorkItemAgeCycleTime) => "WORK_ITEM_AGE_CYCLE_TIME",
            nameof(WriteBackValueSource.SleRisk) => "SLE_RISK",
            nameof(WriteBackValueSource.FeatureSize) => "FEATURE_SIZE",
            nameof(WriteBackValueSource.ForecastPercentile70) => "FORECAST_PERCENTILE70",
            nameof(WriteBackValueSource.ForecastPercentile85) => "FORECAST_PERCENTILE85",
            nameof(WriteBackTargetValueType.Date) => "DATE",
            nameof(WriteBackTargetValueType.FormattedText) => "FORMATTED_TEXT",
            var other => other,
        };

        // --- Behind the steps ---

        private static AdditionalFieldDefinition AField(int id, string name, string reference, bool isPredefined = false)
            => new() { Id = id, DisplayName = name, Reference = reference, IsPredefined = isPredefined };

        private async Task GivenConnectionsWithFieldsAndMappings(int from, int count)
        {
            await GivenConnections([.. Enumerable.Range(from, count).Select(id =>
            {
                var connection = AConnection(id, $"Checkout {id}", WorkTrackingSystems.Jira, "jira.cloud");
                var written = new AdditionalFieldDefinition { DisplayName = "Story Points", Reference = "customfield_1" };
                connection.AdditionalFieldDefinitions.AddRange([written, new AdditionalFieldDefinition { DisplayName = "Caused by", Reference = "customfield_2" }]);
                connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AppliesTo = WriteBackAppliesTo.Team, ValueSource = WriteBackValueSource.SleRisk, AdditionalFieldDefinition = written });
                return connection;
            })]);
        }

        private sealed class UnitsAskedToRefresh : IDomainEventHandler<ConnectionFetchShapeChanged>
        {
            public List<ConnectionFetchShapeChanged> Seen { get; } = [];

            public string Asked => string.Join("; ", Seen.Select(change => $"leaf {string.Join(" ", change.TeamIds.Order())}, upper {string.Join(" ", change.PortfolioIds.Order())}"));

            public Task HandleAsync(ConnectionFetchShapeChanged domainEvent, CancellationToken cancellationToken)
            {
                Seen.Add(domainEvent);
                return Task.CompletedTask;
            }
        }

        private sealed class CountedCommands : DbCommandInterceptor
        {
            private int count;

            public int Count
            {
                get => Volatile.Read(ref count);
                set => Volatile.Write(ref count, value);
            }

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                Interlocked.Increment(ref count);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref count);
                return ValueTask.FromResult(result);
            }
        }
    }
}
