namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <param name="Name">How the admin knows the default, for example "Teams' Parent sources".</param>
    public sealed record DefaultNamingAField(string Name, int? FieldId);
}
