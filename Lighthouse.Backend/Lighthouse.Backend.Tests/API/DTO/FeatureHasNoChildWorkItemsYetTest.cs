using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class FeatureHasNoChildWorkItemsYetTest
    {
        private static readonly JsonSerializerOptions AsTheWireWritesIt = new(JsonSerializerDefaults.Web);

        private static readonly Team Atlas = new() { Id = 1, Name = "Atlas" };

        [Test]
        public void FeatureWithoutChildWorkItemsAndNoDefaultSize_SaysItHasNoChildWorkItemsYet_OnBothPayloads()
        {
            var feature = new Feature { StateCategory = StateCategories.ToDo };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OnTheFeaturePayload(feature, OpenToTheReader.Nothing), Is.True, "The Feature payload must carry hasNoChildWorkItemsYet = true for a childless Feature that is not sized by default, so the detail views can say why it shows 0.");
                Assert.That(OnTheListRow(feature, OpenToTheReader.Nothing), Is.True, "The Feature list row must carry hasNoChildWorkItemsYet = true for the same Feature, so the Portfolio list can say why it shows 0.");
            }
        }

        [Test]
        public void FeatureSizedByTheDefault_DoesNotClaimToHaveNoChildWorkItemsYet()
        {
            var feature = new Feature { StateCategory = StateCategories.Doing, IsUsingDefaultFeatureSize = true };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OnTheFeaturePayload(feature, OpenToTheReader.Nothing), Is.False, "A Feature counted by the default size has its own warning; the note would claim a cause that is false. The payload must carry hasNoChildWorkItemsYet = false.");
                Assert.That(OnTheListRow(feature, OpenToTheReader.Nothing), Is.False, "A Feature counted by the default size has its own warning on the list row too. The row must carry hasNoChildWorkItemsYet = false.");
            }
        }

        [Test]
        public void FeatureWithChildWorkItems_DoesNotClaimToHaveNoChildWorkItemsYet()
        {
            var feature = new Feature([(Atlas, 3, 5)]) { StateCategory = StateCategories.Doing };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OnTheFeaturePayload(feature, OpenToTheReader.Nothing), Is.False, "A Feature with real child Work Items must not say it has none.");
                Assert.That(OnTheListRow(feature, OpenToTheReader.Nothing), Is.False, "A list row with real child Work Items must not say it has none.");
            }
        }

        [Test]
        public void DoneFeatureWithoutChildWorkItems_DoesNotClaimToHaveNoChildWorkItemsYet()
        {
            var feature = new Feature { StateCategory = StateCategories.Done };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OnTheFeaturePayload(feature, OpenToTheReader.Nothing), Is.False, "A finished Feature is not waiting for child Work Items.");
                Assert.That(OnTheListRow(feature, OpenToTheReader.Nothing), Is.False, "A finished Feature's list row is not waiting for child Work Items.");
            }
        }

        [Test]
        [TestCase(false, true)]
        [TestCase(true, false)]
        public async Task A_refreshed_Feature_without_child_Work_Items_says_so_only_while_default_sizing_is_off(bool defaultSizingIsOn, bool saysNoChildWorkItemsYet)
        {
            var portfolio = new Portfolio { Id = 100, Name = "Ocean", DefaultAmountOfWorkItemsPerFeature = 4, InfersDefaultFeatureSize = defaultSizingIsOn };
            portfolio.WorkItemTypes.Add("Feature");
            portfolio.StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            portfolio.UpdateTime = TestToday.FrozenNow.UtcDateTime;
            var feature = new Feature { ReferenceId = "F-1" };
            var teams = new List<Team> { Atlas, new() { Id = 2, Name = "Pacific" } };

            var connector = new Mock<IWorkTrackingConnector>();
            connector.As<IFeatureSource>()
                .Setup(source => source.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([feature]);
            var teamRepository = new Mock<IRepository<Team>>();
            teamRepository.Setup(repository => repository.GetAll()).Returns(teams);

            var featureRepository = new Mock<IFeatureRepository>();
            featureRepository.HoldsWhatTheRefreshAdds();
            var service = new WorkItemRefreshTestBuilder()
                .WithConnector(connector.Object)
                .WithDefaultSizeGuessStore(new Lighthouse.Backend.Tests.TestDoubles.SizeGuessFromTheColumns(_ => portfolio))
                .WithFeatureRepository(featureRepository.Object)
                .WithTeamRepository(teamRepository.Object)
                .BuildPortfolioRefresh();

            await service.UpdateFeaturesForPortfolio(portfolio.OnItsConnection());

            var refreshed = featureRepository.TheFeaturesAddedFor(portfolio.Id).Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(OnTheFeaturePayload(refreshed, OpenToTheReader.Teams(teams)), Is.EqualTo(saysNoChildWorkItemsYet), $"After a refresh with default sizing {(defaultSizingIsOn ? "on" : "off")}, the Feature payload must carry hasNoChildWorkItemsYet = {saysNoChildWorkItemsYet}.");
                Assert.That(OnTheListRow(refreshed, OpenToTheReader.Teams(teams)), Is.EqualTo(saysNoChildWorkItemsYet), $"After a refresh with default sizing {(defaultSizingIsOn ? "on" : "off")}, the list row must carry hasNoChildWorkItemsYet = {saysNoChildWorkItemsYet}.");
            }
        }

        private static bool? OnTheFeaturePayload(Feature feature, UnitsOpenToReader openToReader)
        {
            var dto = new FeatureDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, [], false, null, openToReader);
            return ReadTheFlag(dto);
        }

        private static bool? OnTheListRow(Feature feature, UnitsOpenToReader openToReader)
        {
            var dto = new FeatureListRowDto(feature, ForecastsArrangedForTheFeatures.Of(feature), TestToday.Clock, [], false, openToReader);
            return ReadTheFlag(dto);
        }

        private static bool? ReadTheFlag(object dto)
        {
            var wire = JsonNode.Parse(JsonSerializer.Serialize(dto, dto.GetType(), AsTheWireWritesIt))!.AsObject();
            return wire["hasNoChildWorkItemsYet"]?.GetValue<bool>();
        }
    }
}
