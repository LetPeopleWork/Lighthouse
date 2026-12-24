using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Promises.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Promises.Adapters.Persistence
{
    public sealed class DeliveryNoteStore(LighthouseAppContext context) : IDeliveryNoteStore
    {
        public async Task<IReadOnlyList<DeliveryNote>> NotesNewestFirst(int deliveryId, CancellationToken cancellationToken)
            => await context.DeliveryNotes
                .Where(note => note.DeliveryId == deliveryId)
                .OrderByDescending(note => note.CreatedAt)
                .ThenByDescending(note => note.Id)
                .ToListAsync(cancellationToken);

        // Scoped by Delivery as well as id: a note reached through a Delivery it does not belong
        // to is either a mistake or an attempt, and neither should find anything.
        public Task<DeliveryNote?> Find(int deliveryId, int noteId, CancellationToken cancellationToken)
            => context.DeliveryNotes.SingleOrDefaultAsync(note => note.Id == noteId && note.DeliveryId == deliveryId, cancellationToken);

        public void Add(DeliveryNote note) => context.DeliveryNotes.Add(note);

        public void Remove(DeliveryNote note) => context.DeliveryNotes.Remove(note);

        public Task Save(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
    }
}
