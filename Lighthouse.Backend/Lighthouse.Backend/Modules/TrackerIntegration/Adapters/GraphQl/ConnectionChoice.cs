using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>
    /// A connection a unit can choose. It has no options, no sign-in and no use, so someone who only administers a unit
    /// cannot ask for them.
    /// </summary>
    public sealed record ConnectionChoice(
        int Id,
        string Name,
        Tracker Tracker,
        [property: GraphQLDescription("The highest place, counted from the leaf units, that the tracker can fill. Null when it fills every place.")]
        int? HighestPlace) : IConnectionKey
    {
        int IConnectionKey.ConnectionId => Id;

        internal static ConnectionChoice Of(WorkTrackingSystemConnection connection) => new(
            connection.Id,
            connection.Name,
            connection.WorkTrackingSystem.ToSchema(),
            LevelReach.For(connection.WorkTrackingSystem).HighestPlace);
    }
}
