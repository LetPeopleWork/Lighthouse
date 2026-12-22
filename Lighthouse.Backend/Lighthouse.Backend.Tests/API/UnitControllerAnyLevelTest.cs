using Lighthouse.Backend.API;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>The unit routes answer for a unit on any level above the leaf units, and a level nobody holds finds no unit.</summary>
    [TestFixture]
    public class UnitControllerAnyLevelTest
    {
        private const int Number = 9;

        private Mock<IFeatureListService> lists = null!;
        private Mock<IUnitReader> units = null!;
        private UnitController subject = null!;

        [SetUp]
        public void SetUp()
        {
            lists = new Mock<IFeatureListService>();
            units = new Mock<IUnitReader>();
            var noList = new FeatureListRead([], [], new Dictionary<int, int>(), new Dictionary<int, FeatureMoveVerdict>(), new DependenciesAsRead([], [], []),
                new List<FeatureParent>(), new List<LeafUnitAtWork>(), new List<ItemHeldElsewhere>(), teamIds => Task.FromResult(teamIds.ToHashSet()));
            lists.Setup(service => service.ForLeafUnitAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(noList);
            lists.Setup(service => service.ForUpperUnitAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(noList);
            var rows = new FeatureListRows(Mock.Of<IBlackoutPeriodService>(), Mock.Of<IBlockedItemService>(), new FakeLighthouseClock(DateTimeOffset.UtcNow), new ForecastsArrangedForTheFeatures(), UnitsOfTheTeams.Of([]));
            subject = new UnitController(null!, null!, units.Object, null!, lists.Object, rows)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            };
        }

        [Test]
        public async Task The_items_of_an_upper_unit_above_the_second_level_are_read_from_that_unit()
        {
            units.Setup(reader => reader.Exists(new UnitId(new LevelId(3), Number))).Returns(true);

            var answer = await subject.Items(3, Number);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>(), "An upper unit on the third level has a list of items.");
                lists.Verify(service => service.ForUpperUnitAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), Number, It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task The_items_of_a_leaf_unit_are_read_from_that_team()
        {
            lists.Setup(service => service.LeafUnitExists(Number)).Returns(true);

            var answer = await subject.Items(1, Number);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>());
                lists.Verify(service => service.ForLeafUnitAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), Number, It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task On_a_level_nobody_holds_there_are_no_items_even_where_a_team_and_a_unit_hold_the_number()
        {
            lists.Setup(service => service.LeafUnitExists(Number)).Returns(true);
            units.Setup(reader => reader.Exists(It.IsAny<UnitId>())).Returns(true);

            var answer = await subject.Items(0, Number);

            Assert.That(answer.Result, Is.InstanceOf<NotFoundResult>(), "Level 0 holds no unit, so no list is read for it.");
        }

        [Test]
        public async Task A_delete_on_a_level_nobody_holds_is_not_found()
        {
            units.Setup(reader => reader.Exists(It.IsAny<UnitId>())).Returns(true);

            var answer = await subject.Delete(0, Number, CancellationToken.None);

            Assert.That(answer, Is.InstanceOf<NotFoundResult>(), "Level 0 is neither the leaf level nor an upper level, so neither set of routes answers.");
        }

        [Test]
        public void The_size_of_a_leaf_unit_is_not_found_because_only_upper_units_have_one()
        {
            // The upper endpoints are absent: a leaf unit that reached them would fail instead of answering not found.
            var answer = subject.Size(1, Number);

            Assert.That(answer.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task A_create_with_no_body_read_is_not_found()
        {
            var collection = new UnitsController(null!, null!, null!);

            var answer = await collection.Create(3, default, CancellationToken.None);

            Assert.That(answer, Is.InstanceOf<NotFoundResult>(), "The binder reads no body for a level the organization does not hold, so nothing is created.");
        }

        [TestCase(2, true)]
        [TestCase(3, false)]
        public async Task Without_the_structure_only_the_level_above_the_leaf_units_is_held(int level, bool held)
        {
            Assert.That(await ((IOrganisationStructureQuery?)null).HoldsTheUpperLevel(new LevelId(level), CancellationToken.None), Is.EqualTo(held));
        }
    }
}
