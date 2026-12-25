namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>Whether the free limit leaves a unit no further report to create, and how large that limit is.</summary>
    public sealed record ReportCreation(bool BlockedByLimit, int FreeLimit);
}
