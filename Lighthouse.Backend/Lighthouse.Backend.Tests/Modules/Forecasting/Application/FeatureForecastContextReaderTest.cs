using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>
    /// A reader opens the in-progress, cycle time data and size chart Feature lists of an upper unit and the Features
    /// in progress of a leaf unit. Each row needs the Feature's stored forecast, the blackout days from today through
    /// the end of the latest forecast, and the names of the leaf units that hold its work. They are gathered once, for
    /// whichever Features a list shows.
    /// </summary>
    public class FeatureForecastContextReaderTest
    {
        private const int Runs = 100;

        private const int OneWorkingDayCostsTwoCalendarDays = 2;

        private const int TwoWeeksOfHeadroom = 14;

        private const int LeafUnitThatHoldsNoWork = 99;

        private static readonly string[] PaymentsOnly = ["Payments"];

        private static readonly int[] TheTwoAskedFeatures = [31, 32];

        [Test]
        public async Task GatherTheForecastsBlackoutDaysAndUnitNames_ForThreeFeaturesInProgressOfAnUpperUnit()
        {
            var payments = new Team { Id = 1, Name = "Payments" };
            var search = new Team { Id = 2, Name = "Search" };
            var checkout = new Team { Id = 3, Name = "Checkout" };
            var scenario = new Scenario(
                [payments, search, checkout],
                [
                    new FeatureArrangement(Id: 10, Days: 10, Work: [payments, search]),
                    new FeatureArrangement(Id: 11, Days: 25, Work: [search]),
                    new FeatureArrangement(Id: 12, Days: 40, Work: [checkout]),
                ]);

            var context = await scenario.Ask(ForecastParts.CompletionAndStarts);

            scenario.AssertGathered(context);
            Assert.That(scenario.ExpectedWindowEnd, Is.EqualTo(new DateTime(2027, 3, 19, 0, 0, 0, DateTimeKind.Utc)),
                "WHAT: the arranged forecasts do not end on the day the scenario was written for. WHY: the blackout window of three forecasts ending on working days 10, 25 and 40 reaches 94 days past Tuesday the 15th of December. HOW: keep the arranged days and the clock as they are.");
        }

        [Test]
        public async Task GatherTheForecastsBlackoutDaysAndUnitNames_ForTheFeaturesInProgressOfALeafUnit()
        {
            var payments = new Team { Id = 1, Name = "Payments" };
            var scenario = new Scenario(
                [payments, new Team { Id = 2, Name = "Search" }],
                [
                    new FeatureArrangement(Id: 20, Days: 20, Work: [payments]),
                    new FeatureArrangement(Id: 21, Days: null, Work: [payments]),
                    new FeatureArrangement(Id: 22, Days: 5, Work: [payments]),
                ]);

            var context = await scenario.Ask(ForecastParts.CompletionAndStarts);

            scenario.AssertGathered(context);
            Assert.That(context.UnitNamesOf(scenario.AllTeamIds), Is.EqualTo(PaymentsOnly),
                "WHAT: the names gathered for a leaf unit's Features are not just that leaf unit. WHY: a row names only the leaf units that hold its work. HOW: ask for the leaf units of the asked Features only.");
        }

        [TestCase(ForecastParts.CompletionAndStarts)]
        [TestCase(ForecastParts.CompletionAndItemStart)]
        [TestCase(ForecastParts.Completion)]
        [TestCase(ForecastParts.CompletionWithoutHistograms)]
        public async Task ReadTheStoredForecastsOnceForEveryAskedFeature_InTheRowsTheCallerNames(ForecastParts parts)
        {
            var payments = new Team { Id = 1, Name = "Payments" };
            var scenario = new Scenario(
                [payments],
                [
                    new FeatureArrangement(Id: 31, Days: 12, Work: [payments]),
                    new FeatureArrangement(Id: 32, Days: null, Work: [payments]),
                ]);

            await scenario.Ask(parts);

            Assert.That(scenario.ForecastReads, Has.Count.EqualTo(1).And.All.Matches<ForecastRead>(read => read.Parts == parts && read.Ids.Count == TheTwoAskedFeatures.Length && read.Ids.All(TheTwoAskedFeatures.Contains)),
                "WHAT: the stored forecasts were not read in one batch for exactly the asked Features in the rows the caller named. WHY: a Feature list reads its forecasts once however many Features it shows, and a caller pays only for the rows it asks for. HOW: ask the forecast reader once with every asked Feature id and pass the forecast parts through unchanged.");
        }

        /// <summary>
        /// L4: whichever Features a list asks for (none, some without stored rows, all without, up to thirty, with
        /// forecasts ending up to 400 days ahead), the context holds a forecast for every asked Feature id, and the
        /// blackout periods are the effective ones from today (UTC midnight) through the end of the latest forecast.
        /// The Features are those of each of the four lists. A seed per case is printed on failure.
        /// </summary>
        [Test]
        public async Task HoldAForecastForEveryAskedFeature_AndTheBlackoutDaysFromTodayThroughTheLatestForecastEnd_ForEveryList()
        {
            foreach (var list in Enum.GetValues<FeatureList>())
            {
                for (var seed = 1; seed <= 60; seed++)
                {
                    var scenario = Scenario.Generated(list, seed);

                    var context = await scenario.Ask(ForecastParts.CompletionAndStarts);

                    scenario.AssertGathered(context, $"{list} list, seed {seed}");
                }
            }
        }

        private enum FeatureList
        {
            InProgressOfAnUpperUnit,
            CycleTimeDataOfAnUpperUnit,
            SizeChartOfAnUpperUnit,
            InProgressOfALeafUnit,
        }

        private sealed record FeatureArrangement(int Id, int? Days, Team[] Work);

        private sealed record ForecastRead(IReadOnlyCollection<int> Ids, ForecastParts Parts);

        private sealed class Scenario
        {
            private static readonly DateTimeOffset LateEveningInUtcThatIsAlreadyTomorrowInZurich = new(2026, 12, 14, 23, 30, 0, TimeSpan.Zero);

            private static readonly DateTime Today = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);

            private readonly List<Team> teams;

            private readonly List<Feature> features = [];

            private readonly Dictionary<int, ItemForecast> stored = [];

            private readonly List<(DateTime Start, DateTime End)> blackoutReads = [];

            private readonly List<IReadOnlyCollection<int>> nameReads = [];

            private readonly List<BlackoutPeriod> blackoutPeriods =
                [new BlackoutPeriod(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), "Christmas break")];

            private readonly string diagnosis;

            private int latestForecastDay;

            public Scenario(IEnumerable<Team> teams, IEnumerable<FeatureArrangement> arrangements, string diagnosis = "")
            {
                this.teams = [.. teams, new Team { Id = LeafUnitThatHoldsNoWork, Name = "Idle" }];
                this.diagnosis = diagnosis;

                foreach (var arrangement in arrangements)
                {
                    Arrange(arrangement);
                }
            }

            public List<ForecastRead> ForecastReads { get; } = [];

            public IReadOnlyCollection<int> AllTeamIds => [.. teams.Select(team => team.Id)];

            public DateTime ExpectedWindowEnd
                => Today.AddDays((OneWorkingDayCostsTwoCalendarDays * latestForecastDay) + TwoWeeksOfHeadroom);

            public static Scenario Generated(FeatureList list, int seed)
            {
                var random = new Random(seed * 31 + (int)list);
                var leafUnits = Enumerable.Range(1, 4).Select(id => new Team { Id = id, Name = $"Unit {(char)('A' + id - 1)}" }).ToList();
                var count = seed % 31;
                var allWithoutRows = seed % 5 == 0;
                var arrangements = Enumerable.Range(0, count).Select(index =>
                {
                    var days = allWithoutRows || random.Next(3) == 0 ? (int?)null : random.Next(1, 194);
                    Team[] work = list == FeatureList.InProgressOfALeafUnit
                        ? [leafUnits[0]]
                        : [.. leafUnits.OrderBy(_ => random.Next()).Take(random.Next(1, 4))];

                    return new FeatureArrangement(1000 + index, days, work);
                });

                return new Scenario(leafUnits, arrangements, $"{list} list, seed {seed}");
            }

            public async Task<ContextReading> Ask(ForecastParts parts)
            {
                var port = Port();
                var method = port.GetType().GetMethod("OfFeatures");

                if (method == null)
                {
                    Assert.Fail($"WHAT: {PortTypeName} has no OfFeatures. WHY: every Feature list gathers its forecasts, blackout days and unit names through it. HOW: add OfFeatures(IReadOnlyCollection<Feature> features, ForecastParts parts) returning Task<FeatureForecastContext>.");
                }

                var task = (Task)method!.Invoke(port, [features, parts])!;
                await task;

                return new ContextReading(task.GetType().GetProperty("Result")!.GetValue(task)!);
            }

            public void AssertGathered(ContextReading context, string? description = null)
            {
                var label = description ?? diagnosis;
                var askedIds = features.Select(feature => feature.Id).ToList();
                var holdingWork = features.SelectMany(feature => feature.FeatureWork).Select(work => work.TeamId).Distinct().ToList();
                var expectedNames = teams.Where(team => holdingWork.Contains(team.Id)).Select(team => team.Name).Distinct().Order().ToList();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(context.Forecasts.Keys, Is.EquivalentTo(askedIds),
                        $"WHAT: the forecasts are not keyed by exactly the asked Features ({label}). WHY: a row looks up its Feature's forecast by id, and a Feature with no stored rows still has an empty one. HOW: hold the forecast the reader answered for every asked Feature id.");
                    foreach (var feature in features)
                    {
                        Assert.That(context.Forecasts.GetValueOrDefault(feature.Id), Is.SameAs(stored[feature.Id]),
                            $"WHAT: Feature {feature.Id} does not hold the forecast the reader answered ({label}). WHY: the row shows the stored forecast dates. HOW: pass the answered forecast through unchanged.");
                    }

                    Assert.That(ForecastReads.Select(read => read.Ids).ToList(), Has.Count.EqualTo(1).And.All.EquivalentTo(askedIds),
                        $"WHAT: the stored forecasts were not read in one batch for exactly the asked Features ({label}). WHY: a list reads its forecasts once, for no other Feature. HOW: ask the forecast reader once with the asked Feature ids.");
                    Assert.That(blackoutReads, Is.EqualTo(new[] { (Today, ExpectedWindowEnd) }),
                        $"WHAT: the blackout days were not read once from today at UTC midnight through the latest forecast end plus headroom ({label}). WHY: the rows mark blackout days inside every forecast the list shows. HOW: start the window at today's UTC midnight and end it where the latest forecast ends.");
                    Assert.That(context.BlackoutPeriods, Is.EqualTo(blackoutPeriods),
                        $"WHAT: the blackout periods are not the effective ones read for that window ({label}). WHY: the rows would show other blackout days than the instance has. HOW: hold the periods the blackout service answered for the window.");
                    Assert.That(nameReads, Has.Count.EqualTo(1).And.All.EquivalentTo(holdingWork),
                        $"WHAT: unit names were not read once for exactly the leaf units holding the asked Features' work ({label}). WHY: a row names the leaf units that hold its work. HOW: ask once for the leaf units of the asked Features.");
                    Assert.That(context.UnitNamesOf(AllTeamIds), Is.EqualTo(expectedNames),
                        $"WHAT: the unit names are not those of the leaf units holding the asked Features' work ({label}). WHY: a leaf unit that holds none of it must not appear on a row. HOW: hold the names read for the asked Features only.");
                }
            }

            private void Arrange(FeatureArrangement arrangement)
            {
                var feature = new Feature(arrangement.Work.Select(team => (team, 5, 5))) { Id = arrangement.Id, Name = $"Feature {arrangement.Id}" };
                features.Add(feature);

                if (arrangement.Days is not { } days)
                {
                    stored[arrangement.Id] = ItemForecast.None(arrangement.Id);
                    return;
                }

                latestForecastDay = Math.Max(latestForecastDay, days);
                var forecast = new WhenForecast(new Dictionary<int, int> { [days] = Runs }) { TotalTrials = Runs, TeamId = arrangement.Work[0].Id };
                stored[arrangement.Id] = new ItemForecast(arrangement.Id, [forecast], []);
            }

            private object Port()
            {
                var assembly = typeof(Team).Assembly;
                var readerType = assembly.GetType(ReaderTypeName);

                if (readerType == null || assembly.GetType(PortTypeName) is not { } portType || !portType.IsAssignableFrom(readerType))
                {
                    Assert.Fail($"WHAT: {ReaderTypeName} implementing {PortTypeName} does not exist. WHY: the four Feature lists gather forecasts, blackout days and unit names in one place, not once per controller. HOW: add IFeatureForecastContext in the Forecasting contracts and FeatureForecastContextReader(IItemForecastReader, IBlackoutPeriodService, IUnitReader, ILighthouseClock) in its application.");
                }

                var forecasts = new Mock<IItemForecastReader>();
                forecasts.Setup(reader => reader.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<ForecastParts>()))
                    .ReturnsAsync((IReadOnlyCollection<int> ids, ForecastParts parts) =>
                    {
                        ForecastReads.Add(new ForecastRead([.. ids], parts));
                        return (IReadOnlyDictionary<int, ItemForecast>)ids.Distinct().ToDictionary(id => id, id => stored[id]);
                    });

                var blackouts = new Mock<IBlackoutPeriodService>();
                blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                    .Returns((DateTime start, DateTime end) =>
                    {
                        blackoutReads.Add((start, end));
                        return start == Today && end == ExpectedWindowEnd ? blackoutPeriods : Array.Empty<BlackoutPeriod>();
                    });

                var units = new Mock<IUnitReader>();
                units.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>()))
                    .Returns((IReadOnlyCollection<int> ids) =>
                    {
                        nameReads.Add([.. ids]);
                        return new UnitNames(teams.Where(team => ids.Contains(team.Id)).ToDictionary(team => team.Id, team => team.Name));
                    });

                var clock = new FakeLighthouseClock(LateEveningInUtcThatIsAlreadyTomorrowInZurich, TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

                return Activator.CreateInstance(readerType!, forecasts.Object, blackouts.Object, units.Object, (ILighthouseClock)clock)!;
            }
        }

        private const string PortTypeName = "Lighthouse.Backend.Modules.Forecasting.Contracts.IFeatureForecastContext";

        private const string ReaderTypeName = "Lighthouse.Backend.Modules.Forecasting.Application.FeatureForecastContextReader";

        private const string RecordTypeName = "Lighthouse.Backend.Modules.Forecasting.Contracts.FeatureForecastContext";

        /// <summary>Reads the gathered context through the members the design names, so a missing member fails an assertion and not the build.</summary>
        private sealed class ContextReading
        {
            private readonly object context;

            public ContextReading(object context)
            {
                this.context = context;
            }

            public IReadOnlyDictionary<int, ItemForecast> Forecasts => Member<IReadOnlyDictionary<int, ItemForecast>>("Forecasts");

            public IReadOnlyList<BlackoutPeriod> BlackoutPeriods => Member<IReadOnlyList<BlackoutPeriod>>("BlackoutPeriods");

            public List<string> UnitNamesOf(IEnumerable<int> unitIds) => Member<UnitNames>("UnitNames").NamesOf(unitIds);

            private T Member<T>(string name)
            {
                if (context.GetType().FullName != RecordTypeName)
                {
                    Assert.Fail($"WHAT: the port answered {context.GetType().FullName} instead of {RecordTypeName}. WHY: callers read forecasts, blackout periods and unit names from one reading. HOW: return FeatureForecastContext(Forecasts, BlackoutPeriods, UnitNames).");
                }

                var property = context.GetType().GetProperty(name);

                if (property?.GetValue(context) is not T value)
                {
                    Assert.Fail($"WHAT: FeatureForecastContext has no {name} of type {typeof(T).Name}. WHY: the rows read it. HOW: declare {name} as {typeof(T).Name}.");
                    return default!;
                }

                return value;
            }
        }
    }
}
