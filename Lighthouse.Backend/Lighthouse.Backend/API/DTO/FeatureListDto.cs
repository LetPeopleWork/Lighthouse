using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// Everything the Features grid of one Portfolio or Team draws, in one answer: the rows, the parents they hang under,
    /// and which Teams are working on which Features today.
    /// </summary>
    public class FeatureListDto
    {
        public List<FeatureListRowDto> Features { get; } = [];

        public List<FeatureListParentDto> Parents { get; } = [];

        public List<FeatureListActiveWorkDto> ActiveWork { get; } = [];

        /// <summary>
        /// The reference ids of the items a Team the reader may not read is working on, so they show as being worked on
        /// without that Team being named.
        /// </summary>
        public List<string> ActiveThroughUnreadableTeams { get; } = [];

        public List<ItemHeldElsewhere> HeldElsewhere { get; } = [];

        /// <summary>How many of the items have no parent on the next level up, or nothing when that is not known.</summary>
        public int? WithoutParent { get; set; }
    }
}
