using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.API.DTO.Reports
{
    /// <summary>One report's configuration, exactly as the single wizard sends it, and the owners to create it for.</summary>
    public sealed class NewReportsForOwnersRequest : NewReportRequest
    {
        public List<ReportOwnerRequest>? Owners { get; set; }
    }

    public sealed class ReportOwnerRequest
    {
        /// <summary>The number of the level the owner sits on; with it, OwnerId is the unit's number on that level.</summary>
        public int? OwnerLevel { get; set; }

#pragma warning disable S1133 // Older clients name the owner by its kind; the field goes once they are gone.
        [Obsolete("Send OwnerLevel: the old kind names every upper unit Portfolio, whatever its level.")]
        public ReportOwnerKind? OwnerKind { get; set; }
#pragma warning restore S1133

        public int? OwnerId { get; set; }
    }
}
