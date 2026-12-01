namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>A unit's name and the additional fields it chose itself, read as a few columns and nothing more.</summary>
    public sealed record UnitOwnedFields(string Name, IReadOnlyCollection<int?> OwnFieldIds);
}
