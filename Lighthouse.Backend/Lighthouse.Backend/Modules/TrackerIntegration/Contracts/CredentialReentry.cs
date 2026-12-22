namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// Whether the credentials stored with a connection may be used for the connection someone proposes instead, and
    /// if not, what has to be entered again.
    /// </summary>
    public abstract record CredentialReentry
    {
        private CredentialReentry()
        {
        }

        /// <summary>The address is the stored one, so the stored credentials still belong to it.</summary>
        public sealed record AddressKept : CredentialReentry;

        /// <summary>The address changed and every secret that is sent to it came with it.</summary>
        public sealed record EnteredAgain : CredentialReentry;

        /// <summary>The address changed and these secrets were not entered again.</summary>
        public sealed record SecretMissing(IReadOnlyList<string> OptionKeys) : CredentialReentry;

        /// <summary>The address changed and the connection signs in at the tracker, so there is no secret to type.</summary>
        public sealed record SignInNeeded : CredentialReentry;
    }
}
