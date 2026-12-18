using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>Whether the caller may change an owner, answered when the run reaches it; by default every owner.</summary>
    internal sealed class TheCallersRights : IReportOwnerWriteAccess
    {
        private readonly Dictionary<ReportOwner, Func<bool>> whenReached = [];

        public void WhenTheRunReaches(ReportOwner owner, Func<bool> answer) => whenReached[owner] = answer;

        public Task<bool> MayWriteAsync(ReportOwner owner)
            => Task.FromResult(!whenReached.TryGetValue(owner, out var answer) || answer());
    }
}
