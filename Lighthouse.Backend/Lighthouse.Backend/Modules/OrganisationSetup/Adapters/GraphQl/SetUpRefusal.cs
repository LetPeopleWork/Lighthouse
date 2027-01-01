using Lighthouse.Backend.Modules.Licensing.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>Why nothing was stored or started.</summary>
    /// <param name="Message">A sentence that is shown as it stands.</param>
    public sealed record SetUpRefusal(SetUpRefusalReason Reason, string Message)
    {
        public static SetUpRefusal NotPremium { get; } = new(SetUpRefusalReason.NotPremium, ILicenseService.PremiumRequired);

        public static SetUpRefusal NotFound(string sentence) => new(SetUpRefusalReason.NotFound, sentence);

        public static SetUpRefusal NotAccepted(string sentence) => new(SetUpRefusalReason.NotAccepted, sentence);
    }
}
