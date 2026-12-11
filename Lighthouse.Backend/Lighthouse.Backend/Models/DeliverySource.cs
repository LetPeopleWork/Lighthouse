namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// The source a Delivery follows, always named in full. Without a name, every refresh would look
    /// for nothing and answer that the source is gone.
    /// </summary>
    public sealed class DeliverySource
    {
        private DeliverySource(string key, string reference)
        {
            Key = key;
            Reference = reference;
        }

        public string Key { get; }

        public string Reference { get; }

        /// <exception cref="InvalidValueException">The key or the reference is missing or empty.</exception>
        public static DeliverySource Named(string? key, string? reference)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(reference))
            {
                throw new InvalidValueException("A source-bound delivery must name the source it follows");
            }

            return new DeliverySource(key, reference);
        }
    }
}
