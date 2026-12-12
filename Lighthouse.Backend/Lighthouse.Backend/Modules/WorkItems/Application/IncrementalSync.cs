using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>
    /// What the Team download and the Feature download both know about downloading only what moved: what a scan
    /// learned, and whether a record moved since it was stored.
    /// </summary>
    internal static class IncrementalSync
    {
        /// <summary>
        /// What a scan learned, and the source that answered it, so the records that moved are fetched from that same source.
        /// A scan has no source when the connector cannot sweep, or cannot sweep this connection yet.
        /// </summary>
        internal sealed record IdentityScan(IIncrementalSource? Source, bool Succeeded, List<RemoteRecordStamp> Stamps)
        {
            public bool TrackerCanBeScanned => Source is not null;

            public static IdentityScan NotScannable { get; } = new(Source: null, Succeeded: false, Stamps: []);
        }

        // Compared per item against the stored stamp. No global watermark, so clock skew and
        // server-time drift stay out of the design. A record nobody stored yet has always moved.
        internal static bool HasMoved<TStored>(RemoteRecordStamp record, List<TStored> storedRecords) where TStored : WorkItemBase
        {
            var stored = storedRecords.Find(candidate => candidate.ReferenceId == record.ReferenceId);

            return stored?.LastChangedRemote != record.ChangedAt;
        }
    }
}
