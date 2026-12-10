using System.Runtime.CompilerServices;
using Lighthouse.Backend.Models;

#pragma warning disable IDE0130 // Every test namespace sees the helper without a using line, so it sits in the root namespace of the test project.
namespace Lighthouse.Backend.Tests
#pragma warning restore IDE0130
{
    /// <summary>
    /// Puts a Team or a Portfolio on its tracker connection. A unit keeps the connection's id alone, so the connection is
    /// remembered beside it, for as long as the unit lives, for the steps of a test that need both.
    /// </summary>
    public static class UnitOnAConnection
    {
        private static readonly ConditionalWeakTable<WorkTrackingSystemOptionsOwner, Func<WorkTrackingSystemConnection>> ConnectionsOfUnits = [];

        internal static void RememberHowToReadTheConnectionOf(WorkTrackingSystemOptionsOwner unit, Func<WorkTrackingSystemConnection> read)
            => ConnectionsOfUnits.AddOrUpdate(unit, read);

        extension(WorkTrackingSystemOptionsOwner unit)
        {
            public WorkTrackingSystemConnection StoredOn
            {
                get => ConnectionsOfUnits.TryGetValue(unit, out var connection) ? connection() : null!;
                set
                {
                    ConnectionsOfUnits.AddOrUpdate(unit, () => value);
                    unit.WorkTrackingSystemConnectionId = value?.Id ?? unit.WorkTrackingSystemConnectionId;
                }
            }

            /// <summary>The same as <c>StoredOn</c>, for a mock's set-up or check, where a property like that cannot be read.</summary>
            public WorkTrackingSystemConnection ItsConnection() => unit.StoredOn;
        }

        extension(Team team)
        {
            public TeamOnItsConnection OnItsConnection() => new(team, team.StoredOn);

            /// <summary>For a test about what the Team holds itself: its connection has nothing to inherit.</summary>
            public TeamOnItsConnection OnAConnectionWithoutDefaults() => new(team, new WorkTrackingSystemConnection { Id = team.WorkTrackingSystemConnectionId });
        }

        extension(Portfolio portfolio)
        {
            public PortfolioOnItsConnection OnItsConnection() => new(portfolio, portfolio.StoredOn);

            /// <summary>For a test about what the Portfolio holds itself: its connection has nothing to inherit.</summary>
            public PortfolioOnItsConnection OnAConnectionWithoutDefaults() => new(portfolio, new WorkTrackingSystemConnection { Id = portfolio.WorkTrackingSystemConnectionId });
        }
    }
}
