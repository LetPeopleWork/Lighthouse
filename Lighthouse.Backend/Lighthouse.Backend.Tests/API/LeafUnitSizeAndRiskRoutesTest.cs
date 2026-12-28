using System.Data.Common;
using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The size and SLE risk answers of a leaf unit, from the controller down to a database of the scenario's own: which
    /// stored items count, what the controller hands on, and that the database is not asked once per item.
    /// </summary>
    [TestFixture]
    public class LeafUnitSizeAndRiskRoutesTest
    {
        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly DateTime Now = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        private static readonly DateTime WindowStart = Now.AddDays(-29);

        private const int EstimationField = 7;

        private readonly CommandsSent commands = new();

        private ServicePortHarness harness = null!;

        private int leafUnit;

        private int leafUnitWithoutWork;

        [SetUp]
        public void GiveTheScenarioItsUnits()
        {
            harness = new ServicePortHarness(RegisterTheProduct);

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Csv };
            var own = new Team { Name = "Atlas", StoredOn = connection, DoingStates = ["In Progress"], ThroughputHistory = 30, ServiceLevelExpectationRange = 10 };
            var idle = new Team { Name = "Idle", StoredOn = connection };
            var other = new Team { Name = "Other", StoredOn = connection };
            context.Teams.AddRange(own, idle, other);
            context.Portfolios.AddRange(new Portfolio { Name = "Storefront", StoredOn = connection }, new Portfolio { Name = "Lending", StoredOn = connection });
            context.SaveChanges();
            leafUnit = own.Id;
            leafUnitWithoutWork = idle.Id;
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task The_size_answers_count_only_the_items_the_leaf_unit_has_real_work_in()
        {
            GivenAnItem("done-four", own: 4, others: 13, closedDaysAgo: 5);
            GivenAnItem("done-two", own: 2, others: 0, closedDaysAgo: 6);
            GivenAnItem("done-eight", own: 8, others: 0, closedDaysAgo: 7);
            GivenAnItem("planned", own: 3, others: 0, category: StateCategories.ToDo);
            GivenAnItem("in-another-upper-unit", own: 5, others: 0, category: StateCategories.Doing, upperUnit: "Lending");
            GivenAnItem("only-others", own: null, others: 9, closedDaysAgo: 3);
            GivenAnItem("share-dropped-to-nothing", own: 0, others: 2, closedDaysAgo: 3);
            GivenAnItem("sized-by-default", own: 60, others: 0, closedDaysAgo: 3, sizedByDefault: true);
            GivenAnItem("closed-before-the-period", own: 7, others: 0, closedDaysAgo: 45);

            var chart = await ChartOf(leafUnit);
            var percentiles = await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetSizePercentiles(leafUnit, WindowStart, Now));
            var comparison = (FeatureSizePercentilesInfoDto)await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetFeatureSizePercentilesInfo(leafUnit, WindowStart, Now));
            var chartWithoutWork = await ChartOf(leafUnitWithoutWork);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart, Is.EqualTo("done-eight=8, done-four=4, done-two=2, in-another-upper-unit=5, planned=3"));
                Assert.That(Written((IEnumerable<PercentileValue>)percentiles), Is.EqualTo("50=2, 70=4, 85=4, 95=4"));
                Assert.That(string.Join(", ", comparison.Percentiles.Select(value => $"{value.Percentile}={value.Value}")), Is.EqualTo("50=2, 70=4, 85=4, 95=4"));
                Assert.That(comparison.Comparison.Direction, Is.EqualTo("down"));
                Assert.That(chartWithoutWork, Is.Empty);
            }
        }

        [Test]
        public async Task The_size_chart_lists_the_items_in_the_order_read_sized_as_its_level_counts_them()
        {
            var upperUnit = GivenBothLevelsHaveAnEstimationFieldAndTheUpperUnitBlocksWhatIsInProgress();
            GivenAnItem("first-read", own: 4, others: 13, category: StateCategories.Doing, estimate: "5");
            GivenAnItem("also-read", own: 2, others: 0, closedDaysAgo: 6, estimate: "3");

            var onTheLeafUnit = (TeamFeaturesDto)await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetAllFeaturesForSizeChart(leafUnit, WindowStart, Now));
            var onTheUpperUnit = (IEnumerable<FeatureDto>)await Ask<PortfolioMetricsController>(metrics => metrics.GetAllFeaturesForSizeChart(upperUnit, WindowStart, Now));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(onTheLeafUnit.HiddenCount, Is.Zero);
                Assert.That(SizeRows(onTheLeafUnit.Items), Is.EqualTo("also-read size=2 blocked=False estimate=none, first-read size=4 blocked=True estimate=none"));
                Assert.That(SizeRows(onTheUpperUnit), Is.EqualTo("also-read size=2 blocked=False estimate=3 points, first-read size=17 blocked=True estimate=5 points"));
            }
        }

        [TestCase(SizeAnswer.Chart)]
        [TestCase(SizeAnswer.Percentiles)]
        [TestCase(SizeAnswer.Comparison)]
        public async Task A_size_answer_costs_as_many_database_commands_for_twenty_items_as_for_two(SizeAnswer answer)
        {
            GivenItems(from: 1, to: 2);
            var forTwo = await CommandsToAnswer(answer);

            GivenItems(from: 3, to: 20);
            var forTwenty = await CommandsToAnswer(answer);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((forTwo.Covered, forTwenty.Covered), Is.EqualTo(answer == SizeAnswer.Chart ? ("2", "20") : ("50=2, 70=2, 85=2, 95=2", "50=10, 70=14, 85=16, 95=18")));
                Assert.That(forTwo.Commands, Is.GreaterThan(0));
                Assert.That(forTwenty.Commands, Is.EqualTo(forTwo.Commands));
            }
        }

        [Test]
        public async Task The_risk_of_each_item_in_progress_comes_from_the_stored_work_of_the_leaf_unit()
        {
            GivenAWorkItem("FINISHED-IN-3", startedDaysAgo: 12, closedDaysAgo: 10);
            GivenAWorkItem("FINISHED-IN-7", startedDaysAgo: 16, closedDaysAgo: 10);
            GivenAWorkItem("FINISHED-IN-12", startedDaysAgo: 21, closedDaysAgo: 10);
            GivenAWorkItem("OPEN-FOR-5", startedDaysAgo: 4, closedDaysAgo: null);

            var risks = (IEnumerable<SleRiskDto>)await Ask<TeamMetricsController>(metrics => metrics.GetSleRiskForTeam(leafUnit));

            Assert.That(risks, Is.EqualTo(new[] { new SleRiskDto("OPEN-FOR-5", 50, 2, 1) }));
        }

        public enum SizeAnswer
        {
            Chart,
            Percentiles,
            Comparison,
        }

        private int GivenBothLevelsHaveAnEstimationFieldAndTheUpperUnitBlocksWhatIsInProgress()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var estimation = new EstimationBundle(EstimationField, "points", false, []);
            context.Teams.Single(unit => unit.Id == leafUnit).OwningEstimation(estimation);
            var upperUnit = context.Portfolios.Single(unit => unit.Name == "Storefront").OwningEstimation(estimation);
            upperUnit.BlockedRuleSetJson = JsonSerializer.Serialize(new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.state", Operator = RuleOperators.Equals, Value = nameof(StateCategories.Doing) }],
            });
            context.SaveChanges();
            return upperUnit.Id;
        }

        private static string SizeRows(IEnumerable<FeatureDto> rows)
            => string.Join(", ", rows.Select(row => $"{row.ReferenceId} size={row.Size} blocked={row.IsBlocked} estimate={(row.Estimate is { } estimate ? $"{estimate.Value} {estimate.Unit}" : "none")}"));

        private void GivenItems(int from, int to)
        {
            foreach (var number in Enumerable.Range(from, to - from + 1))
            {
                var done = number % 2 == 0;
                GivenAnItem($"item-{number:00}", own: number, others: 3, closedDaysAgo: done ? 2 : null, category: done ? StateCategories.Done : StateCategories.Doing);
            }
        }

        private void GivenAnItem(string reference, int? own, int others, int? closedDaysAgo = null, StateCategories category = StateCategories.Done, string upperUnit = "Storefront", bool sizedByDefault = false, string? estimate = null)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var item = new Feature
            {
                ReferenceId = reference,
                Name = reference,
                Type = "Epic",
                State = category.ToString(),
                StateCategory = category,
                StartedDate = category == StateCategories.ToDo ? null : Now.AddDays(-50),
                ClosedDate = category == StateCategories.Done ? Now.AddDays(-closedDaysAgo!.Value) : null,
                Order = reference,
                IsUsingDefaultFeatureSize = sizedByDefault,
            };
            if (estimate is not null)
            {
                item.AdditionalFieldValues[EstimationField] = estimate;
            }

            item.UpperUnits.Add(context.Portfolios.Single(unit => unit.Name == upperUnit));
            if (own is { } share)
            {
                item.AddOrUpdateWorkForTeam(context.Teams.Single(unit => unit.Id == leafUnit), 0, share);
            }

            if (others > 0)
            {
                item.AddOrUpdateWorkForTeam(context.Teams.Single(unit => unit.Name == "Other"), 0, others);
            }

            context.Features.Add(item);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private void GivenAWorkItem(string reference, int startedDaysAgo, int? closedDaysAgo)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.WorkItems.Add(new WorkItem
            {
                ReferenceId = reference,
                Name = reference,
                Type = "User Story",
                State = closedDaysAgo is null ? "In Progress" : "Done",
                StateCategory = closedDaysAgo is null ? StateCategories.Doing : StateCategories.Done,
                StartedDate = Now.AddDays(-startedDaysAgo),
                ClosedDate = closedDaysAgo is { } closed ? Now.AddDays(-closed) : null,
                Order = reference,
                Team = context.Teams.Single(unit => unit.Id == leafUnit),
            });
            context.SaveChanges();
        }

        private async Task<string> ChartOf(int unit)
        {
            var answer = (TeamFeaturesDto)await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetAllFeaturesForSizeChart(unit, WindowStart, Now));
            return string.Join(", ", answer.Items.OrderBy(item => item.ReferenceId, StringComparer.Ordinal).Select(item => $"{item.ReferenceId}={item.Size}"));
        }

        private async Task<(string Covered, int Commands)> CommandsToAnswer(SizeAnswer answer)
        {
            var before = commands.Count;
            var covered = answer switch
            {
                SizeAnswer.Chart => ((TeamFeaturesDto)await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetAllFeaturesForSizeChart(leafUnit, WindowStart, Now)))
                    .Items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                SizeAnswer.Percentiles => Written((IEnumerable<PercentileValue>)await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetSizePercentiles(leafUnit, WindowStart, Now))),
                _ => string.Join(", ", ((FeatureSizePercentilesInfoDto)await Ask<TeamFeatureSizeMetricsController>(metrics => metrics.GetFeatureSizePercentilesInfo(leafUnit, WindowStart, Now)))
                    .Percentiles.Select(value => $"{value.Percentile}={value.Value}")),
            };

            return (covered, commands.Count - before);
        }

        private static string Written(IEnumerable<PercentileValue> percentiles)
            => string.Join(", ", percentiles.Select(value => $"{value.Percentile}={value.Value}"));

        // Some of these reads answer at once and some later, so what comes back is awaited only when it is on its way.
        private async Task<object> Ask<TController>(Func<TController, object> question)
            where TController : ControllerBase
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var arguments = typeof(TController).GetConstructors().Single().GetParameters()
                .Select(parameter => services.GetService(parameter.ParameterType) ?? ActivatorUtilities.CreateInstance(services, parameter.ParameterType));
            var controller = (TController)Activator.CreateInstance(typeof(TController), [.. arguments])!;
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            var answer = question(controller);
            if (answer is Task onItsWay)
            {
                await onItsWay;
                answer = onItsWay.GetType().GetProperty(nameof(Task<>.Result))!.GetValue(onItsWay)!;
            }

            var result = ((IConvertToActionResult)answer).Convert() as ObjectResult;
            Assert.That(result?.StatusCode ?? StatusCodes.Status200OK, Is.EqualTo(StatusCodes.Status200OK));
            return result!.Value!;
        }

        private void RegisterTheProduct(IServiceCollection services)
        {
            services.AddForecasting();
            UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
            services.AddSingleton<ReconstructionMemo>();
            services.AddScoped(_ => AReaderOfEverything());
            services.ConfigureDbContext<LighthouseAppContext>((_, options) => options.AddInterceptors(commands));
        }

        private static IRbacAdministrationService AReaderOfEverything()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights
                .Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            rights
                .Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            return rights.Object;
        }

        private sealed class CommandsSent : DbCommandInterceptor
        {
            private int count;

            public int Count => Volatile.Read(ref count);

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                Interlocked.Increment(ref count);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref count);
                return ValueTask.FromResult(result);
            }

            public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
            {
                Interlocked.Increment(ref count);
                return result;
            }

            public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref count);
                return ValueTask.FromResult(result);
            }
        }
    }
}
