using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public abstract record DeletionOutcome
    {
        private DeletionOutcome()
        {
        }

        public sealed record Deleted(UnitId Unit, IReadOnlyList<UnitId> UnitsThatReferencedIt) : DeletionOutcome;

        public sealed record UnitNotFound(UnitId Unit) : DeletionOutcome;
    }
}
