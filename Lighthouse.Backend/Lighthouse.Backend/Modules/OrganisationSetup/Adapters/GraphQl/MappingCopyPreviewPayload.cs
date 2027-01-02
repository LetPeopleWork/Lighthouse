namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>What copying a mapping would change, or why nothing can be copied.</summary>
    public sealed record MappingCopyPreviewPayload
    {
        private MappingCopyPreviewPayload(MappingCopyPreviewAnswer? preview, SetUpRefusal? refusal)
        {
            Preview = preview;
            Refusal = refusal;
        }

        public MappingCopyPreviewAnswer? Preview { get; }

        public SetUpRefusal? Refusal { get; }

        internal static MappingCopyPreviewPayload Of(Application.Mapping.MappingCopyPreview preview) => new(MappingCopyPreviewAnswer.Of(preview), null);

        internal static MappingCopyPreviewPayload Refused(SetUpRefusal refusal) => new(null, refusal);
    }
}
