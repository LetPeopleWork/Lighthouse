using System.Text.Json.Serialization;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// The body of an add that names the new level and the level it goes directly above. The names are nullable for
    /// the same reason as a rename's: an empty or missing name reaches the add and is refused there, naming every
    /// missing field.
    /// </summary>
    /// <param name="Below">The id of the level the new level goes directly above.</param>
    public sealed record LevelAddRequest([property: JsonRequired] int Below, string? UnitSingular, string? UnitPlural, string? ItemSingular, string? ItemPlural)
    {
        public LevelNames ToNames() => new(UnitSingular ?? string.Empty, UnitPlural ?? string.Empty, ItemSingular ?? string.Empty, ItemPlural ?? string.Empty);
    }
}
