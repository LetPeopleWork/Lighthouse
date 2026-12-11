using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// Whether a connection may be deleted. A connection a team or a portfolio is set up on cannot be, and
    /// the text it is refused with is shown as it stands by the settings screen and the clients.
    /// </summary>
    public sealed class ConnectionInUsePolicy(IUnitReader units)
    {
        private const string InUseText = "Cannot delete this connection because it is currently used by one or more teams or portfolios.";

        /// <summary>The text to refuse the delete with, or null when nothing uses the connection.</summary>
        public string? RefusalToDelete(int connectionId)
        {
            return units.AnyOnConnection(connectionId) ? InUseText : null;
        }
    }
}
