namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <param name="OwnFieldIds">The fields the Team or Portfolio chose itself, one per setting; a setting that follows a default is not among them.</param>
    public sealed record OwnerNamingFields(string Name, IReadOnlyCollection<int?> OwnFieldIds);
}
