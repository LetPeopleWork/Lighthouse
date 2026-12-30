using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// One connection of the list. An answer takes its options from <see cref="Options"/>, which hold no secret, and never
    /// from <see cref="Stored"/>, which does.
    /// </summary>
    public sealed record ListedConnection(
        WorkTrackingSystemConnection Stored,
        ConnectionSignInState SignIn,
        IReadOnlyList<ListedConnectionOption> Options);
}
