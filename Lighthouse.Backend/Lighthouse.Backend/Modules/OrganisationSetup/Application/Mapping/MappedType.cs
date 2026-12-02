namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="OnBothLevels">True when the connection maps the type onto both levels, which is allowed and warned about.</param>
    public sealed record MappedType(string Name, bool OnBothLevels);
}
