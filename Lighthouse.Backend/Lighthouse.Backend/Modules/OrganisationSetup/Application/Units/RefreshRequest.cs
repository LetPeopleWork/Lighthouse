using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>What became of a request to fetch a unit's data again.</summary>
    public abstract record RefreshRequest
    {
        private RefreshRequest()
        {
        }

        public sealed record RefreshQueued(UnitId Unit) : RefreshRequest;

        /// <summary>The unit reads no item types, so a fetch would find nothing; its stored data is kept.</summary>
        public sealed record UnitNeedsItemTypes(UnitId Unit) : RefreshRequest;

        public sealed record UnitToRefreshNotFound(UnitId Unit) : RefreshRequest;
    }
}
