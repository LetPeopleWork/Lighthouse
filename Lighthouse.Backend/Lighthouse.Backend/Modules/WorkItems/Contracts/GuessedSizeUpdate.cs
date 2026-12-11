namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>What a save of a Portfolio's settings does to whether the size of a Feature is guessed: leave it as the record holds it, or set it.</summary>
    public abstract record GuessedSizeUpdate
    {
        private GuessedSizeUpdate()
        {
        }

        public sealed record Keep : GuessedSizeUpdate;

        public sealed record Set(bool Guessed) : GuessedSizeUpdate;
    }
}
