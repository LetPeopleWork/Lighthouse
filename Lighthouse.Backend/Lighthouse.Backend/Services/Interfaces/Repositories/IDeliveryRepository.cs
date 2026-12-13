using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IDeliveryRepository
    {
        Delivery? GetById(int id);

        void Add(Delivery item);

        void Remove(int id);

        void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken);

        Task Save();

        IEnumerable<Delivery> GetByPortfolioAsync(int portfolioId);

        RecordableDeliveries GetRecordableByPortfolio(int portfolioId);

        Task<bool> TrySaveRecomputedDeliveries();

        Delivery? GetByIdForUpdate(int id);

        int? GetPortfolioId(int deliveryId);

        bool IsArchived(int deliveryId);

        DeliveryClosureRecord GetOrCreateClosureRecord(int deliveryId);

        IReadOnlyDictionary<int, DeliveryClosureRecord> GetClosureRecordsByDelivery(IEnumerable<int> deliveryIds);

        /// <returns>How many Deliveries the item left.</returns>
        Task<int> RemoveItemFromActiveDeliveriesOf(int itemId, int upperUnitId, CancellationToken cancellationToken);
    }
}
