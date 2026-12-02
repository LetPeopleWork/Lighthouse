namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    public abstract record MappingRead
    {
        private MappingRead()
        {
        }

        public sealed record Found(ConnectionMappingDetail Mapping) : MappingRead;

        public sealed record ConnectionNotFound : MappingRead;
    }
}
