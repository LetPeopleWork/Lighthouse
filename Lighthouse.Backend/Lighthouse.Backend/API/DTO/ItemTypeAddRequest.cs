namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// The body of an item type added to a level. The fields are nullable so that a missing type reaches the
    /// mapping and is refused there with its own reason, rather than by the framework's validation.
    /// </summary>
    public sealed record ItemTypeAddRequest(string? Type, string? Version);
}
