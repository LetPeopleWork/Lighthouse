namespace Lighthouse.Backend.API.DTO
{
    public class FeatureListActiveWorkDto(int teamId, IReadOnlyList<string> featureReferenceIds)
    {
        public int TeamId { get; } = teamId;

        public IReadOnlyList<string> FeatureReferenceIds { get; } = featureReferenceIds;
    }
}
