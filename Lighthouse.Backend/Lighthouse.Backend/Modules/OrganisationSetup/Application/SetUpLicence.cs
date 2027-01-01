using Lighthouse.Backend.Modules.Licensing.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    /// <summary>What the plan lets an admin change in the organisation's set-up.</summary>
    public sealed class SetUpLicence(ILicenseService licenses)
    {
        public bool CoversPremiumChanges() => licenses.CanUsePremiumFeatures();
    }
}
