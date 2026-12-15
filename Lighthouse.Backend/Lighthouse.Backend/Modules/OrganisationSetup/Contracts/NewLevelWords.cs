namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>The four words a level added on top is named with: what one of its units and one of its items is called, singular and plural.</summary>
    public sealed record NewLevelWords(string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural);
}
