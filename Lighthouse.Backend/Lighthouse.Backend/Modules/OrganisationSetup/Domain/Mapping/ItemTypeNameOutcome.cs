namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    public abstract record ItemTypeNameOutcome
    {
        private ItemTypeNameOutcome()
        {
        }

        public sealed record Named(ItemTypeName Name) : ItemTypeNameOutcome;

        /// <summary>The name was empty or held only blanks.</summary>
        public sealed record Missing : ItemTypeNameOutcome;
    }
}
