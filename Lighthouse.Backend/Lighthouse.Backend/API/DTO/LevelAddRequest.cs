using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// The body of an add that names the new level, which always goes on top. The names are nullable for
    /// the same reason as a rename's: an empty or missing name reaches the add and is refused there, naming every
    /// missing field.
    /// </summary>
    /// <param name="Below">Sent by clients written before a level could only be added on top; it is read and ignored.</param>
    public sealed record LevelAddRequest(int? Below, string? UnitSingular, string? UnitPlural, string? ItemSingular, string? ItemPlural)
    {
        public LevelNames ToNames() => new(UnitSingular ?? string.Empty, UnitPlural ?? string.Empty, ItemSingular ?? string.Empty, ItemPlural ?? string.Empty);
    }
}
