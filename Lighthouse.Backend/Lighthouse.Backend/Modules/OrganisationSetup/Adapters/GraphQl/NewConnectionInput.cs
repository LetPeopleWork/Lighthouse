using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    public sealed record NewConnectionInput(string Name, Tracker Tracker, string SignInMethod, IReadOnlyList<ConnectionOptionInput> Options)
    {
        internal NewConnection Entered() => new(Name, Tracker.ToModel(), SignInMethod, Options);
    }
}
