using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TheList = Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping.WriteBackMappingsEditTest.TheWantedList;

namespace Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping
{
    /// <summary>
    /// An admin changes what one level writes back without touching what the other level writes back. Each save sends
    /// that level's whole list with the version it was read at.
    /// </summary>
    [TestFixture]
    public class WriteBackMappingsEditTest
    {
        private static readonly string[] TheScopeOfEachLevel = ["1:Team", "2:Portfolio", "3:none"];

        private WriteBackInstallation installation = null!;

        public enum TheWantedList
        {
            DropsOneOfTwo,
            DropsBoth,
            IsSentAsStored,
            AddsOne,
            ChangesTheValue,
            ChangesTheField,
            ChangesTheValueType,
            ChangesTheDateFormat,
            DropsOneAndChangesTheOther,
            NamesOneTwice,
            TakesOverOneOfTheOtherLevel,
        }

        public enum TheFault
        {
            TargetsAFieldTheTrackerSupplies,
            TargetsAFieldOfAnotherConnection,
            TargetsAFieldThatDoesNotExist,
            TargetsANewFieldNotYetStored,
            NamesNoField,
            TargetsOneFieldTwice,
        }

        [SetUp]
        public async Task TheInstallationHoldsAJiraConnectionThatWritesBackOnBothLevels()
        {
            installation = new WriteBackInstallation();
            await installation.Seed();
        }

        [TearDown]
        public void TearDown() => installation.Dispose();

        [Test]
        public async Task Reading_answers_every_stored_mapping_with_its_scope_and_the_connection_s_version_and_writes_nothing()
        {
            WriteBackMappingsOutcome.Read? read = null;

            var writes = await installation.WritesDuring(async () => read = await installation.Read());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read!.Mappings.Select(WriteBackInstallation.Describe), Is.EquivalentTo(installation.Stored()), "WHAT: the read answers other mappings than the stored ones. WHY: each level's block lists them. HOW: answer all of the connection's mappings.");
            Assert.That(read.ConcurrencyToken, Is.EqualTo(installation.Token()), "WHAT: the read answers another version. WHY: the next save would be refused. HOW: answer the connection's version.");
            Assert.That((writes.StatementsThatWrote.Count, writes.TheFileChanged), Is.EqualTo((0, false)), "WHAT: a read wrote. WHY: opening the tab changes nothing. HOW: only read.");
        }

        [Test]
        public async Task A_save_of_one_level_adds_changes_and_removes_its_mappings_and_leaves_the_other_level_s_as_they_were()
        {
            var before = await installation.Read();
            var above = installation.Stored(WriteBackAppliesTo.Portfolio);
            var changed = WriteBackInstallation.Copy(before.Mappings.Single(mapping => mapping.AppliesTo == WriteBackAppliesTo.Team && mapping.AdditionalFieldDefinitionId == WriteBackInstallation.StoryPointsId));
            changed.ValueSource = WriteBackValueSource.SleRisk;
            var added = WriteBackInstallation.Forecast(WriteBackAppliesTo.Team, WriteBackInstallation.CausedById);

            var outcome = await installation.Set(WriteBackAppliesTo.Team, [changed, added], before.ConcurrencyToken);

            var saved = ThenItIsSaved(outcome);
            var team = installation.Stored(WriteBackAppliesTo.Team);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(team.Select(mapping => (mapping.Field, mapping.Value)), Is.EquivalentTo(new (int?, WriteBackValueSource)[] { (WriteBackInstallation.StoryPointsId, WriteBackValueSource.SleRisk), (WriteBackInstallation.CausedById, WriteBackValueSource.ForecastPercentile85) }),
                "WHAT: the level does not hold what was sent. WHY: a save is the level's whole list. HOW: change, add and remove that level's mappings.");
            Assert.That(team.Single(mapping => mapping.Field == WriteBackInstallation.StoryPointsId).Id, Is.EqualTo(changed.Id), "WHAT: the changed mapping got a new id. WHY: it is the same mapping. HOW: update the stored one.");
            Assert.That(installation.Stored(WriteBackAppliesTo.Portfolio), Is.EquivalentTo(above), "WHAT: the other level's mappings changed. WHY: that silently changes what is written back. HOW: replace only the saved level's entries.");
            Assert.That(saved.Mappings.Select(WriteBackInstallation.Describe), Is.EquivalentTo(installation.Stored()), "WHAT: the answer is not what is stored. WHY: the block shows the answer. HOW: answer all mappings after the save.");
            Assert.That(saved.ConcurrencyToken, Is.EqualTo(installation.Token()), "WHAT: the answer carries another version. WHY: the next save would be refused. HOW: answer the new version.");
            Assert.That(installation.TimesTheTrackerWasAsked, Is.Zero, "WHAT: the tracker was asked. WHY: no tracker reads write-back mappings, and an unreachable one must not block the save. HOW: do not check the connection.");
        }

