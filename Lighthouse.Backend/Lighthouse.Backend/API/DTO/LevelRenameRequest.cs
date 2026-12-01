using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// The body of a level rename. The names are nullable so that an empty or missing name reaches the rename and is
    /// refused there with every missing field named, rather than by the framework's own validation, which names
    /// only that the body is invalid.
    /// </summary>
    public sealed record LevelRenameRequest(string? UnitSingular, string? UnitPlural, string? ItemSingular, string? ItemPlural)
    {
        public LevelNames ToNames() => new(UnitSingular ?? string.Empty, UnitPlural ?? string.Empty, ItemSingular ?? string.Empty, ItemPlural ?? string.Empty);
    }
}
