using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>The rows of items held on a level above the one right above the Teams take their date, reasons and progress from the items below them.</summary>
    [TestFixture]
    public class FeatureListRowsAboveTheTeamsTest
    {
        private static readonly DateTimeOffset Now = new(2026, 10, 24, 9, 0, 0, TimeSpan.Zero);

        private static readonly Team Comet = new() { Id = 3, Name = "Comet" };

        private Mock<IUpperItemOutlookReader> upperItems = null!;

        private Feature change = null!;

        private Feature epic = null!;

        [SetUp]
        public void AChangeAboveTheTeamsAndAnEpicRightAboveThem()
        {
            var program = new Portfolio { Id = 10, Name = "Program" };
            program.PlaceOnUpperLevel(LevelId.FromNumber(3));
            var initiative = new Portfolio { Id = 11, Name = "Initiative" };

            change = AFeature(1);
            change.UpperUnits.Add(program);
            epic = AFeature(2, work: (3, 2, 5));
            epic.UpperUnits.Add(initiative);

            upperItems = new Mock<IUpperItemOutlookReader>();
            upperItems.Setup(reader => reader.OutlookOfEach(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => ids.ToDictionary(
                    id => id,
                    id => new UpperItemOutlook(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(3)]), null, 4, 1, 0, [])));
        }

        [Test]
        public async Task A_Change_above_the_Teams_shows_the_reasons_and_progress_of_its_items_and_names_their_Teams()
        {
            var list = await TheRows(upperItems.Object).Of(ARead(change));

            var row = list.Features.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((row.ProgressDone, row.ProgressTotal), Is.EqualTo((1, 4)));
                Assert.That(row.TeamsWithoutForecast, Is.EqualTo(new List<string> { "Comet" }), "Comet holds no work on the Change itself, so only its reasons name it.");
                Assert.That(row.OutlookReasons.Select(reason => reason.Kind), Is.EqualTo(new List<string> { "TeamHasNoForecast" }));
                Assert.That(row.Forecasts, Is.Empty);
            }
        }

        [Test]
        public async Task An_Epic_right_above_the_Teams_is_read_from_its_own_work_and_the_reader_is_not_asked()
        {
            var list = await TheRows(upperItems.Object).Of(ARead(epic));

            var row = list.Features.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((row.ProgressDone, row.ProgressTotal), Is.EqualTo((3, 5)));
                Assert.That(row.TeamsWithoutForecast, Is.EqualTo(new List<string> { "Comet" }));
                upperItems.Verify(reader => reader.OutlookOfEach(It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
            }
        }

        [Test]
        public async Task Without_a_reader_of_upper_items_the_rows_are_still_built_from_their_own_work()
        {
            var list = await TheRows(null).Of(ARead(change));

            Assert.That((list.Features.Single().ProgressDone, list.Features.Single().ProgressTotal), Is.EqualTo((0, 0)));
        }

        private FeatureListRows TheRows(IUpperItemOutlookReader? reader)
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            return new FeatureListRows(blackouts.Object, Mock.Of<IBlockedItemService>(), new FakeLighthouseClock(Now), new ForecastsArrangedForTheFeatures(change, epic), UnitsOfTheTeams.Of([Comet]), reader);
        }

        private static FeatureListRead ARead(Feature item)
            => new(
                [item],
                [10, 11],
                new Dictionary<int, int> { [item.Id] = 1 },
                new Dictionary<int, FeatureMoveVerdict> { [item.Id] = FeatureMoveVerdict.Allowed },
                new DependenciesAsRead([], [10, 11], []),
                [],
                [],
                [],
                teamIds => Task.FromResult(teamIds.ToHashSet()));
    }
}
