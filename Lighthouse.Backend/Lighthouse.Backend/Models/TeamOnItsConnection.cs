namespace Lighthouse.Backend.Models
{
    /// <summary>A Team together with the tracker connection it is stored on.</summary>
    public sealed record TeamOnItsConnection : UnitOnItsConnection
    {
        public TeamOnItsConnection(Team team, WorkTrackingSystemConnection connection)
            : base(team, connection)
        {
            Team = team;
        }

        public Team Team { get; }
    }
}
