namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>Why a copy or its preview is refused before any mapping is read.</summary>
    internal enum CopyRefusal
    {
        None,
        TargetNotFound,
        SourceNotFound,
        SameConnection,
        DifferentTrackerKind,
        ConnectorUsesNoItemTypes,
    }
}
