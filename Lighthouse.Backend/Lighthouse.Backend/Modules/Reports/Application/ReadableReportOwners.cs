using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>Every unit whose reports the caller may see, out of all there are.</summary>
    public sealed class ReadableReportOwners(IReportOwnerLookup owners, IReportOwnerReadAccess access)
    {
        public async Task<IReadOnlyCollection<ReportOwner>> All(CancellationToken cancellationToken)
        {
            var everyOwner = owners.All().Select(row => row.Owner).ToArray();
            var leafNumbers = everyOwner.Where(owner => !owner.Unit.IsUpper).Select(owner => owner.Id).ToArray();
            var upperNumbers = everyOwner.Where(owner => owner.Unit.IsUpper).Select(owner => owner.Id).ToArray();

            var readableLeafNumbers = (await access.ReadableLeafUnits(leafNumbers, cancellationToken)).ToHashSet();
            var readableUpperNumbers = (await access.ReadableUpperUnits(upperNumbers, cancellationToken)).ToHashSet();

            return [.. everyOwner.Where(owner => owner.Unit.IsUpper ? readableUpperNumbers.Contains(owner.Id) : readableLeafNumbers.Contains(owner.Id))];
        }
    }
}
