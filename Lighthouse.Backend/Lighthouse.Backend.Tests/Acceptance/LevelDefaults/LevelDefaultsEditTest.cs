using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.LevelDefaults
{
    /// <summary>
    /// An admin edits one level's shared defaults on Connection mapping. Every reason an edit cannot be stored is
    /// answered at once and nothing is written; an edit made on an outdated version is refused and the stored value
    /// kept; a stored edit names exactly the units on that level whose fetch it moved, and tells them to update only
    /// when the admin chose to update now; the defaults the previous release still reads move in step on the two lowest
    /// levels; and a field a level default names cannot be removed from the connection, whichever level names it.
    ///
    /// Each scenario's installation: three levels (Teams, Portfolios, Value Streams) and a Jira connection whose
    /// level defaults are: Teams follow Parent Link then the tracker's own parent and estimate in Story Points;
    /// Portfolios follow Epic Link then the own parent, estimate in Story Points, and depend on Depends On, size by
    /// Feature Size and are owned by Owning Team; Value Streams follow Epic Link then the own parent and estimate in Effort.
    /// On it: Teams Payments and Checkout follow every default, Team Platform owns its parent and estimation; Portfolio
    /// Roadmap follows every default; Value Stream Digital follows every default.
    /// </summary>
    [TestFixture]
    public class LevelDefaultsEditTest
    {
        private const string ParentLink = "Parent Link";
        private const string EpicLink = "Epic Link";
        private const string StoryPoints = "Story Points";
        private const string Effort = "Effort";
        private const string DependsOn = "Depends On";
        private const string FeatureSize = "Feature Size";
        private const string OwningTeam = "Owning Team";
        private const string OwnParent = "Own Parent";
        private const string BlockedBy = "Blocked By";
        private const string ValueStreams = "Value Streams";

        private static readonly LevelId Teams = LevelId.Team;
        private static readonly LevelId Portfolios = LevelId.Portfolio;
        private static readonly LevelId ValueStreamLevel = LevelId.FromNumber(3);

        private LevelDefaultsEditing installation = null!;

        [SetUp]
        public async Task TheInstallationHoldsAJiraConnectionOnThreeLevels()
        {
            installation = new LevelDefaultsEditing();
            await installation.HoldTheJiraConnection();
        }

        [TearDown]
        public void TearDown() => installation.Dispose();

        /// <summary>L2: a stored edit moves the fetch of the units on that level that follow it, and only theirs; updating now tells exactly those to update.</summary>
        [Test]
        public async Task Only_the_Teams_that_follow_a_changed_parent_list_are_told_to_update_when_the_admin_updates_now()
        {
            var outcome = await installation.Set(Teams, ParentSourcesOf(EpicLink), startUpdates: true);

            ThenTheEditIsDone(outcome, ["Payments", "Checkout"], updatesQueued: 2);
            ThenTheUpdateAskedForIs(installation.UpdatesAskedFor, teams: ["Payments", "Checkout"], portfolios: []);
            await ThenTheLevelHolds(Teams, parentSources: $"{EpicLink}, own parent");
        }

        /// <summary>L2 with the answer Save only: the moved units are named but nobody is told to update.</summary>
        [Test]
        public async Task A_changed_parent_list_saved_only_names_the_Teams_whose_fetch_moved_and_tells_none_to_update()
        {
            var outcome = await installation.Set(Teams, ParentSourcesOf(EpicLink), startUpdates: false);

            ThenTheEditIsDone(outcome, ["Payments", "Checkout"], updatesQueued: 0);
            ThenNoUpdateWasAskedFor();
        }

        /// <summary>L2 on the level right above the leaf: the following Portfolio is told to update; the Value Stream, whose level holds no dependency field, is not.</summary>
        [Test]
        public async Task Only_the_following_Portfolio_is_told_to_update_when_the_Portfolios_dependency_field_changes()
        {
            var outcome = await installation.Set(Portfolios, FieldOf(SharedSetting.DependencyField, BlockedBy), startUpdates: true);

            ThenTheEditIsDone(outcome, ["Roadmap"], updatesQueued: 1);
            ThenTheUpdateAskedForIs(installation.UpdatesAskedFor, teams: [], portfolios: ["Roadmap"]);
            await ThenTheLevelHolds(Portfolios, dependencyField: BlockedBy);
        }

        /// <summary>L2, edit equal to current: nothing moved, nothing is published.</summary>
        [Test]
        public async Task An_edit_that_sends_the_parent_list_the_Teams_already_hold_tells_nobody_to_update()
        {
            var outcome = await installation.Set(Teams, ParentSourcesOf(ParentLink), startUpdates: true);

            ThenTheEditIsDone(outcome, [], updatesQueued: 0);
            ThenNoUpdateWasAskedFor();
        }

        /// <summary>An estimation is not part of what a unit asks the tracker for: the edit is stored and nobody is told to update.</summary>
        [Test]
        public async Task A_changed_estimation_is_stored_and_tells_nobody_to_update()
        {
            var outcome = await installation.Set(Teams, EstimationOf(Effort), startUpdates: true);

            ThenTheEditIsDone(outcome, [], updatesQueued: 0);
            ThenNoUpdateWasAskedFor();
            await ThenTheLevelHolds(Teams, estimation: Effort);
        }

        /// <summary>The previous release still reads the Teams' and the Portfolios' defaults, so an edit on the two lowest levels writes them in step.</summary>
        [Test]
        public async Task An_edit_of_the_Teams_and_of_the_Portfolios_also_writes_the_defaults_the_previous_release_reads()
        {
            await installation.Set(Teams, EstimationOf(Effort), startUpdates: false);
            await installation.Set(Portfolios, FieldOf(SharedSetting.FeatureOwnerField, BlockedBy), startUpdates: false);

            var previous = installation.WhatThePreviousReleaseReads();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(previous.TeamEstimation, Is.EqualTo(Effort),
                "WHAT: after the Teams' estimation was set to Effort the previous release still reads " + previous.TeamEstimation + ". WHY: a build one release back reads the Teams' default. HOW: write the Teams' estimation in step with the leaf level.");
            Assert.That(previous.FeatureOwnerField, Is.EqualTo(BlockedBy),
                "WHAT: after the Portfolios' feature owner field was set to Blocked By the previous release still reads " + previous.FeatureOwnerField + ". WHY: a build one release back reads the Portfolios' default. HOW: write it in step with the level right above the leaf.");
        }

        /// <summary>The previous release knows no level above the Portfolios: an edit there leaves its defaults as they were.</summary>
        [Test]
        public async Task An_edit_of_the_Value_Streams_leaves_the_defaults_the_previous_release_reads_as_they_were()
        {
            var before = installation.WhatThePreviousReleaseReads();

            var outcome = await installation.Set(ValueStreamLevel, ParentSourcesOf(ParentLink), startUpdates: false);

            ThenTheEditIsDone(outcome, ["Digital"], updatesQueued: 0);
            Assert.That(installation.WhatThePreviousReleaseReads(), Is.EqualTo(before),
                "WHAT: an edit of the Value Streams' parent list changed what the previous release reads. WHY: that release reads only the Teams' and the Portfolios' defaults, and the Portfolios still follow Epic Link. HOW: write the old defaults only for the two lowest levels.");
        }

        /// <summary>L1: three independent defects in one edit are three refusals in one answer, and nothing is written or published.</summary>
        [Test]
        public async Task Every_reason_an_edit_cannot_be_stored_is_answered_at_once_and_nothing_is_written()
        {
            await installation.HoldACsvConnection();
            var before = await installation.LevelsOf(LevelDefaultsEditing.Csv);
            var edit = new LevelDefaultsEdit(new Dictionary<SharedSetting, LevelDefaultValue>
            {
                [SharedSetting.FeatureOwnerField] = new LevelDefaultValue.OfField(installation.FieldId(LevelDefaultsEditing.Csv, OwningTeam)),
                [SharedSetting.Estimation] = new LevelDefaultValue.OfEstimation(new EstimationBundle(987654, "points", false, [])),
                [SharedSetting.ParentSources] = new LevelDefaultValue.OfParentSources([ParentSourceEntry.TrackerParent]),
            });

            var (outcome, writes) = await installation.SetWatchingWrites(LevelDefaultsEditing.Csv, ValueStreamLevel, edit, installation.VersionOf(LevelDefaultsEditing.Csv, ValueStreamLevel), startUpdates: true);

            ThenTheEditIsRefusedFor(outcome, new Dictionary<SharedSetting, Type>
            {
                [SharedSetting.FeatureOwnerField] = typeof(LevelDefaultRefusal.NotOfferedOnLevel),
                [SharedSetting.Estimation] = typeof(LevelDefaultRefusal.NamesNoFieldOfConnection),
                [SharedSetting.ParentSources] = typeof(LevelDefaultRefusal.NotSupportedByTracker),
            });
            await ThenNothingChanged(LevelDefaultsEditing.Csv, before, writes);
        }

        /// <summary>L1: the Value Streams' level holds no dependency field, so sending one is refused as not offered there.</summary>
        [Test]
        public async Task A_dependency_field_sent_for_the_Value_Streams_is_refused_as_not_held_by_that_level()
        {
            var before = await installation.LevelsOf(LevelDefaultsEditing.Jira);

            var (outcome, writes) = await installation.SetWatchingWrites(LevelDefaultsEditing.Jira, ValueStreamLevel,
                FieldOf(SharedSetting.DependencyField, DependsOn), installation.VersionOf(LevelDefaultsEditing.Jira, ValueStreamLevel), startUpdates: true);

            ThenTheEditIsRefusedFor(outcome, new Dictionary<SharedSetting, Type> { [SharedSetting.DependencyField] = typeof(LevelDefaultRefusal.NotOfferedOnLevel) });
            await ThenNothingChanged(LevelDefaultsEditing.Jira, before, writes);
        }

        /// <summary>A parent list that names one source twice cannot be kept, and is refused before anything is written.</summary>
        [Test]
        public async Task A_parent_list_naming_a_source_twice_is_refused_and_nothing_is_written()
        {
            var before = await installation.LevelsOf(LevelDefaultsEditing.Jira);
            var epicLink = installation.FieldId(LevelDefaultsEditing.Jira, EpicLink);
            var twice = new LevelDefaultsEdit(new Dictionary<SharedSetting, LevelDefaultValue>
            {
                [SharedSetting.ParentSources] = new LevelDefaultValue.OfParentSources([ParentSourceEntry.Field(epicLink), ParentSourceEntry.Field(epicLink)]),
            });

            var (outcome, writes) = await installation.SetWatchingWrites(LevelDefaultsEditing.Jira, Teams, twice, installation.VersionOf(LevelDefaultsEditing.Jira, Teams), startUpdates: true);

            ThenTheEditIsRefusedFor(outcome, new Dictionary<SharedSetting, Type> { [SharedSetting.ParentSources] = typeof(LevelDefaultRefusal.ParentSourcesCannotBeKept) });
            await ThenNothingChanged(LevelDefaultsEditing.Jira, before, writes);
        }

        /// <summary>L1: an edit made on a version the level no longer holds is refused and the stored value kept.</summary>
        [Test]
        public async Task An_edit_made_on_an_outdated_version_is_refused_and_the_stored_value_kept()
        {
            var before = await installation.LevelsOf(LevelDefaultsEditing.Jira);

            var (outcome, writes) = await installation.SetWatchingWrites(LevelDefaultsEditing.Jira, Teams, EstimationOf(Effort), Guid.NewGuid(), startUpdates: true);

            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.ChangedMeanwhile>(),
                $"WHAT: an edit on an outdated version answered {outcome}. WHY: someone changed the level meanwhile and the admin must see the current value before overwriting it. HOW: compare the version with the level's before writing and answer ChangedMeanwhile.");
            await ThenNothingChanged(LevelDefaultsEditing.Jira, before, writes);
        }

        [Test]
        public async Task An_edit_of_a_connection_that_does_not_exist_is_answered_as_not_found()
        {
            var outcome = await installation.SetOn(987654, Teams, EstimationOf(Effort), Guid.NewGuid());

            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.ConnectionNotFound>(),
                $"WHAT: an edit of a missing connection answered {outcome}. WHY: the caller must learn the connection is gone. HOW: answer ConnectionNotFound.");
        }

        [Test]
        public async Task An_edit_of_a_level_the_organisation_does_not_hold_is_answered_as_not_found()
        {
            var outcome = await installation.SetOn(installation.ConnectionId(LevelDefaultsEditing.Jira), LevelId.FromNumber(4), EstimationOf(Effort), Guid.NewGuid());

            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.LevelNotFound>(),
                $"WHAT: an edit of level 4 on a three-level organisation answered {outcome}. WHY: there is no such level to hold defaults. HOW: answer LevelNotFound.");
        }

        /// <summary>L3: a field only the Value Streams' estimation default names cannot be removed from the connection, and the refusal names that level.</summary>
        [Test]
        public async Task A_field_only_the_Value_Streams_estimation_default_names_cannot_be_removed_from_the_connection()
        {
            var outcome = await installation.SaveTheConnectionWithout(Effort);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.Refused, Is.True,
                "WHAT: the connection save removed Effort although the Value Streams' estimation default names it. WHY: the Value Streams would then follow a field that is not there. HOW: check every level's defaults, not only the Teams' and Portfolios' old defaults, before removing a field.");
            Assert.That(outcome.FieldsInUse.SelectMany(field => field.Defaults), Has.Some.Contains(ValueStreams),
                $"WHAT: the refusal names the defaults [{string.Join("; ", outcome.FieldsInUse.SelectMany(field => field.Defaults))}]. WHY: the admin must learn which level's default still uses the field. HOW: name the level by its plural, as \"the Value Streams level's Estimation\".");
            Assert.That(installation.FieldNames(LevelDefaultsEditing.Jira), Does.Contain(Effort), "WHAT: the refused save removed Effort. WHY: a refused save writes nothing. HOW: refuse before storing.");
        }

        private static LevelDefaultsEdit ParentSourcesOf(string field)
            => new(new Dictionary<SharedSetting, LevelDefaultValue> { [SharedSetting.ParentSources] = new LevelDefaultValue.OfParentSources([LevelDefaultsEditing.NamedField(field), ParentSourceEntry.TrackerParent]) });

        private static LevelDefaultsEdit EstimationOf(string field)
            => new(new Dictionary<SharedSetting, LevelDefaultValue> { [SharedSetting.Estimation] = new LevelDefaultValue.OfEstimation(LevelDefaultsEditing.EstimationNamed(field)) });

        private static LevelDefaultsEdit FieldOf(SharedSetting setting, string field)
            => new(new Dictionary<SharedSetting, LevelDefaultValue> { [setting] = new LevelDefaultValue.OfField(LevelDefaultsEditing.NamedFieldId(field)) });

        private void ThenTheEditIsDone(LevelDefaultsWriteOutcome outcome, string[] unitsWhoseFetchMoved, int updatesQueued)
        {
            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.Done>(),
                $"WHAT: a valid edit answered {outcome}. WHY: an admin's valid edit of a level's defaults is stored. HOW: store the edit and answer Done.");
            var done = (LevelDefaultsWriteOutcome.Done)outcome;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(done.UnitsWhoseFetchMoved.Select(installation.UnitName), Is.EquivalentTo(unitsWhoseFetchMoved),
                $"WHAT: the edit named [{string.Join(", ", done.UnitsWhoseFetchMoved.Select(installation.UnitName))}] as the units whose fetch moved. WHY: only the units on that level that follow the changed setting ask the tracker for something else. HOW: compare each unit's fetch before and after the edit.");
            Assert.That(done.UpdatesQueued, Is.EqualTo(updatesQueued),
                $"WHAT: the edit queued {done.UpdatesQueued} updates. WHY: updates start only for the moved units, and only when the admin chose to update now. HOW: count the units told to update.");
        }

        private void ThenTheUpdateAskedForIs(IReadOnlyList<ConnectionFetchShapeChanged> asked, string[] teams, string[] portfolios)
        {
            Assert.That(asked, Has.Count.EqualTo(1), $"WHAT: the edit published {asked.Count} fetch changes. WHY: one edit tells its moved units once. HOW: publish one change for the connection.");
            var change = asked[0];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(change.ConnectionId, Is.EqualTo(installation.ConnectionId(LevelDefaultsEditing.Jira)), "WHAT: the change names another connection. WHY: the edited connection's units move. HOW: name the edited connection.");
            Assert.That(change.TeamIds.Select(installation.TeamName), Is.EquivalentTo(teams),
                $"WHAT: the Teams told to update were [{string.Join(", ", change.TeamIds.Select(installation.TeamName))}]. WHY: only the Teams whose fetch moved need a full download. HOW: name exactly those.");
            Assert.That(change.PortfolioIds.Select(installation.PortfolioName), Is.EquivalentTo(portfolios),
                $"WHAT: the Portfolios told to update were [{string.Join(", ", change.PortfolioIds.Select(installation.PortfolioName))}]. WHY: only the units whose fetch moved need a full download. HOW: name exactly those.");
        }

        private void ThenNoUpdateWasAskedFor()
            => Assert.That(installation.UpdatesAskedFor, Is.Empty,
                $"WHAT: the edit published {installation.UpdatesAskedFor.Count} fetch changes. WHY: nobody's fetch moved, or the admin chose to save only. HOW: publish nothing then.");

        private async Task ThenTheLevelHolds(LevelId level, string? parentSources = null, string? estimation = null, string? dependencyField = null)
        {
            var shown = (await installation.LevelsOf(LevelDefaultsEditing.Jira)).Single(each => each.Level == level);
            using var _ = Assert.EnterMultipleScope();
            if (parentSources is not null)
            {
                Assert.That(shown.ParentSources, Is.EqualTo(parentSources), $"WHAT: level {level.ToNumber()} reads {shown}. WHY: the stored edit is what its units follow. HOW: store the sent parent list.");
            }

            if (estimation is not null)
            {
                Assert.That(shown.Estimation, Is.EqualTo(estimation), $"WHAT: level {level.ToNumber()} reads {shown}. WHY: the stored edit is what its units follow. HOW: store the sent estimation.");
            }

            if (dependencyField is not null)
            {
                Assert.That(shown.DependencyField, Is.EqualTo(dependencyField), $"WHAT: level {level.ToNumber()} reads {shown}. WHY: the stored edit is what its units follow. HOW: store the sent dependency field.");
            }
        }

        private static void ThenTheEditIsRefusedFor(LevelDefaultsWriteOutcome outcome, Dictionary<SharedSetting, Type> expected)
        {
            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.Refused>(),
                $"WHAT: an edit the level cannot hold answered {outcome}. WHY: the admin must learn why nothing was stored. HOW: answer Refused with every refusal.");
            var refusals = ((LevelDefaultsWriteOutcome.Refused)outcome).Refusals;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(refusals.Select(refusal => refusal.Setting), Is.EquivalentTo(expected.Keys),
                $"WHAT: the refusals named [{string.Join(", ", refusals)}]. WHY: every independent reason is answered at once, one per setting, so the admin fixes them in one go. HOW: judge every sent setting before answering.");
            foreach (var refusal in refusals.Where(refusal => expected.ContainsKey(refusal.Setting)))
            {
                Assert.That(refusal, Is.InstanceOf(expected[refusal.Setting]), $"WHAT: {refusal.Setting} was refused as {refusal}. WHY: each reason reads differently to the admin. HOW: refuse it as {expected[refusal.Setting].Name}.");
                Assert.That(refusal.Message, Is.Not.Empty, $"WHAT: the refusal of {refusal.Setting} says nothing. WHY: the admin reads it. HOW: say what is wrong.");
            }
        }

        private async Task ThenNothingChanged(string connection, IReadOnlyList<LevelSeen> before, WritesSeen writes)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(await installation.LevelsOf(connection), Is.EqualTo(before),
                "WHAT: a refused edit changed a level's defaults. WHY: a refused edit keeps every level as it was. HOW: decide every refusal before writing.");
            Assert.That(writes.StatementsThatWrote, Is.Empty,
                $"WHAT: a refused edit wrote [{string.Join("; ", writes.StatementsThatWrote)}]. WHY: nothing is stored when the edit is refused. HOW: decide every refusal before writing.");
            Assert.That(installation.UpdatesAskedFor, Is.Empty, "WHAT: a refused edit told units to update. WHY: nothing was stored, so nothing moved. HOW: publish only after a stored edit.");
        }
    }

    /// <summary>One level of a connection as the level defaults read answers it, in words.</summary>
    public sealed record LevelSeen(LevelId Level, string ParentSources, string Estimation, string DependencyField, string SizeEstimateField, string FeatureOwnerField, Guid? Version);

    /// <summary>What a build one release back reads as the Teams' and the Portfolios' defaults, by field name.</summary>
    public sealed record PreviousReleaseReading(string TeamParentSources, string TeamEstimation, string PortfolioParentSources, string PortfolioEstimation, string DependencyField, string SizeEstimateField, string FeatureOwnerField);

    /// <summary>
    /// An installation on its own database, composed as the product composes Organisation set-up, that notes every
    /// fetch change it publishes. Field ids are fixed per name so an edit can be written before the connection exists.
    /// </summary>
    public sealed class LevelDefaultsEditing : IDisposable
    {
        public const string Jira = "letpeoplework.atlassian.net";

        public const string Csv = "Weekly upload";

        private static readonly string[] JiraFields = ["Parent Link", "Epic Link", "Story Points", "Effort", "Depends On", "Feature Size", "Owning Team", "Own Parent", "Blocked By"];

        private readonly ServicePortHarness harness;

        private readonly FetchChangesSeen fetchChanges = new();

        public LevelDefaultsEditing()
        {
            var queue = new QueueThatRunsAtOnce();
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            var seen = fetchChanges;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => licence.Object);
                services.AddScoped(_ => Mock.Of<IPredefinedAdditionalFields>(fields => fields.For(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>()));
                services.AddSingleton<IDomainEventHandler<ConnectionFetchShapeChanged>>(seen);
            });
            queue.RunIn(harness.NewScope);
        }

        public IReadOnlyList<ConnectionFetchShapeChanged> UpdatesAskedFor => fetchChanges.Seen;

        public void Dispose() => harness.Dispose();

        public static ParentSourceEntry NamedField(string field) => ParentSourceEntry.Field(NamedFieldId(field));

        public static int NamedFieldId(string field) => 100 + Array.IndexOf(JiraFields, field);

        public static EstimationBundle EstimationNamed(string field) => new(NamedFieldId(field), "points", false, []);

        public async Task HoldTheJiraConnection()
        {
            await StartWithThreeLevels();
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = AConnection(WorkTrackingSystems.Jira, Jira, JiraFields);
                connection.SetParentSourcesDefaultForTeams(ParentSources.FromTheLegacyField(NamedFieldId("Parent Link")));
                connection.EstimationForTeams = EstimationNamed("Story Points");
                connection.SetParentSourcesDefaultForPortfolios(ParentSources.FromTheLegacyField(NamedFieldId("Epic Link")));
                connection.EstimationForPortfolios = EstimationNamed("Story Points");
                connection.DependencyFieldForPortfolios = NamedFieldId("Depends On");
                connection.SizeEstimateFieldForPortfolios = NamedFieldId("Feature Size");
                connection.FeatureOwnerFieldForPortfolios = NamedFieldId("Owning Team");
                connection.HoldDefaultsOn(LevelId.FromNumber(3), new Lighthouse.Backend.Models.LevelDefaults(ParentSources.FromTheLegacyField(NamedFieldId("Epic Link")), EstimationNamed("Effort"), null, null, null));
                context.WorkTrackingSystemConnections.Add(connection);
                await context.SaveChangesAsync();

                var payments = ATeam("Payments", connection.Id);
                var checkout = ATeam("Checkout", connection.Id);
                var platform = ATeam("Platform", connection.Id);
                platform.OwnParentSources(ParentSources.FromTheLegacyField(NamedFieldId("Own Parent")));
                platform.OwnEstimation(EstimationNamed("Own Parent"));
                context.Teams.AddRange(payments, checkout, platform);
                context.Portfolios.AddRange(APortfolio("Roadmap", connection.Id, 2), APortfolio("Digital", connection.Id, 3));
                await context.SaveChangesAsync();
            }
        }

        public async Task HoldACsvConnection()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AConnection(WorkTrackingSystems.Csv, Csv, []);
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Owning Team", Reference = "OwningTeam" });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            connection.HoldDefaultsOn(LevelId.FromNumber(3), Lighthouse.Backend.Models.LevelDefaults.Empty);
            await context.SaveChangesAsync();
        }

        public Task<LevelDefaultsWriteOutcome> Set(LevelId level, LevelDefaultsEdit edit, bool startUpdates)
            => SetOn(ConnectionId(Jira), level, edit, VersionOf(Jira, level), startUpdates);

        public async Task<LevelDefaultsWriteOutcome> SetOn(int connectionId, LevelId level, LevelDefaultsEdit edit, Guid? version, bool startUpdates = false)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Set(connectionId, level, edit, version, startUpdates, CancellationToken.None);
        }

        public async Task<(LevelDefaultsWriteOutcome Outcome, WritesSeen Writes)> SetWatchingWrites(string connection, LevelId level, LevelDefaultsEdit edit, Guid? version, bool startUpdates)
        {
            var id = ConnectionId(connection);
            LevelDefaultsWriteOutcome outcome = null!;
            var writes = await harness.Writes.DuringAsync(async () => outcome = await SetOn(id, level, edit, version, startUpdates));
            return (outcome, writes);
        }

        public async Task<ConnectionSaveOutcome> SaveTheConnectionWithout(string field)
        {
            using var scope = harness.NewScope();
            var saves = scope.ServiceProvider.GetRequiredService<IConnectionSaveService>();
            var handle = await saves.Open(ConnectionId(Jira), CancellationToken.None)
                ?? throw new InvalidOperationException($"The connection {Jira} cannot be opened for a save.");
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(definition => definition.DisplayName == field);
            return await saves.Commit(handle, handle.Connection.ConcurrencyToken, false, CancellationToken.None);
        }

        public async Task<IReadOnlyList<LevelSeen>> LevelsOf(string connection)
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Read(ConnectionId(connection), CancellationToken.None);
            var found = (LevelDefaultsRead.Found)read;
            var names = FieldNamesById(connection);
            string Field(int? id) => id is { } known ? names.GetValueOrDefault(known, $"field {known}") : "none";
            return [.. found.Levels.Select(level => new LevelSeen(
                level.Level,
                level.Values.ParentSources is { } list ? string.Join(", ", list.Entries.Select(entry => entry.AdditionalFieldDefinitionId is { } id ? Field(id) : "own parent")) : "none",
                level.Values.Estimation.IsSet ? Field(level.Values.Estimation.AdditionalFieldDefinitionId) : "none",
                Field(level.Values.DependencyFieldId),
                Field(level.Values.SizeEstimateFieldId),
                Field(level.Values.FeatureOwnerFieldId),
                level.Version))];
        }

        public PreviousReleaseReading WhatThePreviousReleaseReads()
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(ConnectionId(Jira))!;
            var names = FieldNamesById(Jira);
            string Field(int? id) => id is { } known ? names.GetValueOrDefault(known, $"field {known}") : "none";
            string List(ParentSources? list) => list is null ? "none" : string.Join(", ", list.Entries.Select(entry => entry.AdditionalFieldDefinitionId is { } id ? Field(id) : "own parent"));
            return new PreviousReleaseReading(
                List(connection.ParentSourcesForTeams),
                connection.EstimationForTeams.IsSet ? Field(connection.EstimationForTeams.AdditionalFieldDefinitionId) : "none",
                List(connection.ParentSourcesForPortfolios),
                connection.EstimationForPortfolios.IsSet ? Field(connection.EstimationForPortfolios.AdditionalFieldDefinitionId) : "none",
                Field(connection.DependencyFieldForPortfolios),
                Field(connection.SizeEstimateFieldForPortfolios),
                Field(connection.FeatureOwnerFieldForPortfolios));
        }

        public Guid? VersionOf(string connection, LevelId level)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(ConnectionId(connection))!.VersionOfDefaultsOn(level);
        }

        public int FieldId(string connection, string field) => FieldNamesById(connection).Single(each => each.Value == field).Key;

        public IReadOnlyCollection<string> FieldNames(string connection) => FieldNamesById(connection).Values;

        public int ConnectionId(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.AsNoTracking().Single(connection => connection.Name == name).Id;
        }

        public string TeamName(int id)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.AsNoTracking().SingleOrDefault(team => team.Id == id)?.Name ?? $"no Team {id}";
        }

        public string PortfolioName(int id)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.AsNoTracking().SingleOrDefault(portfolio => portfolio.Id == id)?.Name ?? $"no Portfolio {id}";
        }

        /// <summary>The name of a unit the edit names; Team and Portfolio ids overlap, so the unit of either kind on the connection is named.</summary>
        public string UnitName(int id)
        {
            var team = TeamName(id);
            var portfolio = PortfolioName(id);
            return (team.StartsWith("no ", StringComparison.Ordinal), portfolio.StartsWith("no ", StringComparison.Ordinal)) switch
            {
                (false, true) => team,
                (true, false) => portfolio,
                _ => $"{team} or {portfolio}",
            };
        }

        private Dictionary<int, string> FieldNamesById(string connection)
        {
            var id = ConnectionId(connection);
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<AdditionalFieldDefinition>().AsNoTracking()
                .Where(field => field.WorkTrackingSystemConnectionId == id).ToDictionary(field => field.Id, field => field.DisplayName);
        }

        private async Task StartWithThreeLevels()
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
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                    .AddLevelOnTop(new LevelNames("Value Stream", "Value Streams", "Initiative", "Initiatives"));
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the Value Stream level must be added before the scenario's step; the add answered {outcome}");
            }
        }

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems tracker, string name, string[] fields)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(tracker);
            connection.Name = name;
            connection.AdditionalFieldDefinitions.Clear();
            foreach (var field in fields)
            {
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = NamedFieldId(field), DisplayName = field, Reference = $"customfield_{field.Replace(" ", string.Empty, StringComparison.Ordinal)}" });
            }

            return connection;
        }

        private static Team ATeam(string name, int connectionId) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
            WorkItemTypes = ["Story", "Bug"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };

        private static Portfolio APortfolio(string name, int connectionId, int level)
        {
            var portfolio = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = connectionId,
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            if (level > 2)
            {
                portfolio.PlaceOnUpperLevel(LevelId.FromNumber(level));
            }

            return portfolio;
        }

        /// <summary>Every fetch change published, in order.</summary>
        private sealed class FetchChangesSeen : IDomainEventHandler<ConnectionFetchShapeChanged>
        {
            private readonly List<ConnectionFetchShapeChanged> seen = [];

            private readonly Lock guard = new();

            public IReadOnlyList<ConnectionFetchShapeChanged> Seen
            {
                get
                {
                    lock (guard)
                    {
                        return [.. seen];
                    }
                }
            }

            public Task HandleAsync(ConnectionFetchShapeChanged domainEvent, CancellationToken cancellationToken)
            {
                lock (guard)
                {
                    seen.Add(domainEvent);
                }

                return Task.CompletedTask;
            }
        }
    }
}
