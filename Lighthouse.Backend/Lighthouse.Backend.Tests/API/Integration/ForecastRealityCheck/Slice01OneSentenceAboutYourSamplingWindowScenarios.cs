namespace Lighthouse.Backend.Tests.API.Integration.ForecastRealityCheck
{
    /// <summary>
    /// What only a stored history can show: the answer of the shipped engine, and that asking for it writes nothing.
    /// The grading of checks, windows and levels is proven on the policy and the service.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public partial class Slice01OneSentenceAboutYourSamplingWindowTest
    {
        // --- The check answers ---

        /// <summary>
        /// A Team that finishes exactly one Work Item every day leaves the shipped engine nothing to be unsure
        /// about: every level of every check forecasts one item for each day of the horizon, and the Team
        /// delivers exactly that. A check that scored one day more than its horizon, or learned from a day it
        /// is also scored on, reads this steady Team as beating every forecast it was ever given.
        /// </summary>
        [Test]
        public void A_Team_finishing_one_Work_Item_every_day_delivers_exactly_what_every_level_of_every_check_forecast()
        {
            var oceanExplorer = GivenOceanExplorerFinishingWorkEveryDay();
            GivenTheForecastIsWorkedOutAsShipped();

            var answer = TheAnswerTo(oceanExplorer);

            using (Assert.EnterMultipleScope())
            {
                ThenSixteenChecksWereRunAndEveryOneCouldBeEvaluated(answer);
                ThenEveryCheckScoredOneWorkItemForEachDayOfItsHorizon(answer);
                ThenEveryLevelOfEveryCheckForecastOneWorkItemForEachDayOfItsHorizon(answer);
                ThenEveryCheckLandedThisWay(answer, WithinBand);
                ThenEveryLevelHeldInEveryCheck(answer);
            }
        }

        [Test]
        public void Running_the_check_changes_nothing_about_the_Team_or_its_Work_Items()
        {
            var deepCurrent = GivenDeepCurrentSetToFourteenDays();
            GivenTheFourteenDayWindowOverForecastInThreeOfItsFourChecks();
            var storedBefore = WhatIsStoredFor(deepCurrent);

            var (answer, writes) = TheAnswerWatchingEveryWriteTo(deepCurrent);

            using (Assert.EnterMultipleScope())
            {
                ThenTheTeamsSettingIs(answer, 14, Outside);
                ThenNothingAboutTheTeamChanged(deepCurrent, storedBefore);
                ThenNothingWasWrittenToTheDatabase(writes);
            }
        }
    }
}
