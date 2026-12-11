namespace Lighthouse.Backend.Models
{
    /// <summary>That a Delivery holds a Feature. It names the Feature by id only, so reading it loads no Feature.</summary>
    public class DeliveryFeature(int featureId)
    {
        public int DeliveryId { get; init; }

        public int FeatureId { get; init; } = featureId;
    }
}
