using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public abstract record UnitSaveOutcome
    {
        private UnitSaveOutcome()
        {
        }

        public sealed record UnitSaved(UnitId Unit) : UnitSaveOutcome;
    }
}
