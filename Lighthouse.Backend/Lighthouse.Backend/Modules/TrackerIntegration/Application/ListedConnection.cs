using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>One connection of the list. It holds no secret and leads to none, so an answer can be made from any part of it.</summary>
    public sealed record ListedConnection(
        int Id,
        string Name,
        WorkTrackingSystems Tracker,
        string SignInMethod,
        Guid Version,
        ConnectionSignInState SignIn,
        IReadOnlyList<ListedConnectionOption> Options);
}
