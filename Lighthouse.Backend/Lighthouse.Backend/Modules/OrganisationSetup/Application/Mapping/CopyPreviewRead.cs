namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    public abstract record CopyPreviewRead
    {
        private CopyPreviewRead()
        {
        }

        public sealed record Found(MappingCopyPreview Preview) : CopyPreviewRead;

        /// <param name="ConnectionId">The connection that does not exist, the target when both are missing.</param>
        public sealed record ConnectionNotFound(int ConnectionId) : CopyPreviewRead;

        /// <summary>The source is the target itself.</summary>
        public sealed record SameConnection : CopyPreviewRead;

        /// <summary>The source and the target connect to different kinds of tracker.</summary>
        public sealed record DifferentTrackerKind : CopyPreviewRead;

        /// <summary>The connection's tracker does not use item types, so there is nothing to copy.</summary>
        public sealed record ConnectorUsesNoItemTypes : CopyPreviewRead;
    }
}
