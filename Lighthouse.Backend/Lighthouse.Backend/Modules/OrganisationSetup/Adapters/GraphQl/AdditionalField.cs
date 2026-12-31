using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="IsPredefined">The tracker supplies it itself: it is neither changed nor written to.</param>
    public sealed record AdditionalField(int Id, string DisplayName, string Reference, bool IsPredefined)
    {
        internal static AdditionalField Of(AdditionalFieldDefinition field) => new(field.Id, field.DisplayName, field.Reference, field.IsPredefined);
    }
}
