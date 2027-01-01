using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    public sealed record Term(string Key, string Value, string DefaultValue, string Description, bool NamesALevel)
    {
        public static Term Of(TerminologyEntry entry) => new(entry.Key, entry.Value, entry.DefaultValue, entry.Description, entry.NamesALevel);
    }
}
