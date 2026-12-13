using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.OneKindOfUnit
{
    /// <summary>
    /// An upper unit whose settings now ask its tracker a different question gives up every item it had, the same way
    /// a refresh gives up an item its query no longer returns: the item leaves the unit's list and its active
    /// Deliveries, its archived Deliveries keep it, and another upper unit whose query returns it takes it over.
    /// </summary>
    [TestFixture]
    public class UpperUnitStartsOverTest
    {
        private const string Payments = "Payments";

        private const string Growth = "Growth";

        private ServicePortHarness harness = null!;

        private ItemHolderWorld world = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            world = new ItemHolderWorld();
            harness = new ServicePortHarness(world.Register);
            world.UseScopesOf(harness.NewScope);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task An_upper_unit_that_starts_over_lets_go_of_every_item_and_its_active_Deliveries_lose_them()
        {
            var units = world.GivenUpperUnits(
                (Payments, [new QueriedItem("CHK-1", "Checkout"), new QueriedItem("CHK-2", "Dark mode")]),
                (Growth, [new QueriedItem("CHK-1", "Checkout")]));
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);
            await world.GivenTheUpperUnitWasRefreshed(units[Growth]);
            var spring = world.GivenADelivery(units[Payments], "Spring release", archived: false, "CHK-1", "CHK-2");
            var winter = world.GivenADelivery(units[Payments], "Winter release", archived: true, "CHK-1", "CHK-2");

            await WhenTheUpperUnitStartsOver(units[Payments]);
            await world.WhenTheUpperUnitIsRefreshed(units[Growth]);

            using (Assert.EnterMultipleScope())
            {
                await world.ThenTheUpperUnitLists(units[Payments]);
                world.ThenTheDeliveryHolds(spring);
                world.ThenTheDeliveryHolds(winter, "CHK-1", "CHK-2");
                await world.ThenTheUpperUnitLists(units[Growth], "CHK-1 Checkout");
            }
        }

        private async Task WhenTheUpperUnitStartsOver(int upperUnit)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetById(upperUnit)!;
            await scope.ServiceProvider.GetRequiredService<IUpperUnitStartsOver>().LetGoOfEveryItem(stored);
        }
    }
}
