namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>Who holds an item above the leaf units. Each change is conditional, so two upper units never both hold one.</summary>
    public interface IItemHolders
    {
        /// <returns>Whether the upper unit holds the item afterwards: it took it while nobody held it, or held it already.</returns>
        Task<bool> TakeIfUnheld(int itemId, int upperUnitId, CancellationToken cancellationToken);

        /// <returns>Whether the upper unit held the item and has now let it go.</returns>
        Task<bool> Release(int itemId, int upperUnitId, CancellationToken cancellationToken);
    }
}
