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

        IEnumerable<Delivery> GetByUpperUnit(int upperUnitId);

        RecordableDeliveries GetRecordableByUpperUnit(int upperUnitId);

        RecordableDeliveries GetRecordableAboveUpperUnit(int upperUnitId);

        Task<bool> TrySaveRecomputedDeliveries();

        Delivery? GetByIdForUpdate(int id);

        int? GetUpperUnitId(int deliveryId);

        bool IsArchived(int deliveryId);

        DeliveryClosureRecord GetOrCreateClosureRecord(int deliveryId);

        IReadOnlyDictionary<int, DeliveryClosureRecord> GetClosureRecordsByDelivery(IEnumerable<int> deliveryIds);

        /// <returns>How many Deliveries the item left.</returns>
        Task<int> RemoveItemFromActiveDeliveriesOf(int itemId, int upperUnitId, CancellationToken cancellationToken);
    }
}
