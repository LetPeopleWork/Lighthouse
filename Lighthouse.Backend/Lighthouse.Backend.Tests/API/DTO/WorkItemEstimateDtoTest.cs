using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    [TestFixture]
    public class WorkItemEstimateDtoTest
    {
        private const int EstimationFieldId = 42;
        private const string StoryPoints = "Story Points";

        private static Portfolio NumericEstimationPortfolio()
            => new Portfolio { Name = "Ocean Explorer" }.OwningEstimation(new EstimationBundle(EstimationFieldId, StoryPoints, false, []));

        private static Portfolio TShirtEstimationPortfolio()
            => new Portfolio { Name = "Apollo" }.OwningEstimation(new EstimationBundle(EstimationFieldId, null, true, ["S", "M", "L"]));

        private static Feature FeatureEstimatedAs(string? estimate)
        {
            var feature = new Feature { ReferenceId = "FTR-1", Name = "Checkout revamp" };
            if (estimate != null)
            {
                feature.AdditionalFieldValues[EstimationFieldId] = estimate;
            }

            return feature;
        }

        [Test]
        public void For_OwnerWithoutAnEstimationField_IsNothing_SoNoEstimateColumnIsOffered()
        {
            var portfolio = new Portfolio { Name = "Orion" };

            var estimate = WorkItemEstimateDto.For(portfolio.OnAConnectionWithoutDefaults(), FeatureEstimatedAs("5"));

            Assert.That(estimate, Is.Null);
        }

        [Test]
        public void For_NumericEstimate_CarriesTheNumberItsLabelAndTheOwnersUnit()
        {
            var estimate = WorkItemEstimateDto.For(NumericEstimationPortfolio().OnAConnectionWithoutDefaults(), FeatureEstimatedAs("5"));

            Assert.That(estimate, Is.EqualTo(new WorkItemEstimateDto(5, "5", StoryPoints)));
        }

        [Test]
        public void For_CategoryEstimate_SortsByTheCategorysPlaceAndShowsItsName()
        {
            var estimate = WorkItemEstimateDto.For(TShirtEstimationPortfolio().OnAConnectionWithoutDefaults(), FeatureEstimatedAs("l"));

            Assert.That(estimate, Is.EqualTo(new WorkItemEstimateDto(2, "L", null)));
        }

        [TestCase("XXL")]
        [TestCase("")]
        [TestCase(null)]
        public void For_EstimateTheChartLeavesOut_IsConfiguredButEmpty(string? value)
        {
            var estimate = WorkItemEstimateDto.For(TShirtEstimationPortfolio().OnAConnectionWithoutDefaults(), FeatureEstimatedAs(value));

            Assert.That(estimate, Is.EqualTo(new WorkItemEstimateDto(null, null, null)));
        }

        [TestCase("big")]
        [TestCase(null)]
        public void For_NothingUsableInANumericField_IsConfiguredButEmpty_AndKeepsTheUnit(string? value)
        {
            var estimate = WorkItemEstimateDto.For(NumericEstimationPortfolio().OnAConnectionWithoutDefaults(), FeatureEstimatedAs(value));

            Assert.That(estimate, Is.EqualTo(new WorkItemEstimateDto(null, null, StoryPoints)));
        }
    }
}
