using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class TeamRepository(LighthouseAppContext context, ILogger<TeamRepository> logger)
        : RepositoryBase<Team>(context, (context) => context.Teams, logger)
    {
        public virtual IReadOnlyList<Team> StoredOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()];

        public virtual IReadOnlyList<UnitOwnedFields> OwnedFieldsOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()
                .OrderBy(team => team.Id)
                .AsEnumerable()
                .Select(team => new UnitOwnedFields(team.Name, team.OwnFieldIds()))];

        public virtual bool AnyOnConnection(int connectionId) => OnConnection(connectionId).Any();

        public virtual IReadOnlyList<ConnectionUnitCount> CountsByConnectionAndLevel()
            => [.. GetAllByPredicate(_ => true)
                .GroupBy(team => new { team.WorkTrackingSystemConnectionId, team.LevelId })
                .Select(group => new ConnectionUnitCount(group.Key.WorkTrackingSystemConnectionId, group.Key.LevelId, group.Count()))];

        /// <summary>How many units stored on this connection sit on this level.</summary>
        public virtual int CountOn(LevelId level, int connectionId) => OnConnection(connectionId).Count(team => team.LevelId == level.Id);

        public virtual IReadOnlyList<UnitNameAndCutoff> NamesAndCutoffs()
            => [.. GetAllByPredicate(_ => true)
                .OrderBy(team => team.Id)
                .Select(team => new UnitNameAndCutoff(UnitId.ForTeam(team.Id), team.Name, team.DoneItemsCutoffDays))];

        public virtual UnitNames NamesOf(IReadOnlyCollection<int> teamIds)
            => teamIds.Count == 0
                ? UnitNames.None
                : new UnitNames(GetAllByPredicate(team => teamIds.Contains(team.Id))
                    .AsNoTracking()
                    .Select(team => new { team.Id, team.Name })
                    .ToDictionary(team => team.Id, team => team.Name));

        public int Count() => GetAllByPredicate(_ => true).Count();

        public virtual IReadOnlyList<Team> AllWithoutIncludes() => [.. GetAllByPredicate(_ => true)];

        private IQueryable<Team> OnConnection(int connectionId)
            => GetAllByPredicate(team => team.WorkTrackingSystemConnectionId == connectionId);
    }
}
