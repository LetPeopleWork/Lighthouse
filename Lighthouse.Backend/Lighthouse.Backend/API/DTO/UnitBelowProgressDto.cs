using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>One unit below an item that the reader may open, with how many of the item's directly-below children it holds and how many are done.</summary>
    public sealed record UnitBelowProgressDto(int Id, string Name, int Level, int Done, int Total)
    {
        public static UnitBelowProgressDto Of(ItemsHeldByUnit held) => new(held.Id, held.Name, held.Level, held.Done, held.Total);
    }
}
