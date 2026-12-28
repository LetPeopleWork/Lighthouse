using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoVotes
    {
        private static readonly DemoVoter JonasWeber = new("Jonas Weber", "demo-voter-jonas-weber-00000000000000000000000000000000000000000");
        private static readonly DemoVoter MoOkafor = new("Mo Okafor", "demo-voter-mo-okafor-0000000000000000000000000000000000000000000");
        private static readonly DemoVoter AnaLima = new("Ana Lima", "demo-voter-ana-lima-00000000000000000000000000000000000000000000");

        // GR-059 is one Yes short of Ready, so a demo (and the end-to-end test) can tip it over with a
        // single vote. Votes are listed oldest first, the order they would have been cast in.
        private static readonly DemoSizingVote[] DemoSizingVotes =
        [
            new("GR-059", JonasWeber, SizingAnswer.Yes, 4),
            new("GR-073", JonasWeber, SizingAnswer.Yes, 4),
            new("GR-059", MoOkafor, SizingAnswer.Yes, 3),
            new("GR-073", MoOkafor, SizingAnswer.Yes, 3),
            new("GR-073", AnaLima, SizingAnswer.YesBut, 2),
            new("GR-054", AnaLima, SizingAnswer.No, 2),
            new("GR-051", AnaLima, SizingAnswer.YesBut, 1, "only if the PDF export moves to its own Work Item"),
        ];

        private readonly ISizingLogRepository sizingLog;
        private readonly ILighthouseClock clock;

        public DemoVotes(
            ISizingLogRepository sizingLog, ILighthouseClock clock)
        {
            this.sizingLog = sizingLog;
            this.clock = clock;
        }

        public void SeedDemoSizingVotes(Dictionary<string, Team> addedTeams)
        {
            if (!addedTeams.TryGetValue(DemoTeamNames.OldItems, out var team))
            {
                return;
            }

            // Every demo Team carries an SLE, and a Team's SLE is the yardstick a vote is cast against.
            foreach (var vote in DemoSizingVotes)
            {
                sizingLog.Append(new SizingLogEntry
                {
                    TeamId = team.Id,
                    WorkItemReferenceId = vote.WorkItemReference,
                    Kind = SizingEntryKind.Vote,
                    Answer = vote.Answer,
                    Comment = vote.Comment,
                    VoterKey = SizingLogEntry.SelfDeclaredVoterKeyOf(vote.Voter.BrowserKey),
                    VoterDisplayName = vote.Voter.Name,
                    RecordedAt = clock.Now.UtcDateTime.AddDays(-vote.DaysAgo),
                    Channel = SizingChannel.Web,
                    YardstickDays = team.ServiceLevelExpectationRange,
                    YardstickSource = YardstickSource.Sle,
                    YardstickProbability = team.ServiceLevelExpectationProbability,
                });
            }
        }

        private sealed record DemoVoter(string Name, string BrowserKey);

        private sealed record DemoSizingVote(string WorkItemReference, DemoVoter Voter, SizingAnswer Answer, int DaysAgo, string? Comment = null);
    }
}
