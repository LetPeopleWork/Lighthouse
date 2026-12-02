namespace Lighthouse.Backend.API.DTO
{
    /// <param name="From">The connection whose mapping is copied.</param>
    /// <param name="TargetVersion">The version of the target mapping the preview answered.</param>
    /// <param name="SourceVersion">The version of the source mapping the preview answered.</param>
    /// <param name="ConfirmedUnits">Every unit the preview named as stopping to read a type.</param>
    public sealed record MappingCopyRequest(int? From, string? TargetVersion, string? SourceVersion, IReadOnlyList<UnitKeyDto>? ConfirmedUnits);
}
