using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface ILevelUnitCount
    {
        /// <summary>How many units sit on the level now, whatever place the level holds.</summary>
        Task<int> UnitsOn(LevelId level, CancellationToken cancellationToken);
    }
}
