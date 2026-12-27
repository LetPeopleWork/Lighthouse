namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>A section this version can show: the numbers a reader may choose from, and the ones a new report starts with.</summary>
    public sealed record OfferedSection(string Id, IReadOnlyList<string> Numbers, IReadOnlyList<string> StartingNumbers);
}
