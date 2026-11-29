using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Startup
{
    /// <summary>Gives every Portfolio a default-size guess record at start. The guess still lives in the Portfolio columns, so there is nothing to copy yet.</summary>
    public sealed class DefaultSizeGuessSeeder : ISeeder
    {
        public Task Seed() => Task.CompletedTask;
    }
}