        [Test]
        public async Task Saving_an_empty_list_for_one_level_removes_only_that_level_s_mappings()
        {
            var before = await installation.Read();
            var team = installation.Stored(WriteBackAppliesTo.Team);

            ThenItIsSaved(await installation.Set(WriteBackAppliesTo.Portfolio, [], before.ConcurrencyToken));

            Assert.That(installation.Stored(), Is.EquivalentTo(team), "WHAT: an empty list did not leave exactly the other level's mappings. WHY: empty means this level writes nothing back. HOW: remove this level's entries only.");
        }

        [Test]
        public async Task An_entry_naming_a_mapping_of_the_other_level_is_added_and_that_mapping_stays()
        {
            var before = await installation.Read();
            var above = installation.Stored(WriteBackAppliesTo.Portfolio);
            var entry = WriteBackInstallation.Copy(before.Mappings.First(mapping => mapping.AppliesTo == WriteBackAppliesTo.Portfolio));
            entry.AppliesTo = WriteBackAppliesTo.Team;
            entry.AdditionalFieldDefinitionId = WriteBackInstallation.CausedById;
            var team = before.Mappings.Where(mapping => mapping.AppliesTo == WriteBackAppliesTo.Team).Select(WriteBackInstallation.Copy);

            ThenItIsSaved(await installation.Set(WriteBackAppliesTo.Team, [.. team, entry], before.ConcurrencyToken));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(installation.Stored(WriteBackAppliesTo.Portfolio), Is.EquivalentTo(above), "WHAT: a Team save moved a Portfolio mapping. WHY: a save reaches one level. HOW: match ids only within the saved level.");
            Assert.That(installation.Stored(WriteBackAppliesTo.Team).Select(mapping => mapping.Id), Has.Exactly(3).Items.And.None.EqualTo(entry.Id), "WHAT: the foreign id was not added as a new mapping. WHY: it belongs to the other level. HOW: add it without that id.");
        }

        [Test]
        public async Task Two_saves_in_a_row_on_the_two_levels_are_both_stored_when_the_second_names_the_version_the_first_answered()
        {
            var before = await installation.Read();
            var first = ThenItIsSaved(await installation.Set(WriteBackAppliesTo.Team, [], before.ConcurrencyToken));

            var second = await installation.Set(WriteBackAppliesTo.Portfolio, [], first.ConcurrencyToken);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(second, Is.InstanceOf<WriteBackMappingsOutcome.Saved>(), $"WHAT: the second save answered {second}. WHY: an admin's own save must not count as someone else's. HOW: answer the version stored by the save.");
            Assert.That(installation.Stored(), Is.Empty, "WHAT: a level kept mappings. WHY: both saves emptied their level. HOW: store both.");
        }

        [Test]
        public async Task A_save_on_an_outdated_copy_changes_nothing_and_the_same_change_on_a_fresh_copy_is_stored()
        {
            var outdated = await installation.Read();
            ThenItIsSaved(await installation.Set(WriteBackAppliesTo.Portfolio, [], outdated.ConcurrencyToken));
            var between = installation.Stored();

            var refused = await installation.Set(WriteBackAppliesTo.Team, [], outdated.ConcurrencyToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused, Is.InstanceOf<WriteBackMappingsOutcome.ChangedMeanwhile>(), $"WHAT: a save made on an outdated copy answered {refused}. WHY: it could undo another admin's change. HOW: compare the version sent with the stored one.");
                Assert.That(installation.Stored(), Is.EquivalentTo(between), "WHAT: the refused save changed the mappings. WHY: a refused save writes nothing. HOW: refuse before merging.");
            }

