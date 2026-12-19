using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Licensing.Application
{
    /// <summary>Owns whether a unit may be changed without Premium, by LevelPosition.</summary>
    public static class UnitChangeEligibility
    {
        public static ChangeEligibility For(LevelPosition position, bool premium, int unitCountOnLevel)
            => throw new NotImplementedException();
    }
}
