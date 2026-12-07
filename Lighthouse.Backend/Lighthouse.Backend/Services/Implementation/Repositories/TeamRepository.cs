using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    public class TeamRepository : RepositoryBase<Team>
    {
        private readonly ILogger<TeamRepository> logger;

        public TeamRepository(LighthouseAppContext context, ILogger<TeamRepository> logger) : base(context, (context) => context.Teams, logger)
        {
            this.logger = logger;
        }

        public override IEnumerable<Team> GetAll()
        {
            // Split queries are configured globally for every relational provider (DatabaseConfigurator), so S8733's Cartesian explosion cannot occur.
#pragma warning disable S8733
            return Context.Teams
                .Include(x => x.WorkTrackingSystemConnection.Options)
                .Include(x => x.WorkTrackingSystemConnection.AdditionalFieldDefinitions)
                .Include(x => x.WorkTrackingSystemConnection.WriteBackMappingDefinitions);
#pragma warning restore S8733
        }

        public override Team? GetById(int id)
        {
            logger.LogDebug("Getting Team by Id. Id {Id}", id);
            return GetAll()
                .SingleOrDefault(t => t.Id == id);
        }

        public override void Remove(int id)
        {
            logger.LogInformation("Removing Team with {Id} and associated FeatureWork", id);

            var featureWorkToRemove = Context.Set<FeatureWork>()
                .Where(fw => fw.TeamId == id)
                .ToList();

            if (featureWorkToRemove.Count > 0)
            {
                logger.LogInformation("Removing {Count} FeatureWork entries for Team {Id}", featureWorkToRemove.Count, id);
                Context.Set<FeatureWork>().RemoveRange(featureWorkToRemove);
            }

            var teamToRemove = Context.Teams.Find(id);
            if (teamToRemove != null)
            {
                Context.Teams.Remove(teamToRemove);
            }
        }

        public virtual IReadOnlyList<Team> StoredOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()
                .Include(team => team.WorkTrackingSystemConnection.AdditionalFieldDefinitions)];

        public virtual IReadOnlyList<UnitOwnedFields> OwnedFieldsOnConnection(int connectionId)
            => [.. OnConnection(connectionId)
                .AsNoTracking()
                .OrderBy(team => team.Id)
                .AsEnumerable()
                .Select(team => new UnitOwnedFields(team.Name, team.OwnFieldIds()))];

        public virtual bool AnyOnConnection(int connectionId) => OnConnection(connectionId).Any();

        public virtual IReadOnlyDictionary<int, int> CountsByConnection()
            => GetAllByPredicate(_ => true)
                .GroupBy(team => team.WorkTrackingSystemConnectionId)
                .Select(group => new { ConnectionId = group.Key, Count = group.Count() })
                .ToDictionary(entry => entry.ConnectionId, entry => entry.Count);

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