            var fresh = await installation.Read();
            ThenItIsSaved(await installation.Set(WriteBackAppliesTo.Team, [], fresh.ConcurrencyToken));
            Assert.That(installation.Stored(), Is.Empty, "WHAT: the change made on a fresh copy was not stored. WHY: the admin must be able to save again. HOW: accept the current version.");
        }

        [TestCase(TheWantedList.DropsOneOfTwo, true)]
        [TestCase(TheWantedList.DropsBoth, true)]
        [TestCase(TheWantedList.IsSentAsStored, true)]
        [TestCase(TheWantedList.AddsOne, false)]
        [TestCase(TheWantedList.ChangesTheValue, false)]
        [TestCase(TheWantedList.ChangesTheField, false)]
        [TestCase(TheWantedList.ChangesTheValueType, false)]
        [TestCase(TheWantedList.ChangesTheDateFormat, false)]
        [TestCase(TheWantedList.DropsOneAndChangesTheOther, false)]
        [TestCase(TheWantedList.NamesOneTwice, false)]
        [TestCase(TheWantedList.TakesOverOneOfTheOtherLevel, false)]
        public async Task Without_Premium_a_save_is_stored_only_when_it_removes_or_keeps_and_never_when_it_adds_or_changes(TheWantedList wanted, bool accepted)
        {
            var before = await installation.Read();
            var stored = installation.Stored();
            var list = WriteBackInstallation.WantedOnTheUpperLevel(before, wanted);

            var outcome = await installation.Set(WriteBackAppliesTo.Portfolio, list, before.ConcurrencyToken, premium: false);

            using var _ = Assert.EnterMultipleScope();
            if (accepted)
            {
                Assert.That(outcome, Is.InstanceOf<WriteBackMappingsOutcome.Saved>(), $"WHAT: without Premium the save answered {outcome}. WHY: a mapping left over from a Premium time must be removable. HOW: accept a save that only removes.");
                Assert.That(installation.Stored(), Is.EquivalentTo(stored.Where(mapping => mapping.Scope == WriteBackAppliesTo.Team || list.Any(entry => entry.Id == mapping.Id))), "WHAT: other than the dropped mappings changed. WHY: only removing is allowed. HOW: keep the rest equal.");
            }
            else
            {
                Assert.That(outcome, Is.InstanceOf<WriteBackMappingsOutcome.NotLicensed>(), $"WHAT: without Premium the save answered {outcome}. WHY: adding or changing is Premium. HOW: refuse, whatever else it removes.");
                Assert.That(installation.Stored(), Is.EquivalentTo(stored), "WHAT: the refused save changed the mappings. WHY: it stores nothing. HOW: decide before merging.");
                Assert.That(installation.Token(), Is.EqualTo(before.ConcurrencyToken), "WHAT: the refused save moved the version. WHY: it stores nothing. HOW: refuse before saving.");
            }
        }

        [TestCase(TheFault.TargetsAFieldTheTrackerSupplies)]
        [TestCase(TheFault.TargetsAFieldOfAnotherConnection)]
        [TestCase(TheFault.TargetsAFieldThatDoesNotExist)]
        [TestCase(TheFault.TargetsANewFieldNotYetStored)]
        [TestCase(TheFault.NamesNoField)]
        [TestCase(TheFault.TargetsOneFieldTwice)]
        public async Task A_mapping_without_a_usable_target_of_its_own_is_refused_with_a_reason_and_nothing_is_stored(TheFault fault)
        {
            var before = await installation.Read();
            var stored = installation.Stored();
            var entry = WriteBackInstallation.Forecast(WriteBackAppliesTo.Team, fault switch
            {
                TheFault.TargetsAFieldTheTrackerSupplies => WriteBackInstallation.FlaggedId,
                TheFault.TargetsAFieldOfAnotherConnection => WriteBackInstallation.SandboxFieldId,
                TheFault.TargetsAFieldThatDoesNotExist => 987654,
                TheFault.TargetsANewFieldNotYetStored => -1,
                TheFault.NamesNoField => null,
                _ => WriteBackInstallation.StoryPointsId,
            });
            var team = before.Mappings.Where(mapping => mapping.AppliesTo == WriteBackAppliesTo.Team).Select(WriteBackInstallation.Copy);

            var outcome = await installation.Set(WriteBackAppliesTo.Team, [.. team, entry], before.ConcurrencyToken);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((outcome as WriteBackMappingsOutcome.Refused)?.Messages, Is.Not.Null.And.Not.Empty, $"WHAT: it answered {outcome}. WHY: nothing could be written back there. HOW: refuse and say why.");
            Assert.That(installation.Stored(), Is.EquivalentTo(stored), "WHAT: the refused save changed the mappings. WHY: a refused save writes nothing. HOW: refuse before storing.");
        }

        [Test]
        public async Task Reading_and_saving_the_mappings_of_an_unknown_connection_is_answered_as_not_found()
        {
            var read = await installation.ReadOf(987654);
            var saved = await installation.SetOn(987654, WriteBackAppliesTo.Team, [], Guid.NewGuid(), premium: true);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read, Is.InstanceOf<WriteBackMappingsOutcome.ConnectionNotFound>(), $"WHAT: reading answered {read}. WHY: a removed connection has no mappings, not an empty list. HOW: answer not found.");
            Assert.That(saved, Is.InstanceOf<WriteBackMappingsOutcome.ConnectionNotFound>(), $"WHAT: saving answered {saved}. WHY: nothing can be stored on it. HOW: answer not found.");
        }

        [Test]
        public async Task Only_the_Team_level_and_the_level_right_above_it_are_told_which_write_back_they_hold()
        {
            await installation.AddALevelOnTop();

            var scopes = await installation.WriteBackScopeOfEachLevel();

            Assert.That(scopes, Is.EqualTo(TheScopeOfEachLevel), "WHAT: the levels are told other write-back scopes. WHY: a block shows only under those two levels, and the client never compares level numbers. HOW: give each mapped level a WriteBackScope, none on level 3 and higher.");
        }

        private static WriteBackMappingsOutcome.Saved ThenItIsSaved(WriteBackMappingsOutcome outcome)
        {
            Assert.That(outcome, Is.InstanceOf<WriteBackMappingsOutcome.Saved>(), $"WHAT: the save answered {outcome}. WHY: nothing stands against it. HOW: store the mappings.");
            return (WriteBackMappingsOutcome.Saved)outcome;
        }
    }

    public sealed record MappingSeen(int Id, WriteBackValueSource Value, WriteBackAppliesTo Scope, int? Field, WriteBackTargetValueType Type, string? Format);

    /// <summary>
    /// "Jira prod" holds Story Points, Caused by, Forecast Date and the tracker's own Flagged. Its Teams write the age
    /// into Story Points and the SLE risk into Forecast Date; its Portfolios write a forecast into Story
    /// Points and the size into Caused by. "Jira sandbox" holds the field Severity.
    /// </summary>
    public sealed class WriteBackInstallation : IDisposable
    {
        public const int StoryPointsId = 601;

        public const int CausedById = 602;

        public const int FlaggedId = 603;

        public const int SandboxFieldId = 700;

        public const int ForecastDateId = 604;

        private const string Jira = "Jira prod";

        private readonly ServicePortHarness harness;

        private readonly Mock<IWorkTrackingConnector> connector = new();

        public WriteBackInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            // The licence is what the caller passes in; a port that asked the licence itself would get a yes here.
            var licence = Mock.Of<ILicenseService>(service => service.CanUsePremiumFeatures());
            var crypto = new Mock<ICryptoService>();
            crypto.Setup(service => service.Encrypt(It.IsAny<string>())).Returns<string>(plain => plain);
            crypto.Setup(service => service.Decrypt(It.IsAny<string>())).Returns<string>(cipher => cipher);
            crypto.Setup(service => service.Read(It.IsAny<string>())).Returns<string>(stored => new SecretReadResult(SecretState.LegacyPlaintext, stored, null));
            connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            connector.Setup(tracker => tracker.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>())).ReturnsAsync(ConnectionValidationResult.Success());

            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => licence);
                services.AddSingleton(crypto.Object);
                services.AddScoped(_ => Mock.Of<IPredefinedAdditionalFields>(fields => fields.For(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>()));
                services.AddScoped(_ => Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object));
            });
            queue.RunIn(harness.NewScope);
        }

        public int TimesTheTrackerWasAsked => connector.Invocations.Count(call => call.Method.Name == nameof(IWorkTrackingConnector.ValidateConnection));

        public void Dispose() => harness.Dispose();

        public async Task Seed()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = AConnection(Jira, Field(StoryPointsId, "Story Points"), Field(CausedById, "Caused by"), Field(FlaggedId, "Flagged", isPredefined: true), Field(ForecastDateId, "Forecast Date"));
                jira.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AppliesTo = WriteBackAppliesTo.Team, ValueSource = WriteBackValueSource.WorkItemAgeCycleTime, AdditionalFieldDefinitionId = StoryPointsId });
                jira.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AppliesTo = WriteBackAppliesTo.Team, ValueSource = WriteBackValueSource.SleRisk, AdditionalFieldDefinitionId = ForecastDateId });
                jira.WriteBackMappingDefinitions.Add(Forecast(WriteBackAppliesTo.Portfolio, StoryPointsId));
                jira.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AppliesTo = WriteBackAppliesTo.Portfolio, ValueSource = WriteBackValueSource.FeatureSize, AdditionalFieldDefinitionId = CausedById });
                context.WorkTrackingSystemConnections.AddRange(jira, AConnection("Jira sandbox", Field(SandboxFieldId, "Severity")));
                await context.SaveChangesAsync();
            }
        }

        public static WriteBackMappingDefinition Forecast(WriteBackAppliesTo appliesTo, int? fieldId) => new()
        {
            AppliesTo = appliesTo,
            ValueSource = WriteBackValueSource.ForecastPercentile85,
            AdditionalFieldDefinitionId = fieldId,
            TargetValueType = WriteBackTargetValueType.FormattedText,
            DateFormat = "yyyy-MM-dd",
        };

        public static WriteBackMappingDefinition Copy(WriteBackMappingDefinition mapping) => new()
        {
            Id = mapping.Id,
            AppliesTo = mapping.AppliesTo,
            ValueSource = mapping.ValueSource,
            AdditionalFieldDefinitionId = mapping.AdditionalFieldDefinitionId,
            TargetValueType = mapping.TargetValueType,
            DateFormat = mapping.DateFormat,
        };

        public static MappingSeen Describe(WriteBackMappingDefinition mapping)
            => new(mapping.Id, mapping.ValueSource, mapping.AppliesTo, mapping.AdditionalFieldDefinitionId, mapping.TargetValueType, mapping.DateFormat);

        public async Task AddALevelOnTop()
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Initiative", "Initiatives"));
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a third level must exist before the scenario's step; adding it answered {outcome}");
        }

        public async Task<List<string>> WriteBackScopeOfEachLevel()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(ConnectionId(Jira));
            var levels = ((MappingRead.Found)read).Mapping.Levels;
            return [.. levels.Select((level, index) => $"{index + 1}:{ScopeIn(JsonSerializer.SerializeToNode(level)!.AsObject())}")];
        }

        public async Task<WriteBackMappingsOutcome.Read> Read()
        {
            var outcome = await ReadOf(ConnectionId(Jira));
            Assert.That(outcome, Is.InstanceOf<WriteBackMappingsOutcome.Read>(), $"WHAT: reading the mappings answered {outcome}. WHY: every change starts from the stored list. HOW: answer the mappings and the version.");
            return (WriteBackMappingsOutcome.Read)outcome;
        }

        public async Task<WriteBackMappingsOutcome> ReadOf(int connectionId)
        {
            using var scope = harness.NewScope();
            return await ThePort(scope).Read(connectionId, CancellationToken.None);
        }

        public Task<WriteBackMappingsOutcome> Set(WriteBackAppliesTo appliesTo, IReadOnlyList<WriteBackMappingDefinition> mappings, Guid token, bool premium = true)
            => SetOn(ConnectionId(Jira), appliesTo, mappings, token, premium);

        public async Task<WriteBackMappingsOutcome> SetOn(int connectionId, WriteBackAppliesTo appliesTo, IReadOnlyList<WriteBackMappingDefinition> mappings, Guid token, bool premium)
        {
            using var scope = harness.NewScope();
            return await ThePort(scope).Set(connectionId, appliesTo, [.. mappings.Select(Copy)], token, premium, CancellationToken.None);
        }

        public Task<WritesSeen> WritesDuring(Func<Task> step) => harness.Writes.DuringAsync(step);

        public List<MappingSeen> Stored()
        {
            using var scope = harness.NewScope();
            return [.. StoredConnection(scope).WriteBackMappingDefinitions.Select(Describe)];
        }

        public List<MappingSeen> Stored(WriteBackAppliesTo appliesTo) => [.. Stored().Where(mapping => mapping.Scope == appliesTo)];

        public Guid Token()
        {
            using var scope = harness.NewScope();
            return StoredConnection(scope).ConcurrencyToken;
        }

        private static WorkTrackingSystemConnection StoredConnection(IServiceScope scope)
            => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(connection => connection.WriteBackMappingDefinitions)
                .Single(connection => connection.Name == Jira);

        private int ConnectionId(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.AsNoTracking().Single(connection => connection.Name == name).Id;
        }

        private static string ScopeIn(JsonObject level) => level["WriteBackScope"] switch
        {
            null => "none",
            var scope when scope.GetValueKind() == JsonValueKind.Number => ((WriteBackAppliesTo)scope.GetValue<int>()).ToString(),
            var scope => scope.GetValue<string>(),
        };

        /// <summary>A list for the upper level, made from the forecast and the size it holds now.</summary>
        public static List<WriteBackMappingDefinition> WantedOnTheUpperLevel(WriteBackMappingsOutcome.Read read, WriteBackMappingsEditTest.TheWantedList wanted)
        {
            var above = read.Mappings.Where(mapping => mapping.AppliesTo == WriteBackAppliesTo.Portfolio).Select(Copy).ToList();
            var forecast = above.Single(mapping => mapping.ValueSource == WriteBackValueSource.ForecastPercentile85);
            var size = above.Single(mapping => mapping.ValueSource == WriteBackValueSource.FeatureSize);
            switch (wanted)
            {
                case TheList.DropsOneOfTwo:
                    return [forecast];
                case TheList.DropsBoth:
                    return [];
                case TheList.IsSentAsStored:
                    return above;
                case TheList.AddsOne:
                    return [.. above, Forecast(WriteBackAppliesTo.Portfolio, ForecastDateId)];
                case TheList.ChangesTheValue:
                    forecast.ValueSource = WriteBackValueSource.ForecastPercentile70;
                    return above;
                case TheList.ChangesTheField:
                    forecast.AdditionalFieldDefinitionId = ForecastDateId;
                    return above;
                case TheList.ChangesTheValueType:
                    forecast.TargetValueType = WriteBackTargetValueType.Date;
                    return above;
                case TheList.ChangesTheDateFormat:
                    forecast.DateFormat = "dd.MM.yyyy";
                    return above;
                case TheList.DropsOneAndChangesTheOther:
                    forecast.DateFormat = "dd.MM.yyyy";
                    return [forecast];
                case TheList.NamesOneTwice:
                    return [size, Copy(size)];
                default:
                    var fromBelow = Copy(read.Mappings.Single(mapping => mapping.ValueSource == WriteBackValueSource.SleRisk));
                    fromBelow.AppliesTo = WriteBackAppliesTo.Portfolio;
                    return [.. above, fromBelow];
            }
        }

        private static IWriteBackMappingsAdministration ThePort(IServiceScope scope)
        {
            var port = scope.ServiceProvider.GetService<IWriteBackMappingsAdministration>();
            Assert.That(port, Is.Not.Null, "WHAT: nothing reads or saves a connection's write-back mappings on their own. WHY: each level's block saves only its own. HOW: register the write-back mappings administration in Organisation set-up.");
            return port!;
        }

        private static AdditionalFieldDefinition Field(int id, string name, bool isPredefined = false)
            => new() { Id = id, DisplayName = name, Reference = $"customfield_{name.Replace(" ", string.Empty, StringComparison.Ordinal)}", IsPredefined = isPredefined };

        private static WorkTrackingSystemConnection AConnection(string name, params AdditionalFieldDefinition[] fields)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = name;
            connection.AdditionalFieldDefinitions.Clear();
            connection.AdditionalFieldDefinitions.AddRange(fields);
            return connection;
        }
    }
}
