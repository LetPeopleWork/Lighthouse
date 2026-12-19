using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// One unit that holds items directly below an upper item: who it is, the level it sits on, how many of those items
    /// it holds and how many of them are done.
    /// </summary>
    public sealed record ItemsHeldByUnit(int Id, string Name, int Level, int Total, int Done)
    {
        public static ItemsHeldByUnit Of(Unit unit, int total, int done) => new(unit.Id, unit.Name, LevelId.Of(unit).ToNumber(), total, done);
    }
}
