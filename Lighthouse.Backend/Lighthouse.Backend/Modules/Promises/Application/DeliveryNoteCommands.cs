using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>
    /// Finding a note is a call of its own: the caller must know that the note exists before it asks who the author is,
    /// because asking stores a user profile for somebody who has none yet.
    /// </summary>
    public sealed class DeliveryNoteCommands(IDeliveryNoteStore store)
    {
        public Task<DeliveryNote?> Find(int deliveryId, int noteId, CancellationToken cancellationToken)
            => store.Find(deliveryId, noteId, cancellationToken);

        public async Task<DeliveryNote> Add(int deliveryId, DeliveryNoteText text, DateTime now, int? authorProfileId, string? authorDisplayName, CancellationToken cancellationToken)
        {
            var note = DeliveryNote.Write(deliveryId, text, now, authorProfileId, authorDisplayName);

            store.Add(note);
            await store.Save(cancellationToken);

            return note;
        }

        public Task Edit(DeliveryNote note, DeliveryNoteText text, DateTime now, CancellationToken cancellationToken)
        {
            note.Edit(text, now);

            return store.Save(cancellationToken);
        }

        public Task Remove(DeliveryNote note, CancellationToken cancellationToken)
        {
            store.Remove(note);

            return store.Save(cancellationToken);
        }
    }
}
