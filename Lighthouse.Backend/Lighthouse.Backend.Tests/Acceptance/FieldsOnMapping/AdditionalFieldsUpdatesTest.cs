using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Tests.Acceptance.FieldsOnMapping
{
    /// <summary>Whom a fields save tells to update, on the installation the fields edit scenarios describe.</summary>
    [TestFixture]
    public class AdditionalFieldsUpdatesTest
    {
        private AdditionalFieldsInstallation installation = null!;

        public enum FieldEdit
        {
            Adds,
            Renames,
            ChangesAReference,
            Removes,
            Reorders,
        }

        [SetUp]
        public async Task TheInstallationHoldsAJiraConnection()
        {
            installation = new AdditionalFieldsInstallation();
            await installation.Seed();
        }

        [TearDown]
        public void TearDown() => installation.Dispose();

        [TestCase(FieldEdit.Adds)]
        [TestCase(FieldEdit.Renames)]
        [TestCase(FieldEdit.ChangesAReference)]
        [TestCase(FieldEdit.Removes)]
        public async Task Updating_now_tells_exactly_the_Teams_and_Portfolios_on_the_connection(FieldEdit edit)
        {
            await WhenTheAdminSaves(edit, startUpdates: true);

            Assert.That(installation.UpdatesAskedFor, Has.Count.EqualTo(1), "WHAT: the save did not ask for one round of updates. WHY: the changed field only fills in after an update. HOW: save through the connection save.");
            var asked = installation.UpdatesAskedFor[0];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(asked.TeamIds, Is.EquivalentTo(installation.TeamIds("Payments", "Checkout")), "WHAT: the wrong Teams update. WHY: only those on this connection read its fields. HOW: name them alone.");
            Assert.That(asked.PortfolioIds, Is.EquivalentTo(installation.PortfolioIds("Roadmap")), "WHAT: the wrong Portfolios update. WHY: only those on this connection read its fields. HOW: name them alone.");
        }

        [TestCase(FieldEdit.Adds, false, AdditionalFieldsInstallation.Jira)]
        [TestCase(FieldEdit.Reorders, true, AdditionalFieldsInstallation.Jira)]
        [TestCase(FieldEdit.Adds, true, AdditionalFieldsInstallation.Sandbox)]
        public async Task Save_only_a_new_order_and_a_connection_nobody_uses_are_stored_and_start_no_update(FieldEdit edit, bool startUpdates, string connection)
        {
            await WhenTheAdminSaves(edit, startUpdates, connection);

            Assert.That(installation.UpdatesAskedFor, Is.Empty, "WHAT: the save started updates. WHY: nobody asked for one, or nothing a unit fetches moved. HOW: publish only when asked and when the fetch moved.");
        }

        private async Task WhenTheAdminSaves(FieldEdit edit, bool startUpdates, string connection = AdditionalFieldsInstallation.Jira)
        {
            var read = await installation.ReadOf(installation.ConnectionId(connection)) as AdditionalFieldsOutcome.Read;
            Assert.That(read, Is.Not.Null, "WHAT: the fields could not be read. WHY: every change starts from the stored list. HOW: answer the fields and the version.");
            List<AdditionalFieldDefinition> fields = [.. read!.Fields.Select(AdditionalFieldsInstallation.Copy)];
            var own = fields.First(field => !field.IsPredefined);
            switch (edit)
            {
                case FieldEdit.Adds:
                    fields.Add(AdditionalFieldsInstallation.NewField("Fix Versions"));
                    break;
                case FieldEdit.Renames:
                    own.DisplayName = "Estimate";
                    break;
                case FieldEdit.ChangesAReference:
                    own.Reference = "customfield_estimate";
                    break;
                case FieldEdit.Removes:
                    fields.Remove(own);
                    break;
                case FieldEdit.Reorders:
                    fields.Reverse();
                    break;
            }

            var outcome = await installation.Set(fields, read.ConcurrencyToken, startUpdates, connection);

            Assert.That(outcome, Is.InstanceOf<AdditionalFieldsOutcome.Saved>(), $"WHAT: the save answered {outcome}. WHY: nothing stands against it. HOW: store the fields.");
        }
    }
}
