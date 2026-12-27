using System.Security.Claims;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>Which unit names an answer may show to the person who reads it.</summary>
    public interface IUnitsOpenToReaderQuery
    {
        /// <summary>Of the upper units these items sit in and the leaf units that work on them, the ones the reader may read.</summary>
        Task<UnitsOpenToReader> AmongTheUnitsOf(ClaimsPrincipal user, IReadOnlyCollection<Feature> items, CancellationToken cancellationToken);
    }
}
