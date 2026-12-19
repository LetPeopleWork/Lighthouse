using Lighthouse.Backend.Modules.Licensing.Domain;

namespace Lighthouse.Backend.Modules.Licensing.Application
{
    /// <summary>Whether a unit may be changed now, and if not, why it is refused.</summary>
    public abstract record ChangeEligibility
    {
        private ChangeEligibility()
        {
        }

        public sealed record May : ChangeEligibility;

        public sealed record Refused(ChangeRefusal Reason) : ChangeEligibility;
    }
}
