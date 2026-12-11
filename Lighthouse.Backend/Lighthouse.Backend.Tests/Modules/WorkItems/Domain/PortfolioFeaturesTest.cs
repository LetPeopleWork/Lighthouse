using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Domain;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Domain
{
    /// <summary>
    /// A Portfolio's Features are extrapolated and overridden with the default size only where the Portfolio guesses
    /// the size of a Feature, and then only the Features the rule names.
    /// </summary>
    public class PortfolioFeaturesTest
    {
        private static readonly string[] Analysis = ["Analysis"];

        private static readonly Feature WithoutChildren = new() { Id = 1, State = "Analysis", StateCategory = StateCategories.Doing };

        private static readonly Feature WithChildren = new(new Team { Id = 5 }, 3) { Id = 2, State = "Build", StateCategory = StateCategories.Doing };

        private static PortfolioFeatures Holding(bool guessesTheSize)
            => new(new Portfolio { Id = 9 }, [WithoutChildren, WithChildren], guessesTheSize);

        [Test]
        public void A_Portfolio_that_guesses_the_size_extrapolates_only_the_open_Features_without_child_items()
            => Assert.That(Holding(true).ToExtrapolate(), Is.EqualTo(new[] { WithoutChildren }));

        [Test]
        public void A_Portfolio_that_does_not_guess_the_size_extrapolates_nothing()
            => Assert.That(Holding(false).ToExtrapolate(), Is.Empty);

        [Test]
        public void A_Portfolio_that_guesses_the_size_overrides_only_the_Features_in_the_named_states()
            => Assert.That(Holding(true).ToOverrideWithDefaultSize(Analysis), Is.EqualTo(new[] { WithoutChildren }));

        [Test]
        public void A_Portfolio_that_does_not_guess_the_size_overrides_nothing_even_in_a_named_state()
            => Assert.That(Holding(false).ToOverrideWithDefaultSize(Analysis), Is.Empty);
    }
}
