using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class TeamDtoTest
    {
        private static readonly string[] TheTypes = ["Bug", "Task"];

        [Test]
        public void CreateTeamDto_GivenLastUpdatedTime_ReturnsDateAsUTC()
        {
            var teamUpdateTime = TestToday.FrozenNow.DateTime;
            var team = new Team
            {
                UpdateTime = teamUpdateTime
            };

            var subject = CreateSubject(team);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LastUpdated, Is.EqualTo(teamUpdateTime));
                Assert.That(subject.LastUpdated.Kind, Is.EqualTo(DateTimeKind.Utc));
            };
        }

        [Test]
        public void CreateTeamDto_HoldsTheCapacityTheTeamsRecordAnswersAndItsWorkItemTypes()
        {
            var start = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var team = new Team
            {
                Id = 4,
                FeatureWIP = 3,
                UseFixedDatesForThroughput = true,
                ThroughputHistoryStartDate = start,
                ThroughputHistoryEndDate = end,
                WorkItemTypes = [.. TheTypes],
            };

            var subject = CreateSubject(team);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.FeatureWip, Is.EqualTo(3));
                Assert.That(subject.UseFixedDatesForThroughput, Is.True);
                Assert.That(subject.ThroughputStartDate, Is.EqualTo(start));
                Assert.That(subject.ThroughputEndDate, Is.EqualTo(end));
                Assert.That(subject.WorkItemTypes, Is.EqualTo(TheTypes));
            }
        }

        private TeamDto CreateSubject(Team team)
        {
            return UnitSettingsForms.TeamOverview(team, TestToday.Ambient);
        }
    }
}
