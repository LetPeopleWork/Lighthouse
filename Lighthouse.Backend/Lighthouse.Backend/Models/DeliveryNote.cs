namespace Lighthouse.Backend.Models
{
    public class DeliveryNote : IEntity
    {
        // EF builds stored notes through this; code writes one with Write.
        private DeliveryNote()
        {
        }

        public int Id { get; set; }

        public int DeliveryId { get; private set; }

        public string Text { get; private set; } = string.Empty;

        /// <summary>
        /// A genuine instant, so the global <c>Properties&lt;DateTime&gt;()</c> converter is correct
        /// for it. The day a reader sees is reduced from this once, server-side, in the instance's
        /// own zone - the client is never handed an instant to turn into a day itself.
        /// </summary>
        public DateTime CreatedAt { get; private set; }

        public DateTime? LastEditedAt { get; private set; }

        /// <summary>
        /// Null on an instance with authentication switched off, where there is nobody to name. That
        /// is the value the "may I change this note" rule is written around, so it must stay nullable.
        /// </summary>
        public int? AuthorUserProfileId { get; private set; }

        /// <summary>
        /// The author's name as it stood when the note was written. Held separately from the profile
        /// so a durable record does not silently re-label itself when somebody is renamed or removed.
        /// </summary>
        public string? AuthorDisplayName { get; private set; }

        public static DeliveryNote Write(int deliveryId, DeliveryNoteText text, DateTime createdAt, int? authorProfileId, string? authorDisplayName)
        {
            return new DeliveryNote
            {
                DeliveryId = deliveryId,
                Text = text.Text,
                CreatedAt = createdAt,
                AuthorUserProfileId = authorProfileId,
                AuthorDisplayName = authorDisplayName,
            };
        }

        public void Edit(DeliveryNoteText text, DateTime at)
        {
            Text = text.Text;
            LastEditedAt = at;
        }

        public bool MayBeChangedBy(int? callerProfileId)
        {
            return new NoteSignature(AuthorUserProfileId).MayBeChangedBy(callerProfileId);
        }
    }
}
