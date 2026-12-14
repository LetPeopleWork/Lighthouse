using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Domain;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Domain
{
    /// <summary>
    /// A default-size guess holds exactly the values it was given, copies a Portfolio's columns when it is built from
    /// them, and keeps its own copy of the states, so a later change to the caller's list does not reach it.
    /// </summary>
    public class DefaultSizeGuessTest
    {
        private static readonly string[] JustNew = ["New"];

        private static readonly string[] FunnelAndIdea = ["Funnel", "Idea"];

        private static readonly string[] AnalysisAndReady = ["Analysis", "Ready"];

        private static Portfolio APortfolioWithColumns() => new()
        {
            Id = 12,
            DefaultAmountOfWorkItemsPerFeature = 7,
            UsePercentileToCalculateDefaultAmountOfWorkItems = true,
            PercentileHistoryInDays = 45,
            DefaultWorkItemPercentile = 70,
            OverrideRealChildCountStates = ["Analysis", "Ready"],
            InfersDefaultFeatureSize = true,
        };

        [Test]
        public void A_guess_from_values_holds_each_value_under_the_Portfolio_it_names()
        {
            var guess = DefaultSizeGuess.FromValues(UnitId.ForPortfolio(4), new DefaultSizeGuessSettings(11, true, 30, 95, ["New"]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(guess.PortfolioId, Is.EqualTo(4));
                Assert.That(guess.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(11));
                Assert.That(guess.UsePercentileToCalculateDefaultAmountOfWorkItems, Is.True);
                Assert.That(guess.PercentileHistoryInDays, Is.EqualTo(30));
                Assert.That(guess.DefaultWorkItemPercentile, Is.EqualTo(95));
                Assert.That(guess.OverrideRealChildCountStates, Is.EqualTo(JustNew));
            }
        }

        [Test]
        public void A_guess_for_a_new_Portfolio_is_keyed_through_that_Portfolio_and_holds_each_value()
        {
            var portfolio = new Portfolio();

            var guess = DefaultSizeGuess.ForNewPortfolio(portfolio, new DefaultSizeGuessSettings(3, false, null, 50, ["Funnel", "Idea"]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(guess.Portfolio, Is.SameAs(portfolio));
                Assert.That(guess.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(3));
                Assert.That(guess.UsePercentileToCalculateDefaultAmountOfWorkItems, Is.False);
                Assert.That(guess.PercentileHistoryInDays, Is.Null);
                Assert.That(guess.DefaultWorkItemPercentile, Is.EqualTo(50));
                Assert.That(guess.OverrideRealChildCountStates, Is.EqualTo(FunnelAndIdea));
            }
        }

        [Test]
        public void A_guess_copied_from_a_Portfolio_holds_its_id_and_every_column()
        {
            var guess = DefaultSizeGuess.CopiedFrom(APortfolioWithColumns());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(guess.PortfolioId, Is.EqualTo(12));
                Assert.That(guess.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(7));
                Assert.That(guess.UsePercentileToCalculateDefaultAmountOfWorkItems, Is.True);
                Assert.That(guess.PercentileHistoryInDays, Is.EqualTo(45));
                Assert.That(guess.DefaultWorkItemPercentile, Is.EqualTo(70));
                Assert.That(guess.OverrideRealChildCountStates, Is.EqualTo(AnalysisAndReady));
            }
        }

        [Test]
        public void A_guess_that_takes_a_Portfolios_columns_replaces_what_it_held_and_keeps_its_Portfolio()
        {
            var guess = DefaultSizeGuess.FromValues(UnitId.ForPortfolio(12), new DefaultSizeGuessSettings(1, false, 10, 20, ["Old"]));

            guess.TakeTheColumnsOf(APortfolioWithColumns());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(guess.InfersDefaultFeatureSize, Is.True);
                Assert.That(guess.PortfolioId, Is.EqualTo(12));
                Assert.That(guess.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(7));
                Assert.That(guess.UsePercentileToCalculateDefaultAmountOfWorkItems, Is.True);
                Assert.That(guess.PercentileHistoryInDays, Is.EqualTo(45));
                Assert.That(guess.DefaultWorkItemPercentile, Is.EqualTo(70));
                Assert.That(guess.OverrideRealChildCountStates, Is.EqualTo(AnalysisAndReady));
            }
        }

        [Test]
        public void A_guess_keeps_its_own_copy_of_the_states_it_was_given()
        {
            List<string> states = ["New"];
            var guess = DefaultSizeGuess.FromValues(UnitId.ForPortfolio(4), new DefaultSizeGuessSettings(11, false, 30, 95, states));

            states.Add("Later");

            Assert.That(guess.OverrideRealChildCountStates, Is.EqualTo(JustNew));
        }

        [Test]
        public void A_guess_copied_for_a_new_Portfolio_is_keyed_through_that_Portfolio_and_holds_every_column()
        {
            var portfolio = APortfolioWithColumns();

            var guess = DefaultSizeGuess.CopiedForNewPortfolio(portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(guess.Portfolio, Is.SameAs(portfolio));
                Assert.That(guess.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(7));
                Assert.That(guess.UsePercentileToCalculateDefaultAmountOfWorkItems, Is.True);
                Assert.That(guess.PercentileHistoryInDays, Is.EqualTo(45));
                Assert.That(guess.DefaultWorkItemPercentile, Is.EqualTo(70));
                Assert.That(guess.OverrideRealChildCountStates, Is.EqualTo(AnalysisAndReady));
                Assert.That(guess.InfersDefaultFeatureSize, Is.True);
            }
        }
    }
}
