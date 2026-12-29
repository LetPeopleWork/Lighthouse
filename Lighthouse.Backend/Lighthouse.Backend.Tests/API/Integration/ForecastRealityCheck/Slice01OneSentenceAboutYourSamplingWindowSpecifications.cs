using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.Integration.ForecastRealityCheck
{
    /// <summary>
    /// Step definitions for the sampling-window scenarios: the facts the verdict sentence is composed from, read
    /// off the answer.
    ///
    /// The Teams are the ones the stories name. Ocean Explorer finishes work every day and sits at 30
    /// days; Deep Current sits at 14; Coastal Survey finishes work in bursts, one day in five, which
    /// leaves every two-week window holding fewer than five days with finished work.
    /// </summary>
    public partial class Slice01OneSentenceAboutYourSamplingWindowTest : RealityCheckAtThePortTest
    {
        private const string Outside = "Outside";

        private const string WithinBand = "WithinBand";

        protected override bool AScenarioMayRunTheShippedEngine => true;

        // --- Given ---

        private int GivenOceanExplorerFinishingWorkEveryDay() => GivenATeamFinishingWorkEveryDay("Ocean Explorer", 30);

        private int GivenDeepCurrentSetToFourteenDays() => GivenATeamFinishingWorkEveryDay("Deep Current", 14);

        private int GivenATeamFinishingWorkEveryDay(string name, int samplingWindowDays)
        {
            var team = GivenATeam(name, samplingWindowDays);
            GivenTheTeamFinishedAWorkItemEveryDay(team);
            return team;
        }

        private void GivenTheForecastIsWorkedOutAsShipped() => Forecasts.RunAsShipped();

        /// <summary>The worked example from the stories: three of the fourteen-day window's four checks came in below the whole band.</summary>
        private void GivenTheFourteenDayWindowOverForecastInThreeOfItsFourChecks()
        {
            Forecasts.Check(14, 7, HeldUpTo.NoLevel);
            Forecasts.Check(14, 14, HeldUpTo.NoLevel);
            Forecasts.Check(14, 28, HeldUpTo.NoLevel);
            Forecasts.Check(14, 56, HeldUpTo.EightyFive);
        }

        private static void ThenSixteenChecksWereRunAndEveryOneCouldBeEvaluated(RealityCheckAnswer answer)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Cells, Has.Count.EqualTo(16));
                Assert.That(answer.Cells.Where(cell => !cell.IsSufficient), Is.Empty,
                    "this Team finishes work every day, so every check has plenty of history");
                Assert.That(answer.RunsEvaluated, Is.EqualTo(16));
            }
        }

        private static void ThenTheTeamsSettingIs(RealityCheckAnswer answer, int samplingWindowDays, string standing)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.CurrentSettingDays, Is.EqualTo(samplingWindowDays));
                Assert.That(answer.CurrentSettingWasTested, Is.True);
                Assert.That(answer.CurrentSettingStanding, Is.EqualTo(standing));
            }
        }

        // --- Then: which levels held ---

        private static void ThenEveryCheckScoredOneWorkItemForEachDayOfItsHorizon(RealityCheckAnswer answer)
        {
            var miscounted = answer.Cells
                .Where(cell => cell.ActualCompleted != cell.HorizonDays)
                .Select(cell => $"{cell.SamplingWindowDays}d/{cell.HorizonDays}d: actual {cell.ActualCompleted}")
                .ToList();

            Assert.That(miscounted, Is.Empty,
                "one Work Item was finished on each day, so a check scoring H days finds exactly H; one more means it scored a day outside its horizon");
        }

        private static void ThenEveryLevelOfEveryCheckForecastOneWorkItemForEachDayOfItsHorizon(RealityCheckAnswer answer)
        {
            var misforecast = answer.Cells
                .SelectMany(cell => ConfidenceLevels
                    .Where(level => cell.ForecastByLevel.GetValueOrDefault(level, -1) != cell.HorizonDays)
                    .Select(level => $"{cell.SamplingWindowDays}d/{cell.HorizonDays}d at {level}%: forecast {cell.ForecastByLevel.GetValueOrDefault(level, -1)}"))
                .ToList();

            Assert.That(misforecast, Is.Empty,
                "a history holding one Work Item on every one of its days forecasts exactly one per day of the horizon, at every level");
        }

        private static void ThenEveryLevelHeldInEveryCheck(RealityCheckAnswer answer)
        {
            var missed = answer.Cells
                .SelectMany(cell => ConfidenceLevels
                    .Where(level => !cell.HeldByLevel.GetValueOrDefault(level))
                    .Select(level => $"{cell.SamplingWindowDays}d/{cell.HorizonDays}d at {level}%"))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missed, Is.Empty, "the Team delivered exactly what every level forecast, so every level held");
                Assert.That(ConfidenceLevels.Select(level => answer.Coverage(level).HeldCount), Is.All.EqualTo(answer.Cells.Count),
                    "every level held in every one of the checks");
            }
        }

        private static void ThenEveryCheckLandedThisWay(RealityCheckAnswer answer, string outcome)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Cells.Select(cell => cell.Outcome), Is.All.EqualTo(outcome));
                Assert.That(answer.Cells, Is.Not.Empty);
            }
        }

        // --- Then: read-only ---

        private void ThenNothingAboutTheTeamChanged(int teamId, RealityCheckSeedSteps.TeamAsStored before)
        {
            Assert.That(WhatIsStoredFor(teamId), Is.EqualTo(before),
                "the check reads; it never writes a Team setting, a Work Item or anything else");
        }

        private (RealityCheckAnswer Answer, WritesSeen Writes) TheAnswerWatchingEveryWriteTo(int teamId)
        {
            RealityCheckAnswer? answer = null;
            var writes = DatabaseWrites.During(() => answer = TheAnswerTo(teamId));

            return (answer!, writes);
        }

        private static void ThenNothingWasWrittenToTheDatabase(WritesSeen writes)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(writes.StatementsThatWrote, Is.Empty, "the check sent a statement that writes");
                Assert.That(writes.TheFileChanged, Is.False,
                    "the database file changed while the check ran, so something wrote through a connection the counter cannot see");
            }
        }
    }
}
