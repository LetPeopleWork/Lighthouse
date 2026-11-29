namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>
    /// How many Features a Team works on at once: a whole number of at least one. There is no off mode, so a request
    /// below one is refused, and a stored value below one, which only an earlier release could write, reads as one.
    /// </summary>
    public sealed record FeatureWip
    {
        public const int Least = 1;

        private FeatureWip(int value) => Value = value;

        public int Value { get; }

        public static FeatureWipRequest Requested(int requested)
            => requested >= Least
                ? new FeatureWipRequest.Accepted(new FeatureWip(requested))
                : new FeatureWipRequest.Refused($"must be a whole number of at least {Least}, and {requested} was asked for");

        public static FeatureWip CarriedOverFrom(int stored) => new(Math.Max(Least, stored));
    }
}
