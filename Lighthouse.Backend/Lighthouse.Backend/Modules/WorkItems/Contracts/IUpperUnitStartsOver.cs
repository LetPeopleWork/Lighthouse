using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>
    /// An upper unit whose query now asks a different question starts from nothing: it gives up every item it claims or
    /// holds, as a refresh whose query no longer returns them would. Each item it held leaves it, so the item also
    /// leaves that unit's active Deliveries.
    /// </summary>
    public interface IUpperUnitStartsOver
    {
        Task LetGoOfEveryItem(Portfolio upperUnit);
    }
}
