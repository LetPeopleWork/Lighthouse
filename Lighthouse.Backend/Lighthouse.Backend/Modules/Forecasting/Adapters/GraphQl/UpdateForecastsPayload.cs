namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>How many forecasts were asked for. None for a leaf unit that works for no unit.</summary>
    public sealed record UpdateForecastsPayload(int Requested);
}
