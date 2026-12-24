using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.FieldsOnMapping
{
    /// <summary>
    /// An admin adds, changes and removes a connection's Additional Fields on their own, without saving the rest of
    /// the connection. Each save sends the whole list with the version it was read at.
    /// </summary>
    [TestFixture]
    public class AdditionalFieldsEditTest
    {
        private const string SavedOutdated = "a save made on an outdated copy";

        private static readonly string[] BothAdded = ["Fix Versions", "Severity"];

        private static readonly string[] TheSandboxFields = ["Severity"];

        private static readonly string[] LeftAfterSeverity = ["Story Points", "Caused by", "Flagged"];

        private AdditionalFieldsInstallation installation = null!;

        public enum TheSuppliedField
        {
            IsLeftOut,
            IsSentAltered,
        }

        public enum TheChange
        {
            AddsAField,
            RemovesAField,
        }

        [SetUp]
        public async Task TheInstallationHoldsAJiraConnection()
        {
            installation = new AdditionalFieldsInstallation();
            await installation.Seed();
        }

        [TearDown]
        public void TearDown() => installation.Dispose();

        [Test]
        public async Task An_added_field_is_stored_beside_the_others_and_the_answer_carries_the_new_version()
        {
            var before = await installation.Read();

            var saved = ThenItIsSaved(await installation.Set([.. before.Fields, AdditionalFieldsInstallation.NewField("Fix Versions")], before.ConcurrencyToken));

            var stored = installation.Stored();
            using var _ = Assert.EnterMultipleScope();
            Assert.That(stored.Fields, Is.EquivalentTo(new[]
            {
                AdditionalFieldsInstallation.Describe(AdditionalFieldsInstallation.StoryPointsId, "Story Points"),
                AdditionalFieldsInstallation.Describe(AdditionalFieldsInstallation.CausedById, "Caused by"),
                AdditionalFieldsInstallation.Describe(AdditionalFieldsInstallation.FlaggedId, "Flagged"),
                AdditionalFieldsInstallation.Describe(stored.IdOf("Fix Versions"), "Fix Versions"),
            }), "WHAT: the stored fields are not the old ones plus the new one. WHY: an add changes nothing else. HOW: keep every listed field under its id and add the new one.");
            Assert.That(stored.IdOf("Fix Versions"), Is.Positive, "WHAT: the new field kept the id the caller made up. WHY: ids are the connection's own. HOW: store it as a new field.");
            Assert.That(stored.Token, Is.Not.EqualTo(before.ConcurrencyToken), "WHAT: the version did not move. WHY: a copy read before this save is outdated now. HOW: save through the connection's version.");
            Assert.That(saved.ConcurrencyToken, Is.EqualTo(stored.Token), "WHAT: the answer carries another version than the stored one. WHY: the next save would be refused. HOW: answer the version after the save.");
            Assert.That(saved.Fields.Select(field => field.DisplayName), Does.Contain("Fix Versions"), "WHAT: the answer does not list the new field. WHY: the caller shows what was stored. HOW: answer the stored fields.");
        }

        [Test]
        public async Task A_renamed_field_keeps_its_id_and_a_field_left_out_is_removed()
        {
            var before = await installation.Read();
            var fields = before.Fields.Where(field => field.DisplayName != "Caused by").Select(AdditionalFieldsInstallation.Copy).ToList();
            var renamed = fields.Single(field => field.Id == AdditionalFieldsInstallation.StoryPointsId);
            renamed.DisplayName = "Estimate";
            renamed.Reference = "customfield_estimate";

            ThenItIsSaved(await installation.Set(fields, before.ConcurrencyToken));

            Assert.That(installation.Stored().Fields, Is.EquivalentTo(new[]
            {
                new FieldSeen(AdditionalFieldsInstallation.StoryPointsId, "Estimate", "customfield_estimate", false),
                AdditionalFieldsInstallation.Describe(AdditionalFieldsInstallation.FlaggedId, "Flagged"),
            }), "WHAT: the rename or the removal was not stored as sent. WHY: settings point at a field by its id, so a rename keeps it. HOW: change the listed field in place and remove the unlisted one.");
        }

        [TestCase(TheSuppliedField.IsLeftOut)]
        [TestCase(TheSuppliedField.IsSentAltered)]
        public async Task A_field_the_tracker_supplies_itself_is_never_removed_or_changed(TheSuppliedField supplied)
        {
            var before = await installation.Read();
            var fields = before.Fields.Where(field => !field.IsPredefined).Select(AdditionalFieldsInstallation.Copy).ToList();
            if (supplied == TheSuppliedField.IsSentAltered)
            {
                fields.Add(new AdditionalFieldDefinition { Id = AdditionalFieldsInstallation.FlaggedId, DisplayName = "Mine now", Reference = "customfield_mine" });
            }

            ThenItIsSaved(await installation.Set(fields, before.ConcurrencyToken));

            Assert.That(installation.Stored().Fields, Does.Contain(AdditionalFieldsInstallation.Describe(AdditionalFieldsInstallation.FlaggedId, "Flagged")),
                "WHAT: the tracker's own field was removed or changed. WHY: Lighthouse registers it, an admin does not own it. HOW: leave predefined fields out of the merge.");
        }

        [Test]
        public async Task An_id_this_connection_does_not_store_is_added_as_a_new_field()
        {
            var before = await installation.Read();
            var fromElsewhere = new AdditionalFieldDefinition { Id = AdditionalFieldsInstallation.SandboxFieldId, DisplayName = "Fix Versions", Reference = "fixVersions" };

            ThenItIsSaved(await installation.Set([.. before.Fields, fromElsewhere], before.ConcurrencyToken));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(installation.Stored().IdOf("Fix Versions"), Is.Not.EqualTo(AdditionalFieldsInstallation.SandboxFieldId),
                "WHAT: the caller chose the new field's id. WHY: that id belongs to another connection's field. HOW: add an unknown id as a new field with none.");
            Assert.That(installation.Stored(AdditionalFieldsInstallation.Sandbox).Fields.Select(field => field.Name), Is.EqualTo(TheSandboxFields),
                "WHAT: the other connection's field moved. WHY: a save changes one connection. HOW: never take over a foreign id.");
        }

        [Test]
        public async Task A_save_on_an_outdated_copy_changes_nothing_and_the_same_change_on_a_fresh_copy_is_stored()
        {
            var outdated = await installation.Read();
            ThenItIsSaved(await installation.Set([.. outdated.Fields, AdditionalFieldsInstallation.NewField("Fix Versions")], outdated.ConcurrencyToken));
            var between = installation.Stored();

            var refused = await installation.Set([.. outdated.Fields, AdditionalFieldsInstallation.NewField("Severity")], outdated.ConcurrencyToken, startUpdates: true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused, Is.InstanceOf<AdditionalFieldsOutcome.ChangedMeanwhile>(), $"WHAT: {SavedOutdated} answered {refused}. WHY: it would drop the field added meanwhile. HOW: compare the version sent with the stored one.");
                Assert.That(installation.Stored().Fields, Is.EquivalentTo(between.Fields), $"WHAT: {SavedOutdated} changed the fields. WHY: a refused save writes nothing. HOW: refuse before merging.");
                Assert.That(installation.UpdatesAskedFor, Is.Empty, $"WHAT: {SavedOutdated} asked for updates. WHY: nothing was stored. HOW: publish only after a stored save.");
            }

            var fresh = await installation.Read();
            ThenItIsSaved(await installation.Set([.. fresh.Fields, AdditionalFieldsInstallation.NewField("Severity")], fresh.ConcurrencyToken));
            Assert.That(installation.Stored().Fields.Select(field => field.Name), Is.SupersetOf(BothAdded),
                "WHAT: the change applied to a fresh copy lost a field. WHY: both admins' changes must stand. HOW: merge onto what is stored.");
        }

        [Test]
        public async Task A_level_defaults_save_outdates_the_fields_copy_but_a_fields_save_leaves_the_level_s_version_alone()
        {
            var outdated = await installation.Read();
            await installation.SaveTheTeamsEstimationDefault(AdditionalFieldsInstallation.StoryPointsId);
            var levelVersion = await installation.VersionOfTheTeamsDefaults();

            var refused = await installation.Set([.. outdated.Fields, AdditionalFieldsInstallation.NewField("Severity")], outdated.ConcurrencyToken);
            var fresh = await installation.Read();
            var accepted = await installation.Set([.. fresh.Fields, AdditionalFieldsInstallation.NewField("Severity")], fresh.ConcurrencyToken);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(refused, Is.InstanceOf<AdditionalFieldsOutcome.ChangedMeanwhile>(), $"WHAT: the copy from before the level save answered {refused}. WHY: fields and level defaults share the connection's version. HOW: compare with the connection's version.");
            Assert.That(accepted, Is.InstanceOf<AdditionalFieldsOutcome.Saved>(), $"WHAT: a fresh copy after a level save answered {accepted}. WHY: the admin must be able to save again. HOW: read the current version.");
            Assert.That(await installation.VersionOfTheTeamsDefaults(), Is.EqualTo(levelVersion),
                "WHAT: a fields save moved the level's version. WHY: an open level editor would be refused for no reason. HOW: leave the stored level defaults untouched.");
        }

        [Test]
        public async Task On_the_free_plan_a_second_field_of_the_admin_s_own_is_refused_and_nothing_is_stored()
        {
            await installation.HoldOnly("Story Points");
            installation.EndPremium();
            var before = await installation.Read();

            var outcome = await installation.Set([.. before.Fields, AdditionalFieldsInstallation.NewField("Fix Versions")], before.ConcurrencyToken, startUpdates: true);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.NotLicensed>(), $"WHAT: adding a second field on the free plan answered {outcome}. WHY: the free plan holds one. HOW: check the licence before merging.");
            Assert.That(installation.Stored().Token, Is.EqualTo(before.ConcurrencyToken), "WHAT: the refused save stored something. WHY: a refused save writes nothing. HOW: refuse first.");
            Assert.That(installation.UpdatesAskedFor, Is.Empty, "WHAT: a refused save started updates. WHY: nothing changed. HOW: publish only after a stored save.");
        }

        [Test]
        public async Task On_the_free_plan_the_first_field_of_the_admin_s_own_is_accepted_beside_the_tracker_s()
        {
            await installation.HoldOnly();
            installation.EndPremium();
            var before = await installation.Read();

            var outcome = await installation.Set([.. before.Fields, AdditionalFieldsInstallation.NewField("Fix Versions")], before.ConcurrencyToken, startUpdates: true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.Saved>(), $"WHAT: the first own field on the free plan answered {outcome}. WHY: the tracker's own fields do not count. HOW: count only fields that are not predefined.");
                Assert.That(installation.UpdatesAskedFor, Has.Count.EqualTo(1), "WHAT: the free plan's save did not ask for one round of updates. WHY: updates are not a premium matter. HOW: publish after a stored save whatever the licence.");
            }

            var asked = installation.UpdatesAskedFor[0];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(asked.TeamIds, Is.EquivalentTo(installation.TeamIds("Payments", "Checkout")), "WHAT: not every Team on the connection updates. WHY: each reads the new field. HOW: name them all.");
            Assert.That(asked.PortfolioIds, Is.EquivalentTo(installation.PortfolioIds("Roadmap")), "WHAT: not every Portfolio on the connection updates. WHY: each reads the new field. HOW: name them all.");
        }

        [TestCase("name")]
        [TestCase("reference")]
        public async Task A_save_that_changes_a_field_and_adds_none_is_never_refused_for_the_licence(string changed)
        {
            await installation.HoldOnly("Story Points", "Caused by", "Severity");
            installation.EndPremium();
            var before = await installation.Read();
            var fields = before.Fields.Select(AdditionalFieldsInstallation.Copy).ToList();
            var field = fields.Single(candidate => candidate.Id == AdditionalFieldsInstallation.StoryPointsId);
            if (changed == "name")
            {
                field.DisplayName = "Estimate";
            }
            else
            {
                field.Reference = "customfield_estimate";
            }

            var outcome = await installation.Set(fields, before.ConcurrencyToken);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.Saved>(), $"WHAT: changing the {changed} of one of three fields after Premium ended answered {outcome}. WHY: a kept connection must stay correctable. HOW: apply the limit only to a save that adds a field.");
            Assert.That(installation.Stored().Fields, Does.Contain(new FieldSeen(field.Id, field.DisplayName, field.Reference, false)),
                "WHAT: the change was not stored. WHY: the admin asked for it. HOW: store the list.");
        }

        [Test]
        public async Task A_save_that_only_removes_is_never_refused_for_the_licence_however_many_fields_remain()
        {
            await installation.HoldOnly("Story Points", "Caused by", "Severity");
            installation.EndPremium();
            var before = await installation.Read();

            var outcome = await installation.Set([.. before.Fields.Where(field => field.DisplayName != "Severity")], before.ConcurrencyToken);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.Saved>(), $"WHAT: removing one of three fields after Premium ended answered {outcome}. WHY: otherwise the connection can never be cleaned up one field at a time. HOW: apply the limit only to a save that adds a field.");
            Assert.That(installation.Stored().Fields.Select(field => field.Name), Is.EquivalentTo(LeftAfterSeverity),
                "WHAT: the removal was not stored. WHY: the admin asked for it. HOW: store the list.");
        }

        [TestCase(TheChange.AddsAField)]
        [TestCase(TheChange.RemovesAField)]
        public async Task A_change_the_tracker_check_refuses_is_answered_with_the_tracker_s_words_and_nothing_is_stored(TheChange change)
        {
            const string Reason = "Jira knows no field 'fixVersionz'.";
            var before = await installation.Read();
            IReadOnlyList<AdditionalFieldDefinition> wanted = change == TheChange.AddsAField
                ? [.. before.Fields, AdditionalFieldsInstallation.NewField("Fix Versions")]
                : [.. before.Fields.Where(field => field.DisplayName != "Caused by")];
            installation.TheTrackerRefuses(Reason);

            var outcome = await installation.Set(wanted, before.ConcurrencyToken, startUpdates: true);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.EqualTo(new AdditionalFieldsOutcome.NotAccepted(Reason)), $"WHAT: a refused check answered {outcome}. WHY: the admin must learn what the tracker said. HOW: check before storing and pass its message on.");
            Assert.That(installation.TheFieldsTheTrackerWasAskedAbout, Is.EquivalentTo(wanted.Select(field => field.DisplayName)),
                "WHAT: the tracker was not asked about the wanted fields. WHY: a mistyped reference would be stored unnoticed. HOW: check the connection carrying the wanted list.");
            Assert.That(installation.Stored().Token, Is.EqualTo(before.ConcurrencyToken), "WHAT: something was stored although the tracker refused, even though the connector saved during its check. WHY: half a change must not persist. HOW: check a detached copy.");
            Assert.That(installation.UpdatesAskedFor, Is.Empty, "WHAT: a refused save started updates. WHY: nothing changed. HOW: publish only after a stored save.");
        }

        [Test]
        public async Task A_stored_secret_that_cannot_be_read_is_reported_without_asking_the_tracker()
        {
            var before = await installation.Read();
            await installation.LoseTheKeyOfTheApiToken();
            var current = await installation.Read();

            var outcome = await installation.Set([.. before.Fields, AdditionalFieldsInstallation.NewField("Fix Versions")], current.ConcurrencyToken);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.NotAccepted>(), $"WHAT: a save with an unreadable secret answered {outcome}. WHY: the tracker would call it an expired token. HOW: look for unreadable secrets before the check.");
            Assert.That((outcome as AdditionalFieldsOutcome.NotAccepted)?.Message, Does.Contain(AdditionalFieldsInstallation.ApiToken),
                "WHAT: the message does not name the secret. WHY: the admin must know which one to enter again. HOW: name the field.");
            Assert.That(installation.TheFieldsTheTrackerWasAskedAbout, Is.Null, "WHAT: the tracker was called with a secret that cannot be read. WHY: it would refuse for the wrong reason. HOW: stop first.");
        }

        [Test]
        public async Task A_field_only_a_write_back_mapping_writes_to_cannot_be_removed()
        {
            await installation.WriteBackInto(AdditionalFieldsInstallation.CausedById);

            await ThenRemovingCausedByIsRefusedNaming("write-back");
        }

        [Test]
        public async Task A_refused_removal_names_the_level_default_the_unit_and_the_write_back_mapping_that_use_the_field()
        {
            await installation.SaveTheTeamsEstimationDefault(AdditionalFieldsInstallation.CausedById);
            await installation.LetPaymentsEstimateIn(AdditionalFieldsInstallation.CausedById);
            await installation.WriteBackInto(AdditionalFieldsInstallation.CausedById);

            await ThenRemovingCausedByIsRefusedNaming("Teams' Estimation", "Payments", "write-back");
        }

        [Test]
        public async Task Reading_and_saving_the_fields_of_an_unknown_connection_is_answered_as_not_found()
        {
            var read = await installation.ReadOf(987654);
            var saved = await installation.SetOn(987654, [], Guid.NewGuid(), startUpdates: false);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read, Is.InstanceOf<AdditionalFieldsOutcome.ConnectionNotFound>(), $"WHAT: reading an unknown connection answered {read}. WHY: a removed connection has no fields, not an empty list. HOW: answer not found.");
            Assert.That(saved, Is.InstanceOf<AdditionalFieldsOutcome.ConnectionNotFound>(), $"WHAT: saving an unknown connection answered {saved}. WHY: nothing can be stored on it. HOW: answer not found.");
        }

        [Test]
        public async Task Reading_answers_the_stored_fields_with_the_connection_s_version_and_writes_nothing()
        {
            AdditionalFieldsOutcome.Read? read = null;

            var writes = await installation.WritesDuring(async () => read = await installation.Read());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read!.Fields.Select(AdditionalFieldsInstallation.Describe), Is.EquivalentTo(installation.Stored().Fields), "WHAT: the read answers other fields than the stored ones. WHY: the next save sends this list back. HOW: answer the connection's fields.");
            Assert.That(read.ConcurrencyToken, Is.EqualTo(installation.Stored().Token), "WHAT: the read answers another version. WHY: the next save would be refused. HOW: answer the connection's version.");
            Assert.That((writes.StatementsThatWrote.Count, writes.TheFileChanged), Is.EqualTo((0, false)), "WHAT: a read wrote. WHY: opening the tab changes nothing. HOW: only read.");
        }

        private async Task ThenRemovingCausedByIsRefusedNaming(params string[] users)
        {
            var before = await installation.Read();

            var outcome = await installation.Set([.. before.Fields.Where(field => field.DisplayName != "Caused by")], before.ConcurrencyToken);

            var refusal = (outcome as AdditionalFieldsOutcome.InUse)?.Refusal;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(refusal, Does.StartWith("\"Caused by\" cannot be removed.").And.EndWith("Nothing was saved."),
                $"WHAT: removing a used field answered {outcome}. WHY: whoever reads or writes it would point at nothing. HOW: refuse and say so.");
            foreach (var user in users)
            {
                Assert.That(refusal, Does.Contain(user).IgnoreCase, $"WHAT: the refusal reads '{refusal}'. WHY: the admin must learn where the field is used. HOW: name {user}.");
            }

            Assert.That(installation.Stored().Fields.Select(field => field.Name), Does.Contain("Caused by"), "WHAT: the refused save removed the field. WHY: a refused save writes nothing. HOW: refuse before storing.");
        }

        private static AdditionalFieldsOutcome.Saved ThenItIsSaved(AdditionalFieldsOutcome outcome)
        {
            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.Saved>(), $"WHAT: the save answered {outcome}. WHY: nothing stands against it. HOW: store the fields.");
            return (AdditionalFieldsOutcome.Saved)outcome;
        }
    }

    public sealed record FieldSeen(int Id, string Name, string Reference, bool IsPredefined);

    public sealed record StoredFields(IReadOnlyList<FieldSeen> Fields, Guid Token)
    {
        public int IdOf(string name) => Fields.FirstOrDefault(field => field.Name == name)?.Id ?? 0;
    }

    /// <summary>
    /// "Jira prod" holds Story Points, Caused by and the tracker's own Flagged; the Teams Payments and Checkout and the
    /// Portfolio Roadmap read through it. Team Harbor reads through another connection, and "Jira sandbox", with the
    /// field Severity, is read by nobody.
    /// </summary>
    public sealed class AdditionalFieldsInstallation : IDisposable
    {
        public const string Jira = "Jira prod";

        public const string Sandbox = "Jira sandbox";

        public const string ApiToken = "ApiToken";

        public const int StoryPointsId = 601;

        public const int CausedById = 602;

        public const int FlaggedId = 603;

        public const int SandboxFieldId = 700;

        private const string LostSecret = "written-with-a-lost-key";

        private readonly ServicePortHarness harness;

        private readonly FetchChangesSeen fetchChanges = new();

        private string? trackerRefusal;

        private bool premium = true;

        public AdditionalFieldsInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
            var crypto = new Mock<ICryptoService>();
            crypto.Setup(service => service.Encrypt(It.IsAny<string>())).Returns<string>(plain => plain);
            crypto.Setup(service => service.Decrypt(It.IsAny<string>())).Returns<string>(cipher => cipher);
            crypto.Setup(service => service.Read(It.IsAny<string>())).Returns<string>(stored => new SecretReadResult(
                stored == LostSecret ? SecretState.Unreadable : SecretState.LegacyPlaintext, stored, null));

            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => licence.Object);
                services.AddSingleton(crypto.Object);
                services.AddScoped(_ => Mock.Of<IPredefinedAdditionalFields>(fields => fields.For(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>()));
                services.AddScoped(ATracker);
                services.AddSingleton<IDomainEventHandler<ConnectionFetchShapeChanged>>(fetchChanges);
            });
            queue.RunIn(harness.NewScope);
        }

        public IReadOnlyList<ConnectionFetchShapeChanged> UpdatesAskedFor => fetchChanges.Seen;

        public IReadOnlyList<string>? TheFieldsTheTrackerWasAskedAbout { get; private set; }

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
                var jira = AConnection(Jira, Field(StoryPointsId, "Story Points"), Field(CausedById, "Caused by"), Field(FlaggedId, "Flagged", isPredefined: true));
                jira.Options.Add(new WorkTrackingSystemConnectionOption { Key = ApiToken, Value = "a-token", IsSecret = true });
                var other = AConnection("Jira other");
                var sandbox = AConnection(Sandbox, Field(SandboxFieldId, "Severity"));
                context.WorkTrackingSystemConnections.AddRange(jira, other, sandbox);
                await context.SaveChangesAsync();

                context.Teams.AddRange(ATeam("Payments", jira.Id), ATeam("Checkout", jira.Id), ATeam("Harbor", other.Id));
                context.Portfolios.Add(new Portfolio
                {
                    Name = "Roadmap",
                    WorkTrackingSystemConnectionId = jira.Id,
                    DataRetrievalValue = "project = ROADMAP",
                    WorkItemTypes = ["Epic"],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                });
                await context.SaveChangesAsync();
            }
        }

        public static FieldSeen Describe(int id, string name)
            => new(id, name, $"customfield_{name.Replace(" ", string.Empty, StringComparison.Ordinal)}", id == FlaggedId);

        public static FieldSeen Describe(AdditionalFieldDefinition field) => new(field.Id, field.DisplayName, field.Reference, field.IsPredefined);

        public static AdditionalFieldDefinition NewField(string name) => Field(-1, name);

        public static AdditionalFieldDefinition Copy(AdditionalFieldDefinition field)
            => new() { Id = field.Id, DisplayName = field.DisplayName, Reference = field.Reference, IsPredefined = field.IsPredefined };

        public void EndPremium() => premium = false;

        public void TheTrackerRefuses(string reason) => trackerRefusal = reason;

        /// <summary>The connection holds Flagged and exactly these fields of the admin's own.</summary>
        public async Task HoldOnly(params string[] names)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await context.WorkTrackingSystemConnections.Include(candidate => candidate.AdditionalFieldDefinitions).SingleAsync(candidate => candidate.Name == Jira);
            connection.AdditionalFieldDefinitions.RemoveAll(field => !field.IsPredefined && !names.Contains(field.DisplayName));
            connection.AdditionalFieldDefinitions.AddRange(names
                .Where(name => connection.AdditionalFieldDefinitions.TrueForAll(field => field.DisplayName != name))
                .Select(name => Field(0, name)));
            await context.SaveChangesAsync();
        }

        public async Task LoseTheKeyOfTheApiToken()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await context.WorkTrackingSystemConnections.Include(candidate => candidate.Options).SingleAsync(candidate => candidate.Name == Jira);
            connection.Options.Single(option => option.Key == ApiToken).Value = LostSecret;
            await context.SaveChangesAsync();
        }

        public async Task WriteBackInto(int fieldId)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await context.WorkTrackingSystemConnections.Include(candidate => candidate.WriteBackMappingDefinitions).SingleAsync(candidate => candidate.Name == Jira);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AdditionalFieldDefinitionId = fieldId, AppliesTo = WriteBackAppliesTo.Team });
            await context.SaveChangesAsync();
        }

        public async Task LetPaymentsEstimateIn(int fieldId)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = await context.Teams.SingleAsync(candidate => candidate.Name == "Payments");
            team.OwnEstimation(new EstimationBundle(fieldId, "points", false, []));
            await context.SaveChangesAsync();
        }

        public async Task SaveTheTeamsEstimationDefault(int fieldId)
        {
            var version = await VersionOfTheTeamsDefaults();
            using var scope = harness.NewScope();
            var edit = new LevelDefaultsEdit(new Dictionary<SharedSetting, LevelDefaultValue>
            {
                [SharedSetting.Estimation] = new LevelDefaultValue.OfEstimation(new EstimationBundle(fieldId, "points", false, [])),
            });
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>()
                .Set(ConnectionId(Jira), LevelId.Team, edit, version, false, CancellationToken.None);
            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.Done>(), $"the Teams' estimation default must be saved before the scenario's step; the save answered {outcome}");
        }

        public async Task<Guid?> VersionOfTheTeamsDefaults()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Read(ConnectionId(Jira), CancellationToken.None);
            return ((LevelDefaultsRead.Found)read).Levels.Single(level => level.Level == LevelId.Team).Version;
        }

        public async Task<AdditionalFieldsOutcome.Read> Read()
        {
            var outcome = await ReadOf(ConnectionId(Jira));
            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.Read>(), $"WHAT: reading the fields answered {outcome}. WHY: every change starts from the stored list. HOW: answer the fields and the version.");
            return (AdditionalFieldsOutcome.Read)outcome;
        }

        public async Task<AdditionalFieldsOutcome> ReadOf(int connectionId)
        {
            using var scope = harness.NewScope();
            return await ThePort(scope).Read(connectionId, CancellationToken.None);
        }

        public Task<AdditionalFieldsOutcome> Set(IReadOnlyList<AdditionalFieldDefinition> fields, Guid token, bool startUpdates = false, string connection = Jira)
            => SetOn(ConnectionId(connection), fields, token, startUpdates);

        public async Task<AdditionalFieldsOutcome> SetOn(int connectionId, IReadOnlyList<AdditionalFieldDefinition> fields, Guid token, bool startUpdates)
        {
            using var scope = harness.NewScope();
            return await ThePort(scope).Set(connectionId, [.. fields.Select(Copy)], token, startUpdates, CancellationToken.None);
        }

        public Task<WritesSeen> WritesDuring(Func<Task> step) => harness.Writes.DuringAsync(step);

        public StoredFields Stored(string connection = Jira)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(candidate => candidate.AdditionalFieldDefinitions)
                .Single(candidate => candidate.Name == connection);
            return new StoredFields([.. stored.AdditionalFieldDefinitions.Select(Describe)], stored.ConcurrencyToken);
        }

        public int ConnectionId(string connection)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.AsNoTracking().Single(candidate => candidate.Name == connection).Id;
        }

        public List<int> TeamIds(params string[] names)
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.AsNoTracking().Where(team => names.Contains(team.Name)).Select(team => team.Id)];
        }

        public List<int> PortfolioIds(params string[] names)
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.AsNoTracking().Where(portfolio => names.Contains(portfolio.Name)).Select(portfolio => portfolio.Id)];
        }

        private static IAdditionalFieldsAdministration ThePort(IServiceScope scope)
        {
            var port = scope.ServiceProvider.GetService<IAdditionalFieldsAdministration>();
            Assert.That(port, Is.Not.Null, "WHAT: nothing reads or saves a connection's Additional Fields on their own. WHY: they are edited apart from the connection. HOW: register the additional fields administration in Organisation set-up.");
            return port!;
        }

        // Saves through the scenario's database while it checks, as a connector that renews a token does.
        private IWorkTrackingConnectorFactory ATracker(IServiceProvider services)
        {
            var context = services.GetRequiredService<LighthouseAppContext>();
            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(tracker => tracker.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            connector.Setup(tracker => tracker.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns<WorkTrackingSystemConnection>(async checkedConnection =>
                {
                    TheFieldsTheTrackerWasAskedAbout = [.. checkedConnection.AdditionalFieldDefinitions.Select(field => field.DisplayName)];
                    await context.SaveChangesAsync();
                    return trackerRefusal is null
                        ? ConnectionValidationResult.Success()
                        : ConnectionValidationResult.Failure("field_not_found", trackerRefusal);
                });
            return Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object);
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

        private sealed class FetchChangesSeen : IDomainEventHandler<ConnectionFetchShapeChanged>
        {
            private readonly List<ConnectionFetchShapeChanged> seen = [];

            public IReadOnlyList<ConnectionFetchShapeChanged> Seen => seen;

            public Task HandleAsync(ConnectionFetchShapeChanged domainEvent, CancellationToken cancellationToken)
            {
                seen.Add(domainEvent);
                return Task.CompletedTask;
            }
        }
    }
}
