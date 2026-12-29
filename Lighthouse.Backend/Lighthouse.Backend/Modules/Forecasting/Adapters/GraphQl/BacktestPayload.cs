using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>One backtest, or why the days asked for cannot be backtested: never both, and never neither.</summary>
    public sealed record BacktestPayload
    {
        private BacktestPayload(BacktestAnswer? backtest, BacktestRefusal? refusal)
        {
            Backtest = backtest;
            Refusal = refusal;
        }

        public BacktestAnswer? Backtest { get; }

        public BacktestRefusal? Refusal { get; }

        public static BacktestPayload Of(Backtest backtest) => new(BacktestAnswer.Of(backtest), null);

        public static BacktestPayload Refused(BacktestRefusalReason reason) => new(null, new BacktestRefusal(reason));
    }
}
