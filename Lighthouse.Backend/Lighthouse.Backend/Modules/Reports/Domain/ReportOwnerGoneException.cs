using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>The owner a report was being made for no longer exists. Names only the owner's level and number, never its name.</summary>
    public sealed class ReportOwnerGoneException(ReportOwner owner)
        : InvalidOperationException($"The {owner} does not exist")
    {
        public ReportOwner Owner { get; } = owner;
    }
}
