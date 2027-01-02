using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="AdditionalFieldId">Named for a field of the connection, and left out for the tracker's own parent.</param>
    public sealed record ParentSourceInput(ParentSourceKind Kind, int? AdditionalFieldId = null)
    {
        /// <summary>None when the two do not belong together, so that the list is refused.</summary>
        internal ParentSourceEntry? Entered() => ParentSourceEntry.Naming(Kind, AdditionalFieldId);
    }
}
