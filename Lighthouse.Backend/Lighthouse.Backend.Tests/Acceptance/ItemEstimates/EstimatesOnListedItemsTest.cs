using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ItemEstimates
{
    /// <summary>
    /// Every item a Work Items dialog can list carries the estimate the Estimation chart would plot it at, read from the
    /// estimation field of the unit that was asked. The answers are read as the browser gets them.
    /// </summary>
    [TestFixture]
    public class EstimatesOnListedItemsTest
    {
        private const string EstimateField = "estimate";
        private const string ValueField = "value";
        private const string DisplayValueField = "displayValue";
        private const string UnitField = "unit";
        private const string StoryPoints = "Story Points";
        private const string BlockedTag = "blocked-guard";

        private const string Throughput = "throughput";
        private const string Arrivals = "arrivals";
        private const string Started = "started";
        private const string WipOverTime = "wipOverTime";
        private const string CycleTimeData = "cycleTimeData";
        private const string Wip = "wip";
        private const string BlockedItemsAtDate = "blockedItemsAtDate";
        private const string AllFeaturesForSizeChart = "allFeaturesForSizeChart";
        private const string FeaturesInProgress = "featuresInProgress";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly DateTime WindowEnd = Today.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);

        private static readonly DateTime WindowStart = WindowEnd.AddDays(-13);

        // The estimated upper unit's Features whose category is in its list, so the chart can place them.
        private static readonly string[] MappedFeatures = ["FTR-1", "FC-2", "FP-1"];

        private static readonly JsonSerializerOptions AsSent = new(JsonSerializerDefaults.Web);

        private ServicePortHarness harness = null!;

        private int estimatedLeafUnit;
        private int plainLeafUnit;
        private int estimatedUpperUnit;
        private int plainUpperUnit;
        private int parentFeatureId;

        [SetUp]
        public void GiveBothLevelsAUnitThatEstimatesAndOneThatDoesNot()
        {
            harness = new ServicePortHarness(RegisterTheProduct);
            SeedTheUnitsAndTheirItems();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_item_the_estimate_chart_of_a_leaf_unit_plots_is_listed_with_the_same_estimate()
            => AssertEveryPlottedItemListsItsPointsEstimate(
                await Sent<TeamMetricsController>(metrics => metrics.GetEstimationVsCycleTimeData(estimatedLeafUnit, WindowStart, WindowEnd)),
                await RowsOfTheLeafUnit(estimatedLeafUnit, CycleTimeData));

        [Test]
        public async Task Every_item_the_estimate_chart_of_an_upper_unit_plots_is_listed_with_the_same_estimate()
            => AssertEveryPlottedItemListsItsPointsEstimate(
                await Sent<PortfolioMetricsController>(metrics => metrics.GetEstimationVsCycleTimeData(estimatedUpperUnit, WindowStart, WindowEnd)),
                await RowsOfTheUpperUnit(estimatedUpperUnit, CycleTimeData));

        [TestCase(Throughput)]
        [TestCase(Arrivals)]
        [TestCase(WipOverTime)]
        [TestCase(CycleTimeData)]
        [TestCase(Wip)]
        [TestCase(BlockedItemsAtDate)]
        public async Task A_leaf_unit_that_estimates_lists_every_item_with_an_estimate_in_its_unit(string list)
        {
            var (rows, body) = await RowsOfTheLeafUnit(estimatedLeafUnit, list);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Is.Not.Empty, $"The seeded items must show up in {list}. Body: {body}");
                foreach (var row in rows)
                {
                    Assert.That(TextOf(EstimateOf(row), UnitField), Is.EqualTo(StoryPoints), $"{ReferenceOf(row)} in {list}. Body: {body}");
                }
            }
        }

        [TestCase(Throughput)]
        [TestCase(Started)]
        [TestCase(Arrivals)]
        [TestCase(WipOverTime)]
        [TestCase(CycleTimeData)]
        [TestCase(Wip)]
        [TestCase(AllFeaturesForSizeChart)]
        [TestCase(BlockedItemsAtDate)]
        public async Task An_upper_unit_that_estimates_lists_every_item_with_an_estimate(string list)
        {
            var (rows, body) = await RowsOfTheUpperUnit(estimatedUpperUnit, list);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Is.Not.Empty, $"The seeded Features must show up in {list}. Body: {body}");
                foreach (var row in rows)
                {
                    var estimate = EstimateOf(row);
                    Assert.That(estimate?.ValueKind, Is.EqualTo(JsonValueKind.Object), $"{ReferenceOf(row)} in {list}. Body: {body}");
                    if (ReferenceOf(row) is { } reference && MappedFeatures.Contains(reference))
                    {
                        Assert.That(TextOf(estimate, DisplayValueField), Is.Not.Null, $"{reference} in {list}. Body: {body}");
                        Assert.That(NumberOf(estimate, ValueField), Is.Not.Null, $"{reference} in {list}. Body: {body}");
                    }
                }
            }
        }

        [TestCase(Throughput)]
        [TestCase(CycleTimeData)]
        [TestCase(Wip)]
        public async Task A_leaf_unit_that_does_not_estimate_lists_every_item_without_an_estimate(string list)
        {
            var (rows, body) = await RowsOfTheLeafUnit(plainLeafUnit, list);

            AssertEveryRowSaysEstimationIsNotSetUp(rows, list, body);
        }

        [TestCase(Throughput)]
        [TestCase(CycleTimeData)]
        [TestCase(Wip)]
        public async Task An_upper_unit_that_does_not_estimate_lists_every_item_without_an_estimate(string list)
        {
            var (rows, body) = await RowsOfTheUpperUnit(plainUpperUnit, list);

            AssertEveryRowSaysEstimationIsNotSetUp(rows, list, body);
        }

        [Test]
        public async Task Features_in_progress_of_a_leaf_unit_have_no_single_unit_to_estimate_them()
        {
            var (rows, body) = RowsIn(await Sent<TeamMetricsController>(metrics => metrics.GetFeaturesInProgress(estimatedLeafUnit, WindowEnd)));

            AssertEveryRowSaysEstimationIsNotSetUp(rows, FeaturesInProgress, body);
        }

        [Test]
        public async Task Features_asked_for_by_number_have_no_single_unit_to_estimate_them()
        {
            var (rows, body) = RowsIn(await Sent<FeaturesController>(features => features.GetFeatureDetailsById([parentFeatureId])));

            AssertEveryRowSaysEstimationIsNotSetUp(rows, "features/ids", body);
        }

        // The list of Features by number also orders them and reads their dependencies, which these scenarios do not judge.
        private static void RegisterTheProduct(IServiceCollection services)
        {
            ControllersAtThePort.Register(services, Today);
            services.AddSingleton(Mock.Of<IFeaturePositionMap>(map => map.GetAsync(default) == Task.FromResult<IReadOnlyDictionary<int, int>>(new Dictionary<int, int>())));
            var mayMoveNothing = new Mock<IFeatureMoveAuthorization>();
            mayMoveNothing
                .Setup(moves => moves.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> features, ISet<int> _, CancellationToken _) => features.ToDictionary(feature => feature.Id, _ => new FeatureMoveVerdict(false, default, [])));
            services.AddSingleton(mayMoveNothing.Object);
            services.AddSingleton(Mock.Of<IFeatureRankingService>());
            services.TryAddSingleton(Mock.Of<IFeatureOrderingPolicyProvider>());
            services.TryAddSingleton(Mock.Of<IDependencyDecision>());
        }

        private Task<(List<JsonElement> Rows, string Body)> RowsOfTheLeafUnit(int unit, string list)
            => Rows<TeamMetricsController>(metrics => list switch
            {
                Throughput => metrics.GetThroughput(unit, WindowStart, WindowEnd),
                Arrivals => metrics.GetArrivals(unit, WindowStart, WindowEnd),
                WipOverTime => metrics.GetWorkInProgressOverTime(unit, WindowStart, WindowEnd),
                CycleTimeData => metrics.GetCycleTimeDataForTeam(unit, WindowStart, WindowEnd),
                Wip => metrics.GetCurrentWipForTeam(unit, WindowEnd),
                BlockedItemsAtDate => metrics.GetBlockedItemsAtDate(unit, WindowEnd),
                _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Name a list of a leaf unit."),
            });

        private Task<(List<JsonElement> Rows, string Body)> RowsOfTheUpperUnit(int unit, string list)
            => Rows<PortfolioMetricsController>(metrics => list switch
            {
                Throughput => metrics.GetThroughput(unit, WindowStart, WindowEnd),
                Started => metrics.GetStartedItems(unit, WindowStart, WindowEnd),
                Arrivals => metrics.GetArrivals(unit, WindowStart, WindowEnd),
                WipOverTime => metrics.GetFeaturesInProgressOverTime(unit, WindowStart, WindowEnd),
                CycleTimeData => metrics.GetCycleTimeData(unit, WindowStart, WindowEnd),
                Wip => metrics.GetInProgressFeatures(unit, WindowEnd),
                AllFeaturesForSizeChart => metrics.GetAllFeaturesForSizeChart(unit, WindowStart, WindowEnd),
                BlockedItemsAtDate => metrics.GetBlockedItemsAtDate(unit, WindowEnd),
                _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Name a list of an upper unit."),
            });

        private async Task<(List<JsonElement> Rows, string Body)> Rows<TController>(Func<TController, object> question)
            where TController : Microsoft.AspNetCore.Mvc.ControllerBase
            => RowsIn(await Sent(question));

        private async Task<JsonElement> Sent<TController>(Func<TController, object> question)
            where TController : Microsoft.AspNetCore.Mvc.ControllerBase
        {
            var answer = await harness.Ask(question);

            return JsonSerializer.SerializeToElement(answer, answer.GetType(), AsSent);
        }

        private static (List<JsonElement> Rows, string Body) RowsIn(JsonElement answer)
        {
            var rows = new List<JsonElement>();
            if (answer.ValueKind == JsonValueKind.Array)
            {
                rows.AddRange(answer.EnumerateArray());
            }
            else if (answer.TryGetProperty("items", out var items))
            {
                rows.AddRange(items.EnumerateArray());
            }
            else
            {
                foreach (var bucket in answer.GetProperty("workItemsPerUnitOfTime").EnumerateObject())
                {
                    rows.AddRange(bucket.Value.EnumerateArray());
                }
            }

            return (rows, answer.GetRawText());
        }

        private static void AssertEveryPlottedItemListsItsPointsEstimate(JsonElement chart, (List<JsonElement> Rows, string Body) listed)
        {
            var points = chart.GetProperty("dataPoints").EnumerateArray().ToList();
            var rowsById = listed.Rows.ToDictionary(row => row.GetProperty("id").GetInt32());
            var chartBody = chart.GetRawText();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(points, Has.Count.GreaterThanOrEqualTo(2), $"The chart must plot the seeded items. Body: {chartBody}");
                foreach (var point in points)
                {
                    foreach (var id in point.GetProperty("workItemIds").EnumerateArray().Select(element => element.GetInt32()))
                    {
                        Assert.That(rowsById.TryGetValue(id, out var row), Is.True, $"Plotted item {id} has no row. Body: {listed.Body}");
                        var estimate = EstimateOf(row);
                        var plottedLabel = TextOf(point, "estimationDisplayValue");
                        var plottedValue = NumberOf(point, "estimationNumericValue");
                        Assert.That(plottedLabel, Is.Not.Null, $"Point of {id} has no label. Body: {chartBody}");
                        Assert.That(plottedValue, Is.Not.Null, $"Point of {id} has no value. Body: {chartBody}");
                        Assert.That(TextOf(estimate, DisplayValueField), Is.EqualTo(plottedLabel), listed.Body);
                        Assert.That(NumberOf(estimate, ValueField), Is.EqualTo(plottedValue), listed.Body);
                    }
                }
            }
        }

        private static void AssertEveryRowSaysEstimationIsNotSetUp(List<JsonElement> rows, string endpoint, string body)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Is.Not.Empty, $"The seeded rows must show up in {endpoint}. Body: {body}");
                foreach (var row in rows)
                {
                    Assert.That(KindOf(row, EstimateField), Is.EqualTo(JsonValueKind.Null),
                        $"{ReferenceOf(row)} in {endpoint} must carry \"estimate\": null. Body: {body}");
                }
            }
        }

        // Each reader records a missing field as a failure and hands back nothing, rather than throwing,
        // so one run of a scope reports every row that is wrong instead of stopping at the first.
        private static JsonElement? EstimateOf(JsonElement? row)
        {
            var estimate = PropertyOf(row, EstimateField);
            Assert.That(estimate, Is.Not.Null, $"{ReferenceOf(row)} carries no estimate field.");
            return estimate;
        }

        private static JsonElement? PropertyOf(JsonElement? element, string field)
        {
            return element is { ValueKind: JsonValueKind.Object } value && value.TryGetProperty(field, out var property)
                ? property
                : null;
        }

        private static JsonValueKind KindOf(JsonElement? element, string field)
        {
            return PropertyOf(element, field)?.ValueKind ?? JsonValueKind.Undefined;
        }

        private static string? TextOf(JsonElement? element, string field)
        {
            return PropertyOf(element, field) is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;
        }

        private static double? NumberOf(JsonElement? element, string field)
        {
            return PropertyOf(element, field) is { ValueKind: JsonValueKind.Number } number ? number.GetDouble() : null;
        }

        private static string? ReferenceOf(JsonElement? row)
        {
            return TextOf(row, "referenceId");
        }

        private static JsonElement? FindRow(List<JsonElement> rows, string referenceId, string body)
        {
            var matches = rows.Where(row => ReferenceOf(row) == referenceId).ToList();
            Assert.That(matches, Is.Not.Empty, $"No row {referenceId}. Body: {body}");
            return matches.Count > 0 ? matches[0] : null;
        }

        private static string BlockedRuleSetMatching(string tagsFieldKey)
        {
            return WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions =
                [
                    new WorkItemRuleCondition
                    {
                        FieldKey = tagsFieldKey,
                        Operator = RuleOperators.Contains,
                        Value = BlockedTag,
                    },
                ],
            });
        }

        private void SeedTheUnitsAndTheirItems()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var estimationField = new AdditionalFieldDefinition { DisplayName = StoryPoints, Reference = "customfield_10016" };
            var connection = new WorkTrackingSystemConnection
            {
                Name = $"Connection {Guid.NewGuid():N}",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };
            connection.AdditionalFieldDefinitions.Add(estimationField);

            var estimatedTeam = new Team
            {
                Name = "Team Zenith",
                StoredOn = connection,
                DoneItemsCutoffDays = 0,
                BlockedRuleSetJson = BlockedRuleSetMatching("workitem.tags"),
            }.OwningEstimationUnit(StoryPoints);
            var plainTeam = new Team
            {
                Name = "Team Pulsar",
                StoredOn = connection,
                DoneItemsCutoffDays = 0,
            };

            context.Teams.Add(estimatedTeam);
            context.Teams.Add(plainTeam);
            context.SaveChanges();

            var fieldId = estimationField.Id;
            estimatedTeam.OwningEstimationField(fieldId);
            context.Teams.Update(estimatedTeam);
            context.SaveChanges();

            estimatedLeafUnit = estimatedTeam.Id;
            plainLeafUnit = plainTeam.Id;

            context.WorkItems.Add(ClosedItem(estimatedTeam, "C-1", fieldId, "3", closesOnDay: 7));
            context.WorkItems.Add(ClosedItem(estimatedTeam, "C-2", fieldId, "8", closesOnDay: 5));
            context.WorkItems.Add(ClosedItem(estimatedTeam, "C-3", fieldId, "", closesOnDay: 6));
            context.WorkItems.Add(InProgressItem(estimatedTeam, "P-1", fieldId, "5"));
            context.WorkItems.Add(ClosedItem(plainTeam, "C-9", fieldId, "3", closesOnDay: 7));
            context.WorkItems.Add(InProgressItem(plainTeam, "P-9", fieldId, "2"));
            context.SaveChanges();

            var estimatedPortfolio = new Portfolio
            {
                Name = "Ocean Explorer",
                StoredOn = connection,
                BlockedRuleSetJson = BlockedRuleSetMatching("feature.tags"),
            }.OwningEstimation(new EstimationBundle(fieldId, null, true, ["S", "M", "L"]));
            var plainPortfolio = new Portfolio
            {
                Name = "Orion",
                StoredOn = connection,
            };

            context.Portfolios.Add(estimatedPortfolio);
            context.Portfolios.Add(plainPortfolio);
            context.SaveChanges();

            estimatedUpperUnit = estimatedPortfolio.Id;
            plainUpperUnit = plainPortfolio.Id;

            var parentFeature = ClosedFeature(estimatedPortfolio, estimatedTeam, "FTR-1", fieldId, "M", closesOnDay: 9);
            context.Features.Add(parentFeature);
            context.Features.Add(ClosedFeature(estimatedPortfolio, estimatedTeam, "FC-2", fieldId, "L", closesOnDay: 8));
            context.Features.Add(ClosedFeature(estimatedPortfolio, estimatedTeam, "FC-3", fieldId, "XXL", closesOnDay: 10));
            context.Features.Add(InProgressFeature(estimatedPortfolio, estimatedTeam, "FP-1", fieldId, "S"));
            context.Features.Add(ClosedFeature(plainPortfolio, plainTeam, "FC-9", fieldId, "M", closesOnDay: 9));
            context.Features.Add(InProgressFeature(plainPortfolio, plainTeam, "FP-9", fieldId, "S"));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            parentFeatureId = parentFeature.Id;
        }

        private WorkItem ClosedItem(Team team, string referenceId, int fieldId, string estimate, int closesOnDay)
        {
            var item = new WorkItem
            {
                Team = team,
                TeamId = team.Id,
                ReferenceId = referenceId,
                Name = $"Work on {referenceId}",
                Type = "User Story",
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = WindowStart,
                StartedDate = WindowStart.AddDays(2),
                ClosedDate = WindowStart.AddDays(closesOnDay),
                ParentReferenceId = "FTR-1",
                Order = referenceId,
            };
            item.AdditionalFieldValues[fieldId] = estimate;
            return item;
        }

        private WorkItem InProgressItem(Team team, string referenceId, int fieldId, string estimate)
        {
            var item = new WorkItem
            {
                Team = team,
                TeamId = team.Id,
                ReferenceId = referenceId,
                Name = $"Work on {referenceId}",
                Type = "User Story",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                CreatedDate = WindowStart,
                StartedDate = WindowStart.AddDays(3),
                ParentReferenceId = "FTR-1",
                Tags = [BlockedTag],
                Order = referenceId,
            };
            item.AdditionalFieldValues[fieldId] = estimate;
            return item;
        }

        private Feature ClosedFeature(Portfolio portfolio, Team team, string referenceId, int fieldId, string estimate, int closesOnDay)
        {
            var feature = new Feature
            {
                ReferenceId = referenceId,
                Name = $"Feature {referenceId}",
                Type = "Epic",
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = WindowStart,
                StartedDate = WindowStart.AddDays(1),
                ClosedDate = WindowStart.AddDays(closesOnDay),
                Order = referenceId,
                OwningTeam = team.Name,
            };
            feature.AdditionalFieldValues[fieldId] = estimate;
            feature.UpperUnits.Add(portfolio);
            feature.FeatureWork.Add(new FeatureWork(team, 0, 3, feature));
            return feature;
        }

        private Feature InProgressFeature(Portfolio portfolio, Team team, string referenceId, int fieldId, string estimate)
        {
            var feature = new Feature
            {
                ReferenceId = referenceId,
                Name = $"Feature {referenceId}",
                Type = "Epic",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                CreatedDate = WindowStart,
                StartedDate = WindowStart.AddDays(2),
                Tags = [BlockedTag],
                Order = referenceId,
                OwningTeam = team.Name,
            };
            feature.AdditionalFieldValues[fieldId] = estimate;
            feature.UpperUnits.Add(portfolio);
            feature.FeatureWork.Add(new FeatureWork(team, 2, 4, feature));
            return feature;
        }
    }
}
