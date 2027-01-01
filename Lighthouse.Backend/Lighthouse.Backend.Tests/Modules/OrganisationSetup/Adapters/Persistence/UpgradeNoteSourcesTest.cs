using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// The upgrade wrote one row per item, losing unit and Delivery left. The notes show one line per item and losing
    /// unit, by item and then by losing unit, each naming the Deliveries it left in alphabetical order. Of the units,
    /// they show those that read no item types.
    /// </summary>
    public class UpgradeNoteSourcesTest : RepositoryAdapterFixture
    {
        private static readonly string[] ByItemThenLosingUnit = ["A-1 lost by Alpha", "A-1 lost by Beta", "B-2 lost by Zeta"];

        private static readonly string[] BothDeliveriesInOrder = ["Autumn", "Spring"];

        [Test]
        public async Task Only_the_units_that_read_no_types_are_listed_each_with_its_level_and_connection()
        {
            var jira = new WorkTrackingSystemConnection { Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira };
            DatabaseContext.WorkTrackingSystemConnections.Add(jira);
            await DatabaseContext.SaveChangesAsync();
            var atlantic = new Team { Name = "Atlantic", WorkTrackingSystemConnectionId = jira.Id, NeedsItemTypes = true };
            var growth = new Portfolio { Name = "Growth", WorkTrackingSystemConnectionId = jira.Id, NeedsItemTypes = true };
            DatabaseContext.Teams.AddRange(atlantic, new Team { Name = "Baltic", WorkTrackingSystemConnectionId = jira.Id });
            DatabaseContext.Portfolios.AddRange(growth, new Portfolio { Name = "Payments", WorkTrackingSystemConnectionId = jira.Id });
            await DatabaseContext.SaveChangesAsync();

            var units = await new UpgradeNoteSources(AFreshContext()).UnitsReadingNoTypes(CancellationToken.None);

            Assert.That(units, Is.EqualTo(new[]
            {
                new UnitReadingNoTypes(LevelId.Team, atlantic.Id, "Atlantic", jira.Id),
                new UnitReadingNoTypes(LevelId.Portfolio, growth.Id, "Growth", jira.Id),
            }));
        }

        [Test]
        public async Task Each_item_and_losing_unit_is_one_note_in_order_naming_the_Deliveries_it_left()
        {
            DatabaseContext.ItemsMovedAtUpgrade.AddRange(
                ARow(2, "B-2", 9, "Zeta", "Spring"),
                ARow(2, "B-2", 9, "Zeta", "Autumn"),
                ARow(1, "A-1", 5, "Beta", null),
                ARow(1, "A-1", 4, "Alpha", null));
            await DatabaseContext.SaveChangesAsync();

            var notes = await new UpgradeNoteSources(AFreshContext()).MovedItems(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notes.Select(note => $"{note.ReferenceId} lost by {note.LostByName}"), Is.EqualTo(ByItemThenLosingUnit));
                Assert.That(notes[2].LeftDeliveries, Is.EqualTo(BothDeliveriesInOrder));
                Assert.That(notes[0].LeftDeliveries, Is.Empty);
                Assert.That(notes[2].HolderName, Is.EqualTo("Atlas"));
            }
        }

        private static ItemMovedAtUpgradeRecord ARow(int itemId, string referenceId, int lostById, string lostByName, string? deliveryLeft)
            => new()
            {
                ItemId = itemId,
                ItemReferenceId = referenceId,
                ItemName = referenceId,
                LostByUnitId = lostById,
                LostByName = lostByName,
                HolderUnitId = 1,
                HolderName = "Atlas",
                LeftDeliveryId = deliveryLeft is null ? null : 100 + deliveryLeft.Length,
                LeftDeliveryName = deliveryLeft,
            };
    }
}
