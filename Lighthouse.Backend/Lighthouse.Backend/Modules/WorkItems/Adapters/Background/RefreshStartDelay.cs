namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Background
{
    /// <summary>How long the refresh loop waits after the server starts before it asks any tracker, read once from the server configuration.</summary>
    public sealed record RefreshStartDelay
    {
        public const string ConfigurationKey = "PeriodicRefresh:StartDelayMinutes";

        private const int DefaultMinutes = 10;

        public RefreshStartDelay(TimeSpan value)
        {
            Value = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        public TimeSpan Value { get; }

        /// <summary>A host without a configuration, or a configuration without the key, waits the shipped default.</summary>
        public static RefreshStartDelay From(IConfiguration? configuration)
            => new(TimeSpan.FromMinutes(configuration?.GetValue(ConfigurationKey, DefaultMinutes) ?? DefaultMinutes));
    }
}
