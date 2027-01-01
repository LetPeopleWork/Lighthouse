namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public abstract record RefreshOfEveryUnit
    {
        private RefreshOfEveryUnit()
        {
        }

        public sealed record Queued : RefreshOfEveryUnit;

        public sealed record NotPremium : RefreshOfEveryUnit;
    }
}
