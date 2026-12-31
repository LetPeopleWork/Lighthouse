using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Collections.Concurrent;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class UpdateTaskLevelTest
    {
        private const int SharedNumber = 4;
        private const int UnitRightAboveTheLeafUnits = 5;

        private readonly FakeLighthouseClock clock = new(new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero));

        private Mock<IUnitReader> units;

        [SetUp]
        public void Setup()
        {
            units = new Mock<IUnitReader>();
        }

        // A leaf unit and an upper unit can share a number, so the level has to come from the right one.
        [TestCase(UpdateType.Team, SharedNumber, 1)]
        [TestCase(UpdateType.Forecasts, SharedNumber, 3)]
        [TestCase(UpdateType.PortfolioDelete, SharedNumber, 3)]
        [TestCase(UpdateType.Features, UnitRightAboveTheLeafUnits, 2)]
        public void GetTasks_WorkAboutAUnit_SaysTheUnitsLevel(UpdateType work, int id, int level)
        {
            units.Setup(reader => reader.FindTeam(SharedNumber)).Returns(new Team { Id = SharedNumber, Name = "Zenith" });
            units.Setup(reader => reader.FindUpperUnit(SharedNumber)).Returns(AnUpperUnitOnLevel(SharedNumber, 3));
            units.Setup(reader => reader.FindUpperUnit(UnitRightAboveTheLeafUnits))
                .Returns(AnUpperUnitOnLevel(UnitRightAboveTheLeafUnits, 2));

            Assert.That(LevelOfTheQueued(work, id), Is.EqualTo(level));
        }

        [Test]
        public void GetTasks_WorkAboutAnUpperUnitThatIsGone_SaysNoLevel()
        {
            Assert.That(LevelOfTheQueued(UpdateType.PortfolioDelete, SharedNumber), Is.Null);
        }

        private static Portfolio AnUpperUnitOnLevel(int id, int level)
        {
            var unit = new Portfolio { Id = id, Name = $"Unit {id}" };
            unit.PlaceOnUpperLevel(LevelId.FromNumber(level));
            return unit;
        }

        private object? LevelOfTheQueued(UpdateType work, int id)
        {
            var statuses = new ConcurrentDictionary<UpdateKey, UpdateStatus>
            {
                [new UpdateKey(work, id)] = new UpdateStatus { UpdateType = work, Id = id, Status = UpdateProgress.Queued },
            };
            var subject = new UpdateController(
                new InProcessUpdateStatusStore(statuses, clock),
                new UpdateTaskNaming(units.Object),
                clock,
                Mock.Of<IUpdateQueueService>());

            var answer = (OkObjectResult?)subject.GetTasks().Result;
            var task = ((IEnumerable<UpdateController.UpdateTaskResponse>)answer!.Value!).Single();

            // Read by name, so that this compiles before the answer has a level.
            var level = typeof(UpdateController.UpdateTaskResponse).GetProperty("Level");
            Assert.That(level, Is.Not.Null,
                "A task in the list has to say the level of its unit, so that the list can use that level's word. " +
                "Add an optional Level to the task in the answer.");

            return level!.GetValue(task);
        }
    }
}
