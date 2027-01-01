namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>Asks for every unit to be refreshed at once, if the plan includes that.</summary>
    public sealed class EveryUnitRefresh(SetUpLicence license, IUnitSettings units)
    {
        public async Task<RefreshOfEveryUnit> Request(CancellationToken cancellationToken)
        {
            if (!license.CoversPremiumChanges())
            {
                return new RefreshOfEveryUnit.NotPremium();
            }

            await units.RequestRefreshOfEveryUnit(cancellationToken);
            return new RefreshOfEveryUnit.Queued();
        }
    }
}
