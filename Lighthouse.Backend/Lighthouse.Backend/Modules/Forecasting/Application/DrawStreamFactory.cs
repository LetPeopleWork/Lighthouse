using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// Every run of one day starts from the same number, so asking again gives the same dates and a date that
    /// moves within a day moved because something it is computed from changed. The next day starts from another
    /// number, so no forecast keeps the sampling error of a single draw for good.
    ///
    /// The day is the instance's own, the one a forecast is counted from.
    /// </summary>
    public sealed class DrawStreamFactory(ILighthouseClock clock) : IDrawStreamFactory
    {
        public IDrawStream ForOneRun() => new AddressableDrawStream(clock.Today.DayNumber);
    }
}
