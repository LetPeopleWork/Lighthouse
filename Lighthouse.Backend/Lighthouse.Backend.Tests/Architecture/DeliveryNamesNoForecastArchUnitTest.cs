using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture.DeliveryNumbersFixtures;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;
using Moq;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A Delivery holds what it promises and works out no number itself: no member of it names a forecast, the work of
    /// a Feature or the numbers of a Delivery. The check lists nothing it tolerates, and runs on a made-up Delivery too,
    /// because the failure cannot be shown on the real one without breaking it. Two scenarios on a SQLite database of
    /// their own, with no web host, pin that the numbers a user reads are still the same.
    /// </summary>
    [TestFixture]
    public partial class DeliveryNamesNoForecastArchUnitTest
    {
        private const string TheOneThatMayCombineTheTeams = "OutlookDates";

        private const string WorkItOutElsewhere = "Work the number out in Promises, outside the Delivery, and remove the member from the Delivery.";

        private const string LetOneTypeCombine =
            $"Only {TheOneThatMayCombineTheTeams} may combine the forecasts of several Teams, or they get combined in the wrong order. Call it instead.";

        private static readonly string[] ForecastNamespaces =
        [
            typeof(WhenForecast).Namespace!,
            "Lighthouse.Backend.Modules.Forecasting",
            "Lighthouse.Backend.Modules.Promises",
        ];

        private static readonly string[] WorkAndNumbers =
        [
            typeof(FeatureWork).FullName!,
            typeof(DeliveryMetricsProjection).FullName!,
            typeof(DeliveryFeatureMetric).FullName!,
            typeof(DeliveryWhenPercentile).FullName!,
        ];

        private static readonly string[] Combinators =
        [
            typeof(ComonotonicCompletionDistribution).FullName!,
            typeof(JointCompletionDistribution).FullName!,
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Delivery).Assembly));

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(MadeUpDelivery).Assembly));

        // ---- Where the numbers are worked out ----

        [Test]
        public void ADeliveryNamesNoForecastAndNoWorkOfAFeatureSoItWorksOutNoNumberItself()
        {
            InlineBaseline.AssertMatches(MembersThatWorkOutANumber(ProductionModule.Value, typeof(Delivery)), [], WorkItOutElsewhere);
        }

        [Test]
        public void AMadeUpDeliveryThatWorksOutNumbersIsCaughtMemberByMemberAndItsFeatureIdsAndDateAreNot()
        {
            string[] everyOffender =
            [
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.HeldForecast)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.LikelihoodFrom)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.WorkLeftIn)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.ItsNumbers)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.OneOfItsDates)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.HowFarOneFeatureIs)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.WhoCalculates)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.WhoForecasts)}",
            ];

            InlineBaseline.AssertMatches(
                MembersThatWorkOutANumber(FixtureModule.Value, typeof(MadeUpDelivery)),
                everyOffender,
                "The check must catch each member that names a forecast, work or a number, and no other.");
        }

        [Test]
        public void InPromisesOnlyTheCompletionForecastOfADeliveryCombinesTheForecastsOfItsTeams()
        {
            InlineBaseline.AssertMatches(
                TypesThatCombineTheTeams(ProductionModule.Value, @"^Lighthouse\.Backend\.Modules\.Promises(\.|$)"),
                [],
                LetOneTypeCombine);
        }

        [Test]
        public void AMadeUpTypeThatCombinesTheForecastsOfTeamsIsCaughtAndTheOneThatMayIsNot()
        {
            InlineBaseline.AssertMatches(
                TypesThatCombineTheTeams(FixtureModule.Value, $"^{Regex.Escape(typeof(MadeUpDelivery).Namespace!)}$"),
                [nameof(MadeUpTakerOfTheSlowestTeam), nameof(MadeUpMultiplierOfTeams)],
                "The check must catch both ways of combining Teams.");
        }

        // ---- What the numbers are ----

        [Test]
        public async Task ReadingThePortfoliosDeliveriesShowsTheSameLikelihoodDatesWorkAndTeamsWithoutAForecastAsBefore()
        {
            using var harness = await APortfolioWithTwoDeliveries();

            Assert.That(
                await TheDeliveriesShownOnTheScreen(harness),
                Is.EqualTo(new[]
                {
                    "Spring Launch: 72 % likely; 70 % by 2026-03-28, 85 % by 2026-04-07, 95 % by 2026-04-07; 8 of 16 left, 50 % done; "
                        + "Teams without a forecast: none; Feature 21 at 90 %, Feature 22 at 76 %",
                    "Summer Launch: unknown likely; no dates; 8 of 19 left, 57.89 % done; "
                        + "Teams without a forecast: Crew Beta; Feature 21 at 100 %, Feature 23 at unknown, waiting for Crew Beta",
                }),
                "The Deliveries of the Portfolio show other numbers than before. Where the numbers are worked out may change, what a user reads may not. "
                + "Move the calculation without changing it.");
        }

        [Test]
        public async Task RecordingTheDayKeepsTheSameLikelihoodDatesWorkAndEstimatedItemsOfEachDeliveryAsBefore()
        {
            using var harness = await APortfolioWithTwoDeliveries();

            await WhenTheForecastsOfThePortfolioWereUpdated(harness);

            Assert.That(
                WhatWasRecordedForTheDay(harness),
                Is.EqualTo(new[]
                {
                    "due 2026-03-28: 72 % likely; 50 % by 2026-03-28, 70 % by 2026-03-28, 85 % by 2026-04-07, 95 % by 2026-04-07; "
                        + "8 done and 8 left of 16, 6 estimated; Checkout 70 % done of 10, Refunds 16.67 % done of 6 by default size",
                    "due 2026-04-30: unknown likely; no dates; "
                        + "11 done and 8 left of 19, none estimated; Checkout 70 % done of 10, Reporting 44.44 % done of 9",
                }),
                "The numbers recorded for the day are others than before. The metrics history of a Delivery must go on as it was. "
                + "Move the calculation without changing it.");
        }

        // ---- The scans ----

        // A property counts once, under its own name, and what a lambda or an async method names counts for the member
        // that wrote it.
        private static IEnumerable<string> MembersThatWorkOutANumber(ModuleDefinition module, Type delivery)
        {
            var itsNamespace = $"^{Regex.Escape(delivery.Namespace!)}$";
            Assert.That(IlDependencies.TypesIn(module, itsNamespace), Does.Contain(delivery.FullName), "The check no longer sees the Delivery, so it proves nothing.");

            return IlDependencies
                .MembersReferencingIn(module, itsNamespace, IsAForecastWorkOrANumber, type => type.FullName != delivery.FullName)
                .Where(member => !IsMadeByTheCompilerForAMemberAlreadyNamed(member.Member))
                .Select(member => $"{delivery.Name}.{AsWrittenInTheCode(member.Member)}");
        }

        private static List<string> TypesThatCombineTheTeams(ModuleDefinition module, string namespacePattern)
            => [.. IlDependencies.DependentsIn(module, namespacePattern, type => Combinators.Contains(type.FullName))
                .Select(dependent => dependent.TypeName.Split('.')[^1])
                .Where(name => name != TheOneThatMayCombineTheTeams)];

        private static bool IsAForecastWorkOrANumber(TypeReference type)
            => WorkAndNumbers.Contains(type.FullName)
                || ForecastNamespaces.Any(forecasts => $"{IlDependencies.NamespaceOf(type)}.".StartsWith($"{forecasts}.", StringComparison.Ordinal));

        // A field of a lambda's closure carries no name of the member that wrote the lambda. That member reads or
        // writes the field, or is the lambda, so it is caught by itself.
        private static bool IsMadeByTheCompilerForAMemberAlreadyNamed(string member)
            => member.StartsWith("<>c", StringComparison.Ordinal) && !TheMemberThatWroteIt().IsMatch(member);

        private static string AsWrittenInTheCode(string member)
        {
            var written = TheMemberThatWroteIt().Match(member) is { Success: true } match ? match.Groups[1].Value : member;

            return written.StartsWith("get_", StringComparison.Ordinal) || written.StartsWith("set_", StringComparison.Ordinal) ? written[4..] : written;
        }

        [GeneratedRegex(@"<(\w+)>")]
        private static partial Regex TheMemberThatWroteIt();

        // ---- The scenarios ----

        private const int Payments = 1;

        private const int CrewAlpha = 11;

        private const int CrewBeta = 12;

        private const int Checkout = 21;

        private const int Refunds = 22;

        private const int Reporting = 23;

        private const int SpringLaunch = 31;

        private const int SummerLaunch = 32;

        private static readonly FakeLighthouseClock The17thOfMarch = new(new DateTimeOffset(2026, 3, 17, 9, 30, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private static readonly BlackoutPeriod[] The20thOfMarchOff = [new(new DateOnly(2026, 3, 20), new DateOnly(2026, 3, 20), "Company day")];

        private static readonly JsonSerializerOptions AnyCase = new() { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Crew Alpha works on Checkout and on Refunds, Crew Beta on Refunds and on Reporting. Refunds has a default
        /// size, and nothing was forecast for Reporting. Spring Launch holds Checkout and Refunds, Summer Launch holds
        /// Checkout and Reporting. Nobody works on the 20th of March.
        /// </summary>
        private static async Task<ServicePortHarness> APortfolioWithTwoDeliveries()
        {
            var harness = UnitPorts.NewHarness(RegisterWhatShowsAndRecordsDeliveries);
            var connection = await UnitPorts.AConnection(harness);
            var alpha = UnitPorts.ATeam(CrewAlpha, "Crew Alpha", connection);
            var beta = UnitPorts.ATeam(CrewBeta, "Crew Beta", connection);

            await UnitPorts.Stored(harness, context =>
            {
                context.Teams.AddRange(alpha, beta);
                context.Portfolios.Add(UnitPorts.APortfolio(Payments, "Payments", connection));
                context.Features.AddRange(
                    new Feature([(alpha, 3, 10)]) { Id = Checkout, Name = "Checkout", ReferenceId = "F-21", Order = "3" },
                    new Feature([(alpha, 1, 2), (beta, 4, 4)]) { Id = Refunds, Name = "Refunds", ReferenceId = "F-22", Order = "2", IsUsingDefaultFeatureSize = true },
                    new Feature([(beta, 5, 9)]) { Id = Reporting, Name = "Reporting", ReferenceId = "F-23", Order = "1" });
                context.Deliveries.AddRange(
                    new Delivery("Spring Launch", new DateTime(2026, 3, 28, 0, 0, 0, DateTimeKind.Utc), Payments) { Id = SpringLaunch },
                    new Delivery("Summer Launch", new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc), Payments) { Id = SummerLaunch });
            });
            await UnitPorts.Stored(harness, context =>
            {
                context.Set<WhenForecast>().AddRange(
                    DoneByDayTen(90, Checkout, CrewAlpha),
                    DoneByDayTen(95, Refunds, CrewAlpha),
                    DoneByDayTen(80, Refunds, CrewBeta));
                PutInto(context, SpringLaunch, Refunds);
                PutInto(context, SpringLaunch, Checkout);
                PutInto(context, SummerLaunch, Reporting);
                PutInto(context, SummerLaunch, Checkout);
            });

            return harness;
        }

        private static WhenForecast DoneByDayTen(int runsOfAHundred, int featureId, int teamId)
            => new(new Dictionary<int, int> { [10] = runsOfAHundred, [20] = 100 - runsOfAHundred }) { FeatureId = featureId, TeamId = teamId, HasSufficientData = true };

        private static void PutInto(LighthouseAppContext context, int deliveryId, int featureId)
            => context.Database.ExecuteSql($"INSERT INTO DeliveryFeature (DeliveryId, FeaturesId) VALUES ({deliveryId}, {featureId})");

        private static void RegisterWhatShowsAndRecordsDeliveries(IServiceCollection services)
        {
            services.AddForecasting();
            services.AddWorkItems();
            services.AddPromises();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<DeliveryMetricSnapshotRecordingHandler>();
            services.AddSingleton<ILighthouseClock>(The17thOfMarch);
            services.AddSingleton(Mock.Of<IBlackoutPeriodService>(service =>
                service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()) == The20thOfMarchOff));

            // Neither showing nor recording the Deliveries asks these anything.
            services.AddSingleton(Mock.Of<IDeliveryRuleService>());
            services.AddSingleton(Mock.Of<IDeliverySourceResolver>());
            services.AddSingleton(Mock.Of<IRbacAdministrationService>());
            services.AddSingleton(Mock.Of<IFeatureRepository>());
        }

        // The container builds the controller, so what the controller asks for may change without this scenario.
        private static async Task<List<string>> TheDeliveriesShownOnTheScreen(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            var answer = await ActivatorUtilities.CreateInstance<DeliveriesController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider)).GetByUpperUnit(Payments);

            return [.. ((PortfolioDeliveriesDto)((OkObjectResult)answer).Value!).Active.Select(AsShown)];
        }

        private static async Task WhenTheForecastsOfThePortfolioWereUpdated(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<DeliveryMetricSnapshotRecordingHandler>()
                .HandleAsync(new PortfolioForecastsUpdated(Payments), CancellationToken.None);
        }

        private static List<string> WhatWasRecordedForTheDay(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            return [.. context.DeliveryMetricSnapshots.AsNoTracking().OrderBy(recorded => recorded.DeliveryId).AsEnumerable().Select(AsRecorded)];
        }

        private static string AsShown(DeliveryWithLikelihoodDto shown)
            => $"{shown.Name}: {Percent(shown.LikelihoodPercentage)} likely; {Dates(shown.CompletionDates.Select(date => ((double)date.Probability, date.ExpectedDate)))}; "
                + $"{shown.RemainingWork} of {shown.TotalWork} left, {Percent(shown.Progress)} done; Teams without a forecast: {Named(shown.TeamsWithoutForecast)}; "
                + string.Join(", ", shown.FeatureLikelihoods.Select(AsShown));

        private static string AsShown(FeatureLikelihoodDto shown)
            => $"Feature {shown.FeatureId} at {Percent(shown.LikelihoodPercentage)}"
                + (shown.TeamsWithoutForecast.Count == 0 ? string.Empty : $", waiting for {Named(shown.TeamsWithoutForecast)}");

        private static string AsRecorded(DeliveryMetricSnapshot recorded)
            => $"due {Day(recorded.TargetDateAtSnapshot!.Value)}: {Percent(recorded.LikelihoodPercentage)} likely; "
                + $"{Dates(Stored<WhenDistributionPointDto>(recorded.WhenDistributionJson).Select(point => (point.Probability, point.ExpectedDate)))}; "
                + $"{recorded.DoneWork} done and {recorded.RemainingWork} left of {recorded.TotalWork}, {recorded.EstimatedItemCount?.ToString(CultureInfo.InvariantCulture) ?? "none"} estimated; "
                + string.Join(", ", Stored<DeliveryFeatureMetric>(recorded.FeatureBreakdownJson)
                    .Select(feature => $"{feature.Name} {Percent(feature.Completion)} done of {feature.TotalItems}{(feature.IsUsingDefaultSize == true ? " by default size" : string.Empty)}"));

        private static List<T> Stored<T>(string? json) => json is null ? [] : JsonSerializer.Deserialize<List<T>>(json, AnyCase)!;

        private static string Dates(IEnumerable<(double Percentile, DateTime Day)> dates)
        {
            var written = string.Join(", ", dates.Select(date => $"{Percent(date.Percentile)} by {Day(date.Day)}"));

            return written.Length == 0 ? "no dates" : written;
        }

        private static string Named(List<string> teams) => teams.Count == 0 ? "none" : string.Join(", ", teams);

        private static string Percent(double? value) => value is { } known ? $"{Math.Round(known, 2).ToString(CultureInfo.InvariantCulture)} %" : "unknown";

        private static string Day(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

namespace Lighthouse.Backend.Tests.Architecture.DeliveryNumbersFixtures
{
    internal sealed class MadeUpDelivery
    {
        public List<Feature> Features { get; } = [];

        public DateTime Date { get; init; }

        public IEnumerable<int> FeatureIds => Features.Where(feature => feature.Id > 0).Select(feature => feature.Id);

        public WhenForecast? HeldForecast { get; init; }

        public double LikelihoodFrom(ItemForecast forecast) => forecast.LikelihoodFor(Date.Day);

        public Func<int> WorkLeftIn(int atLeast) => () => Features.Sum(feature => feature.FeatureWork.Count(work => work.RemainingWorkItems > atLeast));

        public bool ItsNumbers(object numbers) => numbers is DeliveryMetricsProjection && Features.Count > 0;

        public bool OneOfItsDates(object date) => date is DeliveryWhenPercentile && Features.Count > 0;

        public bool HowFarOneFeatureIs(object feature) => feature is DeliveryFeatureMetric && Features.Count > 0;

        public static Type WhoCalculates => typeof(DeliveryMetricValuesProjector);

        public static Type WhoForecasts => typeof(IItemForecastReader);
    }

    internal static class MadeUpTakerOfTheSlowestTeam
    {
        public static Dictionary<int, int> Combined(Dictionary<int, int> team) => ComonotonicCompletionDistribution.Min([team]);
    }

    internal static class MadeUpMultiplierOfTeams
    {
        public static Func<Dictionary<int, int>> Combined(Dictionary<int, int> team) => () => JointCompletionDistribution.Combine([team]);
    }

    internal static class OutlookDates
    {
        public static Dictionary<int, int> Combined(Dictionary<int, int> team) => ComonotonicCompletionDistribution.Min([team]);
    }
}
