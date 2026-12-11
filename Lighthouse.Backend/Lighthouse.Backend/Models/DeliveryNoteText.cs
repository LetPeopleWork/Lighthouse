namespace Lighthouse.Backend.Models
{
    /// <summary>The text of a Delivery note: never blank, and held without the blank space around it.</summary>
    public sealed class DeliveryNoteText
    {
        private DeliveryNoteText(string text)
        {
            Text = text;
        }

        public string Text { get; }

        /// <exception cref="InvalidValueException">The text is missing or only blank space.</exception>
        public static DeliveryNoteText Of(string? raw)
        {
            var text = raw?.Trim();

            if (string.IsNullOrEmpty(text))
            {
                throw new InvalidValueException("A note needs some text.");
            }

            return new DeliveryNoteText(text);
        }
    }
}
