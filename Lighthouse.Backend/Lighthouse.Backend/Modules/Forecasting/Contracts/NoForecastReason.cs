namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>Why there is no date. Each reason names one item or one Team, so a part reached twice counts once.</summary>
    public abstract record NoForecastReason
    {
        private NoForecastReason()
        {
        }

        public sealed record TeamHasNoForecast(int TeamId) : NoForecastReason;

        public sealed record ItemHasNoWorkItems(int ItemId) : NoForecastReason;

        public sealed record ItemHasNoChildren(int ItemId) : NoForecastReason;
    }
}
