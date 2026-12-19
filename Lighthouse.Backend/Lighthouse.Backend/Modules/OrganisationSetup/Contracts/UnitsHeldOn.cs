using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>Counts the units one level holds, run only when a decision asks for that count.</summary>
    public delegate Task<int> UnitsHeldOn(LevelId level, CancellationToken cancellationToken);
}
