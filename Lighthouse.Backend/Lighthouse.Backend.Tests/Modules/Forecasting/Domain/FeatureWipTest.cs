using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>A Feature WIP is a whole number of at least 1: a smaller request is refused with its reason, and a smaller stored value reads as 1.</summary>
    [TestFixture]
    public class FeatureWipTest
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(int.MaxValue)]
        public void A_request_of_at_least_1_is_accepted_as_asked(int asked)
        {
            var answer = FeatureWip.Requested(asked);

            Assert.That(answer, Is.TypeOf<FeatureWipRequest.Accepted>().With.Property(nameof(FeatureWipRequest.Accepted.FeatureWip)).With.Property(nameof(FeatureWip.Value)).EqualTo(asked));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void A_request_below_1_is_refused_and_names_what_was_asked_for(int asked)
        {
            var answer = FeatureWip.Requested(asked);

            Assert.That(answer, Is.EqualTo(new FeatureWipRequest.Refused($"must be a whole number of at least 1, and {asked} was asked for")));
        }

        [TestCase(int.MinValue, 1)]
        [TestCase(-1, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        public void A_stored_value_carries_over_as_at_least_1(int stored, int expected)
            => Assert.That(FeatureWip.CarriedOverFrom(stored).Value, Is.EqualTo(expected));
    }
}
