using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public abstract record AdditionalFieldsOutcome
    {
        private AdditionalFieldsOutcome()
        {
        }

        public sealed record Read(IReadOnlyList<AdditionalFieldDefinition> Fields, Guid ConcurrencyToken) : AdditionalFieldsOutcome;

        public sealed record Saved(IReadOnlyList<AdditionalFieldDefinition> Fields, Guid ConcurrencyToken) : AdditionalFieldsOutcome;

        public sealed record ConnectionNotFound : AdditionalFieldsOutcome;

        public sealed record ChangedMeanwhile : AdditionalFieldsOutcome;

        public sealed record NotLicensed : AdditionalFieldsOutcome;

        public sealed record NotAccepted(string Message) : AdditionalFieldsOutcome;

        public sealed record InUse(string Refusal) : AdditionalFieldsOutcome;
    }
}
