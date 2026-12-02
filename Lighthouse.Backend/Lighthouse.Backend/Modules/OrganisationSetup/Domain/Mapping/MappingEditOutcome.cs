namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    public abstract record MappingEditOutcome
    {
        private MappingEditOutcome()
        {
        }

        /// <param name="Mapping">The mapping after the edit, its edited level written by the admin.</param>
        public sealed record Changed(ConnectionMapping Mapping) : MappingEditOutcome;

        /// <param name="Type">The type in the spelling the level already holds it.</param>
        public sealed record AlreadyOnLevel(string Type) : MappingEditOutcome;

        public sealed record NotOnLevel : MappingEditOutcome;
    }
}
