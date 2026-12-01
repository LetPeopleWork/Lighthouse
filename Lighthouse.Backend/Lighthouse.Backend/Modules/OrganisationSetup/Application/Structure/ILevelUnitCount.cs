using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface ILevelUnitCount
    {
        /// <summary>How many units the level holds now: Teams on the level where the work is done, Portfolios on the one above.</summary>
        Task<int> UnitsOn(LevelId level, CancellationToken cancellationToken);
    }
}
