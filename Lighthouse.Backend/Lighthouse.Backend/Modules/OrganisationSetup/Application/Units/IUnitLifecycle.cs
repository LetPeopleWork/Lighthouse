using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>The one way a unit is created or deleted. The caller builds the entity from its request and hands it in.</summary>
    public interface IUnitLifecycle
    {
        Task<UnitSaveOutcome> CreateTeam(Team team, CancellationToken cancellationToken);

        Task<UnitSaveOutcome> CreatePortfolio(Portfolio portfolio, CancellationToken cancellationToken);

        Task<DeletionOutcome> Delete(UnitId unit, CancellationToken cancellationToken);
    }
}
