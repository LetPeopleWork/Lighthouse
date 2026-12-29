namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>Whether the free limit leaves a unit no further report of any type, how large that limit is, and which types are used up.</summary>
    public sealed record ReportCreation(bool BlockedByLimit, int FreeLimit, IReadOnlyList<string> BlockedTemplateKeys);
}
