namespace Lighthouse.Backend.Models.Forecast
{
    // A contributing (team, feature) pair joined to the forecast row covering it. Forecast is null when
    // the pair has remaining work but no row at all, which must surface as "cannot forecast".
    internal sealed record DeliveryForecastRow(int TeamId, WhenForecast? Forecast);
}
