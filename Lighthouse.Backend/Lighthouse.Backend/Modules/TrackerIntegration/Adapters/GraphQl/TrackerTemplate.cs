using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>What a new connection to a tracker starts with and what has to be entered for it.</summary>
    /// <param name="HighestPlace">The highest place, counted from the leaf units, that the tracker can fill. Null when it fills every place.</param>
    public sealed record TrackerTemplate(Tracker Tracker, string Name, int? HighestPlace, IReadOnlyList<SignInMethod> SignInMethods, IReadOnlyList<TrackerOption> Options)
    {
        public static TrackerTemplate Of(WorkTrackingSystemConnection newConnection) => new(
            newConnection.WorkTrackingSystem.ToSchema(),
            newConnection.Name,
            LevelReach.For(newConnection.WorkTrackingSystem).HighestPlace,
            [.. AuthenticationMethodSchema.GetMethodsForSystem(newConnection.WorkTrackingSystem).Select(SignInMethod.Of)],
            [.. newConnection.Options.Select(TrackerOption.Of)]);
    }
}
