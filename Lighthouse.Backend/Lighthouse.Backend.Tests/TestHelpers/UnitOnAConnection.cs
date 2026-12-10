using Lighthouse.Backend.Models;

#pragma warning disable IDE0130 // Every test namespace sees the helper without a using line, so it sits in the root namespace of the test project.
namespace Lighthouse.Backend.Tests
#pragma warning restore IDE0130
{
    /// <summary>
    /// The one place a test puts a Team or a Portfolio on its tracker connection, so the day a unit stops holding the
    /// connection itself only this helper changes.
    /// </summary>
    public static class UnitOnAConnection
    {
        extension(WorkTrackingSystemOptionsOwner unit)
        {
            public WorkTrackingSystemConnection StoredOn
            {
                get => unit.WorkTrackingSystemConnection;
                set
                {
                    unit.WorkTrackingSystemConnection = value;
                    unit.WorkTrackingSystemConnectionId = value?.Id ?? unit.WorkTrackingSystemConnectionId;
                }
            }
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
