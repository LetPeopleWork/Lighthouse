namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// One record as the identity sweep saw it: which record it is, and when the tracker says it last
    /// changed (Epic #5687, D1/D12). The comparison is per item against the stored stamp - there is no
    /// global watermark, so clock skew and server-time drift are not part of the decision.
    /// A tracker that adds a parent link from the parent's side without touching the child's change date
    /// also reports the parent it holds in the sweep, so that this alone makes the record read again.
    /// Null means the sweep does not report a parent, and the parent is then not part of the comparison.
    /// </summary>
    public sealed record RemoteRecordStamp(string ReferenceId, DateTime ChangedAt, string? TrackersOwnParent = null)
    {
        /// <summary>Whether this record differs from the stored one. A record nobody stored yet has always moved.</summary>
        public bool HasMovedSince(WorkItemBase? stored)
            => stored is null
               || stored.LastChangedRemote != ChangedAt
               || (!string.IsNullOrEmpty(TrackersOwnParent) && stored.ParentReferenceId != TrackersOwnParent);
    }
}
