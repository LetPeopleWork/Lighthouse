using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup
{
#pragma warning disable CS9113 // The upgrade that moves today's defaults onto the levels is not built yet; these are the collaborators it uses.
    public sealed class LevelDefaultsSeeder(
        IConnectionReader connections,
        IConnectionStore store,
        IOrganisationStructureStore structureStore,
        ILogger<LevelDefaultsSeeder> logger) : ISeeder
#pragma warning restore CS9113
    {
        public Task Seed() => Task.CompletedTask;
    }
}
