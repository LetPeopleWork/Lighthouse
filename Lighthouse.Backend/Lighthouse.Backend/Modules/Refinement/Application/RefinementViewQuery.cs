using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    public sealed class RefinementViewQuery(
        RefinementList refinementList,
        SleYardstickResolver yardstickResolver,
        ISizingLogRepository sizingLog,
        VoterIdentityResolver voterIdentityResolver,
        StageRuleMatcher stageRuleMatcher,
        RefinementNeedCalculator needCalculator,
        IRefinementSettingsStore refinementSettings) : IRefinementViewQuery
    {
        public RefinementView? ForTeam(Team team, WorkTrackingSystemConnection? connection, string? presentedVoterKey)
        {
            var voterIdentity = voterIdentityResolver.Kind;
            if (!refinementSettings.HasRefinementStates(team.Id))
            {
                return new RefinementView(false, [], Yardstick.None, voterIdentity, needCalculator.For(team, 0).Need);
            }

            if (connection is null)
            {
                return null;
            }

            var workItems = refinementList.For(team);
            var logs = LogsOn(team.Id, workItems);
            var readerKey = voterIdentityResolver.ReaderKeyFrom(presentedVoterKey);
            var readiness = refinementSettings.Of(team.Id)?.Readiness ?? new ReadinessSetting();
            var stages = stageRuleMatcher.MatchFor(team, connection, workItems);
            var rows = workItems
                .Select(item => RowFor(item, logs.GetValueOrDefault(item.ReferenceId, []), readerKey, readiness, stages))
                .ToList();

            var outlook = needCalculator.For(team, RefinementResolution.ReadyCountOf(stages.StagesConfigured, rows));

            return new RefinementView(true, rows, yardstickResolver.For(team), voterIdentity, outlook.Need, stages.StagesConfigured, outlook.Calendar);
        }

        public bool Refines(int teamId) => refinementSettings.HasRefinementStates(teamId);

        private static RefinementRow RowFor(WorkItem item, List<SizingLogEntry> log, string? readerKey, ReadinessSetting readiness, StageMatches stages)
        {
            var votes = RefinementResolution.VotesOn(log, readerKey);
            var standing = RefinementResolution.StandingOf(votes.Split, readiness);
            var stage = stages.StageOf(item);

            return new(item, votes, standing, stage, RefinementResolution.SignalsDisagree(stage, votes, standing))
            {
                Conversation = RefinementResolution.ConversationOn(log),
            };
        }

        private Dictionary<string, List<SizingLogEntry>> LogsOn(int teamId, List<WorkItem> workItems)
        {
            List<string> references = [.. workItems.Select(item => item.ReferenceId).Distinct(StringComparer.Ordinal)];

            return sizingLog.ReadForTeam(teamId, references)
                .GroupBy(entry => entry.WorkItemReferenceId, StringComparer.Ordinal)
                .ToDictionary(entries => entries.Key, entries => entries.ToList(), StringComparer.Ordinal);
        }
    }
}
