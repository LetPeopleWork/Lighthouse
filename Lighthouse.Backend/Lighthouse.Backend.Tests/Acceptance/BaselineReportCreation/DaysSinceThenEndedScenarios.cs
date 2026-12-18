namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// Now always ends today, so a report also says how many days ago Then ended: 0 when Then ends today. Today on
    /// the instance is Friday 2 Oct 2026.
    /// </summary>
    [TestFixture]
    public class DaysSinceThenEndedScenarios : ThenAndNowReportsAtThePortTest
    {
        [TestCase(2026, 7, 31, 63)]
        [TestCase(2026, 10, 2, 0)]
        public async Task The_report_says_how_many_days_ago_Then_ended(int year, int month, int day, int daysAgo)
        {
            var lightspeed = ATeam(Lightspeed);

            var reportId = await GivenTheAdminCreated(lightspeed, AReport(thenEnd: new DateOnly(year, month, day)));

            Assert.That(TheReport(lightspeed, reportId).ThenAndNow!.DaysSinceThenEnded, Is.EqualTo(daysAgo));
        }
    }
}
