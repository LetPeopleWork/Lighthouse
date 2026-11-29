namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>How the list of one level of a connection came to be written.</summary>
    public enum MappingOrigin
    {
        CreateDefaults,
        FilledFromUnits,
        WrittenByAdmin,
    }
}
