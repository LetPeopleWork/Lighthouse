namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>A mapping a write only read, which the write confirms unchanged at the version the admin saw.</summary>
    internal sealed record ReadMapping(int ConnectionId, string Version);
}
