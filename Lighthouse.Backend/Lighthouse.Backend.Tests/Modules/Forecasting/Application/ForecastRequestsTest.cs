using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    public class ForecastRequestsTest
    {
        private const int LeafUnit = 12;

        private static readonly string[] OneUnitForgottenThenQueued = ["forget 2:5", "trigger 5"];
        private static readonly string[] BothUnitsForgottenThenQueued = ["forget 2:1,3:2", "trigger 1", "trigger 2"];

        private Mock<IUnitReader> unitReaderMock = null!;
        private Mock<IFeatureWorkReader> featureWorkMock = null!;
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock = null!;
        private Mock<IForecastUpdater> forecastUpdaterMock = null!;
        private List<string> calls = null!;

        [SetUp]
        public void Setup()
        {
            unitReaderMock = new Mock<IUnitReader>();
            featureWorkMock = new Mock<IFeatureWorkReader>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            forecastUpdaterMock = new Mock<IForecastUpdater>();
            calls = [];

            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => calls.Add($"forget {string.Join(",", units.Select(unit => $"{unit.Level.ToNumber()}:{unit.Number}").Order())}"))
                .Returns(Task.CompletedTask);
            forecastUpdaterMock.Setup(x => x.TriggerImmediateUpdate(It.IsAny<int>())).Callback<int>(number => calls.Add($"trigger {number}"));
        }

        [Test]
        public async Task Ask_UpperUnit_ForgetsWhatWasConfirmedThenForecastsItNow()
        {
            var unit = GivenAnUpperUnit(2, 5);

            var requested = await Ask(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(requested, Is.EqualTo(1));
                Assert.That(calls, Is.EqualTo(OneUnitForgottenThenQueued));
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public async Task Ask_LeafUnit_ForgetsEveryUnitItWorksForOnItsOwnLevelThenForecastsEachNowAndSaysHowMany()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(LeafUnit))).Returns(true);
            GivenAnUpperUnit(2, 1);
            GivenAnUpperUnit(3, 2);
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(LeafUnit)).Returns([1, 2]);

            var requested = await Ask(UnitId.ForTeam(LeafUnit));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(requested, Is.EqualTo(2));
                Assert.That(calls, Is.EqualTo(BothUnitsForgottenThenQueued));
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public async Task Ask_LeafUnitThatWorksForNoUnit_SaysNoForecastWasQueued()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(LeafUnit))).Returns(true);
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(LeafUnit)).Returns([]);

            var requested = await Ask(UnitId.ForTeam(LeafUnit));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(requested, Is.Zero);
                forecastUpdaterMock.Verify(x => x.TriggerImmediateUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public async Task Ask_UnitDoesNotExist_AnswersNothingAndChangesNothing(int level)
        {
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(LeafUnit)).Returns([1]);

            var requested = await Ask(new UnitId(LevelId.FromNumber(level), LeafUnit));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(requested, Is.Null);
                Assert.That(calls, Is.Empty);
            }
        }

        private UnitId GivenAnUpperUnit(int level, int number)
        {
            var upperUnit = new Portfolio { Id = number };
            upperUnit.PlaceOnUpperLevel(LevelId.FromNumber(level));
            var unit = UnitId.Of(upperUnit);
            unitReaderMock.Setup(x => x.Exists(unit)).Returns(true);
            unitReaderMock.Setup(x => x.FindUpperUnit(number)).Returns(upperUnit);
            return unit;
        }

        private Task<int?> Ask(UnitId unit)
            => new ForecastRequests(unitReaderMock.Object, featureWorkMock.Object, fingerprintStoreMock.Object, forecastUpdaterMock.Object)
                .Ask(unit, CancellationToken.None);
    }
}
