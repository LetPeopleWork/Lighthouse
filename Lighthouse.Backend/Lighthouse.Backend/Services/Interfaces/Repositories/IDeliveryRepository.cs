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

        /// <summary>The Deliveries of a Portfolio with their Features but none of the Features' forecast rows, for a reader that asks the forecast port.</summary>
        IEnumerable<Delivery> GetByPortfolioWithoutForecasts(int portfolioId);

        /// <summary>The same as <see cref="GetRecordableByPortfolio"/>, without the Features' forecast rows.</summary>
        RecordableDeliveries GetRecordableByPortfolioWithoutForecasts(int portfolioId);

        Task<bool> TrySaveRecomputedDeliveries();

        Delivery? GetByIdForUpdate(int id);

        List<Feature> GetFeaturesByIds(IEnumerable<int> featureIds);

        int? GetPortfolioId(int deliveryId);

        bool IsArchived(int deliveryId);

        DeliveryClosureRecord GetOrCreateClosureRecord(int deliveryId);

        IReadOnlyDictionary<int, DeliveryClosureRecord> GetClosureRecordsByDelivery(IEnumerable<int> deliveryIds);
    }
}
