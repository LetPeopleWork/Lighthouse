using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>How many Teams and how many Portfolios a save started updating, and how many of each it gave other parent sources.</summary>
    internal sealed record UpdatesQueued(int Teams, int Portfolios, ParentSourcesMoved ParentSourcesMoved)
    {
        public int For(DefaultHeldFor heldFor) => heldFor == DefaultHeldFor.Teams ? Teams : Portfolios;
    }
}
