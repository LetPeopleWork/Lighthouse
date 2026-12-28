using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    public sealed class SizingLogQuery(
        IUnitReader units,
        IRefinementSettingsStore refinementSettings,
        RefinementList refinementList,
        ISizingLogRepository sizingLog,
        VoterIdentityResolver voterIdentityResolver) : ISizingLogQuery
    {
        public SizingLog? LogOf(int teamId, string workItemReference, string? presentedVoterKey)
        {
            var team = units.FindTeam(teamId);
            if (team is null || !refinementSettings.HasRefinementStates(team.Id) || !IsListed(team, workItemReference))
            {
                return null;
            }

            var readerKey = voterIdentityResolver.ReaderKeyFrom(presentedVoterKey);
            var log = sizingLog.ReadForTeam(team.Id, [workItemReference]).OrderBy(entry => entry.Id).ToList();
            var openQuestions = RefinementResolution.OpenQuestionsIn(log);

            return new SizingLog(
                [.. log.Select(entry => LineFor(entry, readerKey, openQuestions.Contains(entry.Id)))],
                RefinementResolution.VotersOn(log));
        }

        private bool IsListed(Team team, string workItemReference)
            => refinementList.For(team).Exists(item => string.Equals(item.ReferenceId, workItemReference, StringComparison.Ordinal));

        private static SizingLogLine LineFor(SizingLogEntry entry, string? readerKey, bool isOpenQuestion) => new(
            entry.Kind,
            entry.Answer,
            entry.Comment,
            entry.VoterDisplayName,
            entry.Channel,
            DateTime.SpecifyKind(entry.RecordedAt, DateTimeKind.Utc),
            readerKey is not null && string.Equals(entry.VoterKey, readerKey, StringComparison.Ordinal),
            isOpenQuestion);
    }
}
