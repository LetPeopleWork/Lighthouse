using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    public interface IDeliveryNoteStore
    {
        Task<IReadOnlyList<DeliveryNote>> NotesNewestFirst(int deliveryId, CancellationToken cancellationToken);

        Task<DeliveryNote?> Find(int deliveryId, int noteId, CancellationToken cancellationToken);

        void Add(DeliveryNote note);

        void Remove(DeliveryNote note);

        Task Save(CancellationToken cancellationToken);
    }
}
