using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>How many Teams and how many Portfolios read their parent from something else after a save; null when that could not be read back.</summary>
    internal sealed record ParentSourcesMoved(int? Teams, int? Portfolios)
    {
        public static readonly ParentSourcesMoved NotKnown = new(null, null);

        public int? For(DefaultHeldFor heldFor) => heldFor == DefaultHeldFor.Teams ? Teams : Portfolios;
    }
}
