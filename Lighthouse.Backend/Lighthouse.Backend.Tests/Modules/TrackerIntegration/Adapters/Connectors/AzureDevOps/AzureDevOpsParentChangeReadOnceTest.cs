using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi;
using Moq;

using static Lighthouse.Backend.Tests.TestHelpers.AzureDevOpsOrganisation;
using AdoWorkItem = Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models.WorkItem;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps
{
    /// <summary>
    /// Azure DevOps adds a parent link from the parent's side without moving the child's change date, so the sweep
    /// carries the parent the tracker names and an item whose stored parent differs is read again. These rows pin
    /// that the re-read happens once: the parent the update stores and the parent the next sweep reports must be the
    /// same text, or the item would be read on every update for ever.
    /// </summary>
    [TestFixture]
    public class AzureDevOpsParentChangeReadOnceTest
    {
        private const string TheParentOnTheTracker = "7";

        [Test]
        public async Task AnItemWhoseParentWasAddedFromTheParentsSideIsReadOnTheFirstUpdateAndNotOnTheSecond()
        {
            var tracker = new TrackerOfOneFeature();
            var stored = await tracker.ReadEveryFeature();
            tracker.TheParentLinkIsAddedFromTheParentsSideWithoutANewChangeDate(TheParentOnTheTracker);

            var firstUpdate = await tracker.RunTheNextUpdate(stored);
            var secondUpdate = await tracker.RunTheNextUpdate(firstUpdate.Features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    firstUpdate.Features.Select(feature => (feature.ReferenceId, feature.ParentReferenceId)).ToList(),
                    Is.EqualTo(new[] { ("1", TheParentOnTheTracker) }),
                    "WHAT: the first update did not read the Feature with the parent the tracker names. WHY: the parent link was added without a new change date, so only the parent in the sweep shows it. HOW: carry the tracker's parent in the sweep stamp and compare it with the stored parent.");
                Assert.That(
                    secondUpdate.Features.Select(feature => feature.ReferenceId).ToList(),
                    Is.Empty,
                    "WHAT: the second update read the Feature again though nothing changed on the tracker. WHY: the parent the first update stored differs from the parent the sweep reports, so the Feature looks moved on every update. HOW: store and sweep the parent in the same text.");
            }
        }

        [Test]
        public async Task TheParentTheSweepStampsIsTheParentTheUpdateStoresForTheSameTrackerParent()
        {
            var tracker = new TrackerOfOneFeature();
            tracker.TheParentLinkIsAddedFromTheParentsSideWithoutANewChangeDate(TheParentOnTheTracker);

            var stamped = (await tracker.SweepEveryFeature()).Single().TrackersOwnParent;
            var stored = (await tracker.ReadEveryFeature()).Single().ParentReferenceId;

            Assert.That(
                (stamped, stored),
                Is.EqualTo((TheParentOnTheTracker, TheParentOnTheTracker)),
                "WHAT: the sweep stamp and the stored Feature name the same tracker parent in different text. WHY: a stamp that never equals the stored parent makes the Feature read on every update. HOW: derive both from the same id text of the tracker's parent.");
        }

        private sealed class TrackerOfOneFeature
        {
            private readonly AzureDevOpsWorkTrackingConnector connector;
            private readonly Portfolio portfolio;
            private string parent = string.Empty;

            public TrackerOfOneFeature()
            {
                var (subject, unit, ado) = AnAzureDevOpsPortfolioThatHolds(1);
                connector = subject;
                portfolio = unit;
                Mock.Get(ado.Client)
                    .Setup(client => client.GetWorkItemsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<IEnumerable<string>>(), It.IsAny<DateTime?>(), It.IsAny<WorkItemExpand?>(), It.IsAny<WorkItemErrorPolicy?>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
                    .Returns((IEnumerable<int> ids, IEnumerable<string> fields, DateTime? _, WorkItemExpand? expand, WorkItemErrorPolicy? _, object _, CancellationToken _) =>
                        Task.FromResult(ids.Select(id => TheFeature(id, fields?.ToList() ?? [], expand, ado.ChangedDate)).ToList()));
            }

            public void TheParentLinkIsAddedFromTheParentsSideWithoutANewChangeDate(string parentId) => parent = parentId;

            public async Task<List<Feature>> ReadEveryFeature()
                => (await connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).ToList();

            public async Task<List<RemoteRecordStamp>> SweepEveryFeature()
                => (await connector.SweepFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).ToList();

            public async Task<FeatureDownload.RemoteFeatureFetch> RunTheNextUpdate(List<Feature> stored)
            {
                var factory = new Mock<IWorkTrackingConnectorFactory>();
                factory.Setup(created => created.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector);
                var features = new Mock<IFeatureRepository>();
                features.Setup(repository => repository.GetStoredFeatureCreatedDates()).Returns(new StoredFeatures(new Dictionary<string, DateTime?>()));
                var download = new FeatureDownload(
                    Mock.Of<ILogger<FeatureDownload>>(),
                    new UpdateCancellationContext(),
                    factory.Object,
                    new ParentPlacementPolicy(Mock.Of<ILogger<ParentPlacementPolicy>>(), features.Object),
                    new RefreshFindingsReporter(Mock.Of<ILogger<RefreshFindingsReporter>>()));

                return await download.ResolveRemoteFeatureFetch(portfolio.OnItsConnection(), stored, fetchShapeChanged: false);
            }

            private AdoWorkItem TheFeature(int id, List<string> asked, WorkItemExpand? expand, DateTime? changedDate)
            {
                var everyField = new Dictionary<string, object>
                {
                    [AzureDevOpsFieldNames.State] = "Active",
                    [AzureDevOpsFieldNames.Title] = $"Feature {id}",
                    [AzureDevOpsFieldNames.WorkItemType] = "Feature",
                    [AzureDevOpsFieldNames.CreatedDate] = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc),
                    [AzureDevOpsFieldNames.StackRank] = $"{id}",
                };
                if (changedDate.HasValue)
                {
                    everyField[AzureDevOpsFieldNames.ChangedDate] = changedDate.Value;
                }

                if (parent.Length > 0)
                {
                    everyField[AzureDevOpsFieldNames.Parent] = int.Parse(parent);
                }

                var fields = everyField
                    .Where(field => asked.Contains(field.Key, StringComparer.OrdinalIgnoreCase))
                    .ToDictionary(field => field.Key, field => field.Value);
                fields[AzureDevOpsFieldNames.Id] = id;

                var item = new AdoWorkItem { Id = id, Fields = fields, Links = new ReferenceLinks() };
                item.Links.AddLink(AzureDevOpsFieldNames.UrlPropertyName, $"https://dev.azure.com/lighthouse-test/_workitems/edit/{id}");
                if (parent.Length > 0 && expand is WorkItemExpand.Relations or WorkItemExpand.All)
                {
                    item.Relations =
                    [
                        new WorkItemRelation
                        {
                            Rel = "System.LinkTypes.Hierarchy-Reverse",
                            Url = $"https://dev.azure.com/lighthouse-test/_apis/wit/workItems/{parent}",
                            Attributes = new Dictionary<string, object> { ["name"] = "Parent" },
                        },
                    ];
                }

                return item;
            }
        }
    }
}
