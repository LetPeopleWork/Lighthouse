using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>What came of creating or editing a connection. Whatever is not <see cref="Stored"/> stored nothing.</summary>
    public abstract record ConnectionChangeOutcome
    {
        private ConnectionChangeOutcome()
        {
        }

        public sealed record Stored(WorkTrackingSystemConnection Connection) : ConnectionChangeOutcome;

        public sealed record NotFound : ConnectionChangeOutcome;

        public sealed record ChangedMeanwhile : ConnectionChangeOutcome;

        /// <summary>The address changed and the secret for it was not entered again.</summary>
        public sealed record SecretNeeded : ConnectionChangeOutcome;

        public sealed record NotLicensed : ConnectionChangeOutcome;

        /// <summary>Something that was sent cannot be held by the connection.</summary>
        public abstract record NotAccepted : ConnectionChangeOutcome
        {
            private NotAccepted()
            {
            }

            public sealed record OptionsLeftOut : NotAccepted;

            /// <summary>Only for a connection being created: a stored one keeps its tracker.</summary>
            public sealed record TrackerNotOffered(string Reason) : NotAccepted;

            public sealed record MappingsRefused(IReadOnlyList<string> Reasons) : NotAccepted;

            public sealed record FieldsInUse(IReadOnlyList<AdditionalFieldInUse> Fields) : NotAccepted;

            /// <summary>Defaults the tracker cannot hold, and names that are no default of this version.</summary>
            public sealed record DefaultsNotSupported(IReadOnlyList<ConnectionDefaultSetting> Settings, IReadOnlyList<string> UnknownNames) : NotAccepted;

            public sealed record ParentSourcesNotKept(DefaultHeldFor HeldFor, IReadOnlyList<ParentSourcesViolation> Violations) : NotAccepted;

            public sealed record DefaultNamesNoField(ConnectionDefaultSetting Setting) : NotAccepted;
        }
    }
}
