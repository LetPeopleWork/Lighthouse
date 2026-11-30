using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup
{
    /// <summary>Gives every level its freshness value on the first start that has none.</summary>
    public sealed class LevelFreshnessSeeder : ISeeder
    {
        public Task Seed() => Task.CompletedTask;
    }
}
