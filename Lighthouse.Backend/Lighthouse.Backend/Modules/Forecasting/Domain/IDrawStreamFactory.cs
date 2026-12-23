namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>
    /// Hands a forecast the numbers it will draw from. Production starts every run of a day from the same
    /// number; a test starts from a pinned one, so what it compares does not depend on the day.
    /// </summary>
    public interface IDrawStreamFactory
    {
        IDrawStream ForOneRun();
    }
}
