using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Narrows the item types a unit asks for to the ones its connection lists for its level, for a save and for a
    /// create alike, so both refuse the same types with the same words.
    /// </summary>
    public interface IUnitItemTypes
    {
        /// <returns>
        /// Null once the unit reads its share of the list, in the list's spelling; otherwise the refusal naming the
        /// first type the list does not hold, and the unit's types are left as they were asked for.
        /// </returns>
        Task<UnitSaveOutcome.ItemTypeNotMapped?> NarrowToItsLevel(WorkTrackingSystemOptionsOwner unit, CancellationToken cancellationToken);

        /// <returns>The same answer as <see cref="NarrowToItsLevel"/>, staging and writing nothing.</returns>
        Task<UnitSaveOutcome.ItemTypeNotMapped?> Validate(WorkTrackingSystemOptionsOwner unit, CancellationToken cancellationToken);
    }
}
