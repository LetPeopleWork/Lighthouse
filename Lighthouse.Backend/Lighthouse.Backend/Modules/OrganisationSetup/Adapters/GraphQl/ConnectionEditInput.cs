using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Options">Every option of the connection. One that is left out is removed, except a secret: a secret that is left out or sent empty keeps the stored value.</param>
    /// <param name="Version">The version the edit started from. The edit is refused when someone else saved since.</param>
    public sealed record ConnectionEditInput(string Name, string SignInMethod, IReadOnlyList<ConnectionOptionInput> Options, Guid Version)
    {
        internal ConnectionEdit Entered(int connectionId) => new(connectionId, Name, SignInMethod, Options, Version);
    }
}
