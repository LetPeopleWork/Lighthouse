using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    public sealed class UnitDirectory : IUnitDirectory
    {
        public Task<IReadOnlyList<UnitView>> UnitsOn(string level, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<UnitView>>([]);
    }
}
