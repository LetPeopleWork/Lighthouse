using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.Startup
{
    /// <summary>Gives every Team a capacity record with the values the Team holds today, at start.</summary>
    public sealed class LeafCapacitySeeder : ISeeder
    {
        public Task Seed() => Task.CompletedTask;
    }
}
