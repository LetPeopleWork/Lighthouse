using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    [Category("epic-6400-fast-with-many-features")]
    [Category("slice-04")]
    public class FeatureListRowsTest
    {
        private static readonly DateTimeOffset Now = new(2026, 10, 24, 9, 0, 0, TimeSpan.Zero);

        private static readonly string[] OnlyStrategy = ["Strategy"];

        private static readonly string[] BothPortfolios = ["Platform", "Strategy"];

        private static readonly string[] OnlyCheckout = ["NW-1"];

        private Mock<IBlockedItemService> blockedMock = null!;
        private Portfolio platform = null!;
        private Portfolio strategy = null!;
        private Feature checkout = null!;

        [SetUp]
        public void SetUp()
        {
            platform = new Portfolio { Id = 1, Name = "Platform" };
            strategy = new Portfolio { Id = 2, Name = "Strategy" };

            checkout = new Feature(new WorkItemBase { ReferenceId = "NW-1", Name = "Checkout redesign", State = "In Progress", StateCategory = StateCategories.Doing })
            {
                Id = 1,
            };
            checkout.UpperUnits.Add(platform);
            checkout.UpperUnits.Add(strategy);

            blockedMock = new Mock<IBlockedItemService>();
        }

        [Test]
        public async Task A_Feature_held_by_two_Portfolios_is_blocked_when_only_one_of_them_blocks_it()
        {
            blockedMock.Setup(blocked => blocked.IsBlocked(checkout, strategy)).Returns(true);

            var list = await TheRows().Of(ARead(FeatureMoveVerdict.Allowed));

            Assert.That(list.Features.Single().IsBlocked, Is.True);
        }

        [Test]
        public async Task A_row_names_the_Portfolios_that_stand_in_the_way_of_moving_it()
        {
            var refused = new FeatureMoveVerdict(false, FeatureMoveVerdict.NoWriteOnEveryPortfolio, [strategy]);

            var list = await TheRows().Of(ARead(refused));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.Features.Single().CanMove, Is.False);
                Assert.That(list.Features.Single().BlockingPortfolios.Select(portfolio => portfolio.Name), Is.EqualTo(OnlyStrategy));
            }
        }

        [Test]
        public async Task The_list_carries_the_active_work_and_the_items_held_elsewhere_it_was_read_with()
        {
            var read = ARead(FeatureMoveVerdict.Allowed) with
            {
                ActiveWork = [new LeafUnitAtWork(3, OnlyCheckout)],
                HeldElsewhere = [new ItemHeldElsewhere("NW-7", "Orbit")],
            };

            var list = await TheRows().Of(read);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.ActiveWork.Single().TeamId, Is.EqualTo(3));
                Assert.That(list.ActiveWork.Single().FeatureReferenceIds, Is.EqualTo(OnlyCheckout));
                Assert.That(list.HeldElsewhere, Is.EqualTo(new List<ItemHeldElsewhere> { new("NW-7", "Orbit") }));
            }
        }

        [Test]
        public async Task A_row_sums_the_work_of_each_Team_over_every_entry_the_Team_has_on_it()
        {
            checkout.FeatureWork.Add(new FeatureWork { TeamId = 3, RemainingWorkItems = 2, TotalWorkItems = 5 });
            checkout.FeatureWork.Add(new FeatureWork { TeamId = 3, RemainingWorkItems = 4, TotalWorkItems = 6 });

            var row = (await TheRows().Of(ARead(FeatureMoveVerdict.Allowed))).Features.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.RemainingWork, Is.EqualTo(new Dictionary<int, int> { [3] = 6 }));
                Assert.That(row.TotalWork, Is.EqualTo(new Dictionary<int, int> { [3] = 11 }));
            }
        }

        [Test]
        public async Task A_row_names_the_readable_Portfolios_that_hold_it()
        {
            var row = (await TheRows().Of(ARead(FeatureMoveVerdict.Allowed))).Features.Single();

            Assert.That(row.Projects.Select(project => project.Name), Is.EqualTo(BothPortfolios));
        }

        [Test]
        public async Task The_list_carries_the_parents_it_was_read_with()
        {
            var read = ARead(FeatureMoveVerdict.Allowed) with { Parents = [new FeatureParent("NW-0", "Checkout epic", "https://tracker/NW-0", [1])] };

            var list = await TheRows().Of(read);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.Parents.Single().ReferenceId, Is.EqualTo("NW-0"));
                Assert.That(list.Parents.Single().Name, Is.EqualTo("Checkout epic"));
            }
        }

        private FeatureListRows TheRows()
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            return new FeatureListRows(blackouts.Object, blockedMock.Object, new FakeLighthouseClock(Now), new ForecastsArrangedForTheFeatures(checkout), UnitsOfTheTeams.Of([]));
        }

        private FeatureListRead ARead(FeatureMoveVerdict verdict)
            => new(
                [checkout],
                [1, 2],
                new Dictionary<int, int> { [1] = 1 },
                new Dictionary<int, FeatureMoveVerdict> { [1] = verdict },
                new DependenciesAsRead([], [1, 2], []),
                [],
                [],
                [],
                teamIds => Task.FromResult(teamIds.ToHashSet()));
    }
}
