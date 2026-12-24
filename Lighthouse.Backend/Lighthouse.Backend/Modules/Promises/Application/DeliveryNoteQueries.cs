using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    public sealed class DeliveryNoteQueries(IDeliveryNoteStore store)
    {
        public Task<IReadOnlyList<DeliveryNote>> NotesOf(int deliveryId, CancellationToken cancellationToken)
            => store.NotesNewestFirst(deliveryId, cancellationToken);
    }
}
