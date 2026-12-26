namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>A section as a caller names it. Without numbers it keeps the ones it has.</summary>
    public sealed record AskedSection(string Id, IReadOnlyList<string>? Numbers);
}
