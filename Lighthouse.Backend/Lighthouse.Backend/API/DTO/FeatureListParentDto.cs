namespace Lighthouse.Backend.API.DTO
{
    public class FeatureListParentDto(string referenceId, string name, string url)
    {
        public string ReferenceId { get; } = referenceId;

        public string Name { get; } = name;

        public string Url { get; } = url;
    }
}
