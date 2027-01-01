using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;

using static Lighthouse.Backend.Tests.TestHelpers.AzureDevOpsOrganisation;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps
{
    /// <summary>What a Feature carries after it was read: its dates, its tags, its size and its owner.</summary>
    [TestFixture]
    public class AzureDevOpsFeatureReadTest
    {
        private const int TheOnlyFeature = 1;

        private const string TheField = "Custom.TheField";

        private const string TheNameItIsDisplayedUnder = "The Field";

        private static readonly string[] TheTwoTags = ["Release1", "TagTest"];

        [Test]
        public async Task GetFeaturesForPortfolio_DatesAFeatureByTheStatesItsOwnerCountsAsDone()
        {
            var whenItStarted = new DateTime(2026, 8, 3, 9, 0, 0, DateTimeKind.Utc);
            var whenItWasResolved = new DateTime(2026, 8, 5, 14, 30, 0, DateTimeKind.Utc);
            var (subject, portfolio, ado) = AnAzureDevOpsPortfolioThatHolds(TheOnlyFeature);
            portfolio.DoneStates = ["Resolved"];
            ado.StateOfEveryItem = "Resolved";
            ado.StateHistoryOfEveryItem =
            [
                ("New", new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc)),
                ("Active", whenItStarted),
                ("Resolved", whenItWasResolved),
            ];

            var feature = await TheFeatureReadBy(subject, portfolio);

            Assert.That((feature.StartedDate, feature.ClosedDate), Is.EqualTo(((DateTime?)whenItStarted, (DateTime?)whenItWasResolved)));
        }

        [Test]
        public async Task GetFeaturesForPortfolio_ReadsEachTagWithoutTheSpacesAroundIt()
        {
            var (subject, portfolio, ado) = AnAzureDevOpsPortfolioThatHolds(TheOnlyFeature);
            ado.FurtherFieldsOfEveryItem[AzureDevOpsFieldNames.Tags] = "Release1; TagTest";

            var feature = await TheFeatureReadBy(subject, portfolio);

            Assert.That(feature.Tags, Is.EqualTo(TheTwoTags));
        }

        [Test]
        public async Task GetFeaturesForPortfolio_WhoseOwnerNamesNoFieldForThem_HasNoOwnerAndNoSize()
        {
            var (subject, portfolio, _) = AnAzureDevOpsPortfolioThatHolds(TheOnlyFeature);

            var feature = await TheFeatureReadBy(subject, portfolio);

            Assert.That((feature.OwningTeam, feature.EstimatedSize), Is.EqualTo((string.Empty, 0)));
        }

        [TestCase(2.5, 2)]
        [TestCase("Large", 0)]
        public async Task GetFeaturesForPortfolio_ReadsTheSizeFromTheFieldItsOwnerNames(object whatTheFieldHolds, int expectedSize)
        {
            var (subject, portfolio, ado) = AnAzureDevOpsPortfolioThatHolds(TheOnlyFeature);
            portfolio.OwnSizeEstimateField(TheIdOfAFieldNamedBy(TheField, portfolio, ado, whatTheFieldHolds));

            var feature = await TheFeatureReadBy(subject, portfolio);

            Assert.That(feature.EstimatedSize, Is.EqualTo(expectedSize));
        }

        [TestCase("custom.thefield")]
        [TestCase("the field")]
        public async Task GetFeaturesForPortfolio_ReadsTheOwnerFromAFieldNamedInAnotherCase(string reference)
        {
            var (subject, portfolio, ado) = AnAzureDevOpsPortfolioThatHolds(TheOnlyFeature);
            portfolio.OwnFeatureOwnerField(TheIdOfAFieldNamedBy(reference, portfolio, ado, "Team Phoenix"));

            var feature = await TheFeatureReadBy(subject, portfolio);

            Assert.That(feature.OwningTeam, Is.EqualTo("Team Phoenix"));
        }

        private static int TheIdOfAFieldNamedBy(string reference, Portfolio portfolio, AzureDevOpsOrganisation ado, object whatItHolds)
        {
            ado.FieldsTheOrganisationHolds.Add(new WorkItemField2 { Name = TheNameItIsDisplayedUnder, ReferenceName = TheField });
            ado.FurtherFieldsOfEveryItem[TheField] = whatItHolds;

            var definition = new AdditionalFieldDefinition { Id = 1, DisplayName = "Anything", Reference = reference };
            portfolio.StoredOn.AdditionalFieldDefinitions.Add(definition);

            return definition.Id;
        }

        private static async Task<Feature> TheFeatureReadBy(AzureDevOpsWorkTrackingConnector subject, Portfolio portfolio)
            => (await subject.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Single();
    }
}
