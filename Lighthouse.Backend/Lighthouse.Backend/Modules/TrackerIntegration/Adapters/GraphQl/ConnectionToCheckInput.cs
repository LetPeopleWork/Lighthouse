using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <param name="Id">The stored connection that is being edited. A secret sent empty then means the stored one.</param>
    public sealed record ConnectionToCheckInput(int? Id, Tracker Tracker, string SignInMethod, IReadOnlyList<ConnectionOptionInput> Options)
    {
        internal ConnectionToCheck Entered() => new(Id, Tracker.ToModel(), SignInMethod, Options);
    }
}
