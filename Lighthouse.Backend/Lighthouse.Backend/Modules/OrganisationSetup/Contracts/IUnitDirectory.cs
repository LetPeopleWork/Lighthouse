using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public interface IUnitDirectory
    {
        /// <summary>The units on the level with this stored key, ordered by number.</summary>
        Task<IReadOnlyList<UnitView>> UnitsOn(LevelId level, CancellationToken cancellationToken);
    }
}
