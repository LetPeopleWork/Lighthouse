using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public class WorkTrackingSystemConnectionUsage(IUnitReader unitReader) : IWorkTrackingSystemConnectionUsage
    {
        public IReadOnlyDictionary<int, ConnectionUsage> ByConnection()
        {
            var teams = unitReader.TeamCountsByConnection();
            var portfolios = unitReader.PortfolioCountsByConnection();

            return teams.Keys.Union(portfolios.Keys).ToDictionary(
                connectionId => connectionId,
                connectionId => new ConnectionUsage(teams.GetValueOrDefault(connectionId), portfolios.GetValueOrDefault(connectionId)));
        }

        public IReadOnlyDictionary<int, ConnectionFollowers> FollowersByConnection()
            => FollowerGroupsByConnection().ToDictionary(
                connection => connection.Key,
                connection => ConnectionFollowers.CountedFrom(connection.Value));

        public IReadOnlyDictionary<int, IReadOnlyList<FollowerGroup>> FollowerGroupsByConnection()
            => OwnersFollowingAnyDefault()
                .GroupBy(owner => owner.ConnectionId)
                .ToDictionary(
                    connection => connection.Key,
                    connection => (IReadOnlyList<FollowerGroup>)[.. connection
                        .GroupBy(owner => string.Join(",", owner.Follows))
                        .Select(group => new FollowerGroup(group.First().Follows, group.Count()))]);

        // Where an owner's setting comes from is held on the loaded owner, so the owners are read in memory.
        private IEnumerable<OwnerFollowing> OwnersFollowingAnyDefault()
        {
            return unitReader.AllUnits()
                .Select(owner => new OwnerFollowing(owner.WorkTrackingSystemConnectionId, DefaultsFollowedBy(owner)))
                .Where(owner => owner.Follows.Count > 0);
        }

        private static List<ConnectionDefaultSetting> DefaultsFollowedBy(WorkTrackingSystemOptionsOwner owner)
            => [.. ConnectionFieldDefaults.All.Select(fieldDefault => fieldDefault.Setting).Where(owner.FollowsConnectionDefault)];

        private sealed record OwnerFollowing(int ConnectionId, List<ConnectionDefaultSetting> Follows);
    }
}
