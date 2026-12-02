namespace Lighthouse.Backend.API.DTO
{
    /// <param name="ConfirmedUnits">The units the admin was shown as reading the type before confirming its removal.</param>
    public sealed record ItemTypeRemovalRequest(string? Type, string? Version, IReadOnlyList<UnitKeyDto>? ConfirmedUnits);
}
