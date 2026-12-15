using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A reader asks percentiles, process behavior and within-SLE over time for a leaf unit or an upper unit.
    /// Bad requests are refused with their reason before anything is looked up or read, a lone bound is an open
    /// window, and a valid window returns the recorded days.
    /// </summary>
    public class OverTimeHistoryTest
    {
        private static readonly DateTime December1At0930 = new(2026, 12, 1, 9, 30, 0);

        private static readonly DateTime December14At1745 = new(2026, 12, 14, 17, 45, 0);

        private static readonly string[] AnswerVariants = ["Refused", "NoSuchUnit", "Series"];

        private static readonly DateTime December13 = new(2026, 12, 13);

        public enum Series
        {
            Percentiles,
            ProcessBehavior,
            WithinSle,
        }

        public enum Kind
        {
            Leaf,
            Upper,
        }

        [TestCase(Series.Percentiles, Kind.Leaf)]
        [TestCase(Series.Percentiles, Kind.Upper)]
        [TestCase(Series.ProcessBehavior, Kind.Leaf)]
        [TestCase(Series.ProcessBehavior, Kind.Upper)]
        [TestCase(Series.WithinSle, Kind.Leaf)]
        [TestCase(Series.WithinSle, Kind.Upper)]
        public void ReturnTheRecordedDaysOfTheWindow_WhenTheWindowIsValidWhateverTheTimeOfDay(Series series, Kind kind)
        {
            var scenario = new Scenario();

            var answer = scenario.Ask(series, kind, new Request(December1At0930, December14At1745));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Series"), "WHAT: a valid window did not return the recorded days. WHY: readers see the stored series for a valid request. HOW: call the stored series for the unit.");
                Assert.That(answer.RecordedDays, Is.SameAs(scenario.Stored(series)).Or.EqualTo(scenario.Stored(series)), "The recorded days of the window must be the stored series, in order.");
                scenario.VerifyRead(series, kind, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 14));
            }
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void TreatALoneBoundOrNoBoundAsAnOpenWindow(bool onlyStart, bool onlyEnd)
        {
            var scenario = new Scenario();
            DateTime? start = onlyStart ? December1At0930 : null;
            DateTime? end = onlyEnd ? December14At1745 : null;

            var answer = scenario.Ask(Series.Percentiles, Kind.Leaf, new Request(start, end));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Series"), "WHAT: a window with a missing bound was refused. WHY: a lone bound has nothing to be inverted against and stays a legal open window. HOW: refuse only when both bounds are given.");
                scenario.VerifyRead(Series.Percentiles, Kind.Leaf, onlyStart ? new DateOnly(2026, 12, 1) : null, onlyEnd ? new DateOnly(2026, 12, 14) : null);
            }
        }

        [TestCase(Series.Percentiles, Kind.Leaf)]
        [TestCase(Series.Percentiles, Kind.Upper)]
        [TestCase(Series.ProcessBehavior, Kind.Leaf)]
        [TestCase(Series.ProcessBehavior, Kind.Upper)]
        [TestCase(Series.WithinSle, Kind.Leaf)]
        [TestCase(Series.WithinSle, Kind.Upper)]
        public void RefuseTheRequestWithoutReadingAnyDay_WhenTheWindowEndsBeforeItStarts(Series series, Kind kind)
        {
            var scenario = new Scenario();

            var answer = scenario.Ask(series, kind, new Request(December14At1745, December1At0930));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Refused"), "WHAT: an inverted window was not refused. WHY: it would come back empty and read as nothing recorded. HOW: refuse a window whose start day is after its end day.");
                scenario.VerifyNothingRead();
            }
        }

        [TestCase(Kind.Leaf)]
        [TestCase(Kind.Upper)]
        public void RefuseTheRequestWithoutReadingAnyDay_WhenTheProcessBehaviorTypeIsNotSupported(Kind kind)
        {
            var scenario = new Scenario();

            var answer = scenario.Ask(Series.ProcessBehavior, kind, new Request(December1At0930, December14At1745) { ProcessBehaviorType = (ProcessBehaviorMetricType)99 });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Refused"), "WHAT: an unsupported process behavior type was not refused. WHY: an empty answer would read as nothing recorded. HOW: refuse a type that is not defined.");
                scenario.VerifyNothingRead();
            }
        }

        [TestCase(45, Kind.Leaf)]
        [TestCase(45, Kind.Upper)]
        [TestCase(0, Kind.Leaf)]
        [TestCase(120, Kind.Upper)]
        public void RefuseTheRequestWithoutReadingAnyDay_WhenTheHorizonIsNotKept(int horizon, Kind kind)
        {
            var scenario = new Scenario();

            var answer = scenario.Ask(Series.WithinSle, kind, new Request(December1At0930, December14At1745) { Horizon = horizon });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Refused"), "WHAT: a horizon other than 30, 60 or 90 days was not refused. WHY: the record keeps only those horizons. HOW: refuse any other horizon.");
                scenario.VerifyNothingRead();
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(90)]
        public void AnswerTheKeptHorizons_WhenTheHorizonIs30_60_Or90(int horizon)
        {
            var scenario = new Scenario();

            var answer = scenario.Ask(Series.WithinSle, Kind.Leaf, new Request(null, null) { Horizon = horizon });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Series"), "WHAT: a kept horizon was refused. WHY: 30, 60 and 90 days are recorded. HOW: accept the horizons the snapshot writer keeps.");
                scenario.VerifyRead(Series.WithinSle, Kind.Leaf, null, null, horizon);
            }
        }

        [TestCase(45)]
        [TestCase(0)]
        public void PassAnyHorizonOnToThePercentilesUnchecked_WhenAHorizonIsSent(int horizon)
        {
            var scenario = new Scenario();

            var answer = scenario.Ask(Series.Percentiles, Kind.Leaf, new Request(null, null) { Horizon = horizon });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Variant, Is.EqualTo("Series"), "WHAT: percentiles refused a horizon. WHY: the percentiles route has no horizon check, a horizon is ignored where the family has none. HOW: pass the horizon on without checking it.");
                scenario.VerifyPercentilesRead(Kind.Leaf, horizon);
            }
        }

        [Test]
        public void KnowExactlyThreeAnswerVariants_RefusedNoSuchUnitAndSeries()
        {
            var answerType = typeof(Team).Assembly.GetType("Lighthouse.Backend.Modules.FlowMetrics.Application.OverTimeAnswer`1");

            if (answerType == null)
            {
                Assert.Fail("WHAT: OverTimeAnswer does not exist. WHY: an over-time request answers Refused, NoSuchUnit or Series as a closed set. HOW: add OverTimeAnswer<T> with exactly those three variants.");
            }

            var variants = typeof(Team).Assembly.GetTypes()
                .Where(type => type != answerType && type.BaseType is { IsGenericType: true } baseType && baseType.GetGenericTypeDefinition() == answerType)
                .Select(type => type.Name.Split('`')[0]);

            Assert.That(variants, Is.EquivalentTo(AnswerVariants),
                "WHAT: the answer variants are not exactly Refused, NoSuchUnit and Series. WHY: the three refusal-before-lookup cases and the controllers' mapping cover exactly that closed set. HOW: keep the answer closed to those three variants.");
        }

        [Test]
        public void GiveEachCauseOfRefusalItsOwnReasonWhateverTheUnit()
        {
            var scenario = new Scenario();
            var invertedWindow = new Request(December14At1745, December1At0930);
            var unsupportedType = new Request(December1At0930, December14At1745) { ProcessBehaviorType = (ProcessBehaviorMetricType)99 };
            var unkeptHorizon = new Request(December1At0930, December14At1745) { Horizon = 45 };

            var invertedOnLeaf = scenario.Ask(Series.ProcessBehavior, Kind.Leaf, invertedWindow);
            var invertedOnUpper = scenario.Ask(Series.ProcessBehavior, Kind.Upper, invertedWindow);
            var unsupportedOnLeaf = scenario.Ask(Series.ProcessBehavior, Kind.Leaf, unsupportedType);
            var invertedWithinSle = scenario.Ask(Series.WithinSle, Kind.Leaf, invertedWindow);
            var unkeptHorizonWithinSle = scenario.Ask(Series.WithinSle, Kind.Leaf, unkeptHorizon);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(invertedOnLeaf.IsSameAnswerAs(invertedOnUpper), Is.True, "An inverted window is refused for the same reason on a leaf unit and an upper unit.");
                Assert.That(invertedOnLeaf.IsSameAnswerAs(unsupportedOnLeaf), Is.False, "WHAT: an inverted window and an unsupported type were refused for one reason. WHY: the reader is told which input to fix. HOW: give each refusal its own reason.");
                Assert.That(invertedWithinSle.IsSameAnswerAs(unkeptHorizonWithinSle), Is.False, "WHAT: an inverted window and an unkept horizon were refused for one reason. WHY: the reader is told which input to fix. HOW: give each refusal its own reason.");
            }
        }

        [Test]
        public void CheckTheTypeAndTheHorizonBeforeTheWindow_WhenBothAreBad()
        {
            var scenario = new Scenario();
            var badTypeValidWindow = new Request(December1At0930, December14At1745) { ProcessBehaviorType = (ProcessBehaviorMetricType)99 };
            var badTypeInvertedWindow = new Request(December14At1745, December1At0930) { ProcessBehaviorType = (ProcessBehaviorMetricType)99 };
            var badHorizonValidWindow = new Request(December1At0930, December14At1745) { Horizon = 45 };
            var badHorizonInvertedWindow = new Request(December14At1745, December1At0930) { Horizon = 45 };

            var typeWins = scenario.Ask(Series.ProcessBehavior, Kind.Leaf, badTypeInvertedWindow).IsSameAnswerAs(scenario.Ask(Series.ProcessBehavior, Kind.Leaf, badTypeValidWindow));
            var horizonWins = scenario.Ask(Series.WithinSle, Kind.Leaf, badHorizonInvertedWindow).IsSameAnswerAs(scenario.Ask(Series.WithinSle, Kind.Leaf, badHorizonValidWindow));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(typeWins, Is.True, "WHAT: with a bad type and an inverted window the reason was not the type. WHY: readers get the same message as before. HOW: check the type before the window.");
                Assert.That(horizonWins, Is.True, "WHAT: with a bad horizon and an inverted window the reason was not the horizon. WHY: readers get the same message as before. HOW: check the horizon before the window.");
            }
        }

        [TestCase(Series.Percentiles, Kind.Leaf)]
        [TestCase(Series.Percentiles, Kind.Upper)]
        [TestCase(Series.ProcessBehavior, Kind.Leaf)]
        [TestCase(Series.ProcessBehavior, Kind.Upper)]
        [TestCase(Series.WithinSle, Kind.Leaf)]
        [TestCase(Series.WithinSle, Kind.Upper)]
        public void AnswerThatNoSuchUnitExists_WhenAValidRequestNamesAUnitThatIsNotThere(Series series, Kind kind)
        {
            var scenario = new Scenario();
            var valid = new Request(December1At0930, December14At1745);

            var missing = scenario.AskAboutMissingUnit(series, kind, valid, number: 404);
            var anotherMissing = scenario.AskAboutMissingUnit(series, kind, valid, number: 405);
            var existing = scenario.Ask(series, kind, valid);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missing.Variant, Is.EqualTo("NoSuchUnit"), "WHAT: a unit that does not exist did not answer NoSuchUnit. WHY: the route answers 404. HOW: look the unit up after the checks and answer NoSuchUnit when it is absent.");
                Assert.That(missing.IsSameAnswerAs(anotherMissing), Is.True, "Every missing unit answers the same way.");
                Assert.That(missing.IsSameAnswerAs(existing), Is.False, "A missing unit must not answer like an existing one.");
                scenario.VerifyUnitLookedUpOnItsOwnLevelOnly(kind);
            }
        }

        [TestCase(Series.Percentiles, Kind.Leaf, "inverted")]
        [TestCase(Series.Percentiles, Kind.Upper, "inverted")]
        [TestCase(Series.ProcessBehavior, Kind.Leaf, "inverted")]
        [TestCase(Series.ProcessBehavior, Kind.Upper, "inverted")]
        [TestCase(Series.WithinSle, Kind.Leaf, "inverted")]
        [TestCase(Series.ProcessBehavior, Kind.Leaf, "type")]
        [TestCase(Series.ProcessBehavior, Kind.Upper, "type")]
        [TestCase(Series.WithinSle, Kind.Leaf, "horizon")]
        [TestCase(Series.WithinSle, Kind.Upper, "horizon")]
        [TestCase(Series.WithinSle, Kind.Upper, "inverted")]
        public void RefuseBeforeLookingForTheUnit_WhenTheRequestIsBadAndTheUnitIsMissing(Series series, Kind kind, string cause)
        {
            var scenario = new Scenario();
            var bad = Request.Bad(cause);

            var onMissing = scenario.AskAboutMissingUnit(series, kind, bad, number: 404);
            var onExisting = scenario.Ask(series, kind, bad);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(onMissing.Variant, Is.EqualTo("Refused"), "WHAT: a bad request for a missing unit was not refused. WHY: a bad window must answer 400, never 404. HOW: refuse before looking the unit up.");
                Assert.That(onMissing.IsSameAnswerAs(onExisting), Is.True, "A refusal must not depend on whether the unit exists.");
                scenario.VerifyNoUnitLookedUp();
                scenario.VerifyNothingRead();
            }
        }

        /// <summary>
        /// L2: a window is refused exactly when both bounds are given and the start day is later than the end day;
        /// a lone bound or no bound is accepted. Cases are pairs of nullable dates from 2020 to 2030 with equal days
        /// and the same day at different times, generated from a fixed seed per case so a failure names its seed.
        /// </summary>
        [Test]
        public void RefuseAWindowExactlyWhenBothBoundsAreGivenAndTheStartDayIsLater()
        {
            var firstDay = new DateOnly(2020, 1, 1);
            var invertedBySeries = Enum.GetValues<Series>().ToDictionary(series => series, series => new Scenario().Ask(series, Kind.Leaf, new Request(December14At1745, December1At0930)));

            for (var seed = 1; seed <= 200; seed++)
            {
                var random = new Random(seed);
                DateTime? start = seed % 5 == 0 ? null : RandomMoment(random, firstDay);
                DateTime? end = seed % 7 == 0 ? null : seed % 3 == 0 && start.HasValue ? start.Value.Date.AddHours(random.Next(0, 24)) : RandomMoment(random, firstDay);
                var expectedRefused = start.HasValue && end.HasValue && DateOnly.FromDateTime(start.Value) > DateOnly.FromDateTime(end.Value);

                foreach (var series in Enum.GetValues<Series>())
                {
                    var answer = new Scenario().Ask(series, Kind.Leaf, new Request(start, end));

                    using (Assert.EnterMultipleScope())
                    {
                        Assert.That(answer.IsSameAnswerAs(invertedBySeries[series]), Is.EqualTo(expectedRefused), $"Seed {seed}, {series}: window {start:o} to {end:o} must be {(expectedRefused ? "refused" : "accepted")}.");
                        Assert.That(answer.Variant, Is.EqualTo(expectedRefused ? "Refused" : "Series"), $"Seed {seed}, {series}: window {start:o} to {end:o}.");
                    }
                }
            }
        }

        private static DateTime RandomMoment(Random random, DateOnly firstDay)
        {
            return firstDay.AddDays(random.Next(0, 3653)).ToDateTime(TimeOnly.MinValue).AddMinutes(random.Next(0, 1440));
        }

        private sealed record Request(DateTime? Start, DateTime? End)
        {
            public int Horizon { get; init; } = 30;

            public int? PercentilesHorizon => Horizon == 30 ? null : Horizon;

            public ProcessBehaviorMetricType ProcessBehaviorType { get; init; } = ProcessBehaviorMetricType.Throughput;

            public static Request Bad(string cause) => cause switch
            {
                "inverted" => new Request(December14At1745, December1At0930),
                "type" => new Request(December1At0930, December14At1745) { ProcessBehaviorType = (ProcessBehaviorMetricType)99 },
                _ => new Request(December1At0930, December14At1745) { Horizon = 45 },
            };
        }

        private sealed class Scenario
        {
            private readonly Mock<IPercentilesOverTimeSeriesQuery> percentiles = new();

            private readonly Mock<IProcessBehaviorSeriesQuery> processBehavior = new();

            private readonly Mock<IWithinSleOverTimeSeriesQuery> withinSle = new();

            private readonly Mock<IUnitReader> units = new();

            private readonly IReadOnlyList<PercentilesOverTimeSnapshot> storedPercentiles = [new() { Id = 1 }, new() { Id = 2 }];

            private readonly IReadOnlyList<ProcessBehaviorSnapshot> storedProcessBehavior = [new() { Id = 3 }, new() { Id = 4 }];

            private readonly WithinSleOverTimeDto storedWithinSle = new(70, 10, [], 5);

            public Scenario()
            {
                units.Setup(reader => reader.FindTeam(1)).Returns(new Team { Id = 1 });
                units.Setup(reader => reader.FindPortfolio(2)).Returns(new Portfolio { Id = 2 });
                percentiles.Setup(query => query.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<MetricType>(), It.IsAny<int?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>())).Returns(storedPercentiles);
                processBehavior.Setup(query => query.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<ProcessBehaviorMetricType>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>())).Returns(storedProcessBehavior);
                withinSle.Setup(query => query.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>())).Returns(storedWithinSle);
            }

            public object Stored(Series series) => series switch
            {
                Series.Percentiles => storedPercentiles,
                Series.ProcessBehavior => storedProcessBehavior,
                _ => storedWithinSle,
            };

            public Answer Ask(Series series, Kind kind, Request request) => Ask(series, KnownUnit(kind), request);

            public Answer AskAboutMissingUnit(Series series, Kind kind, Request request, int number) =>
                Ask(series, kind == Kind.Leaf ? UnitId.ForTeam(number) : UnitId.ForPortfolio(number), request);

            public void VerifyRead(Series series, Kind kind, DateOnly? from, DateOnly? to, int horizon = 30)
            {
                var id = KnownUnit(kind);
                var owner = kind == Kind.Leaf ? OwnerType.Team : OwnerType.Portfolio;

                switch (series)
                {
                    case Series.Percentiles:
                        percentiles.Verify(query => query.GetSeries(id.Number, owner, MetricType.CycleTime, null, from, to), Times.Once);
                        break;
                    case Series.ProcessBehavior:
                        processBehavior.Verify(query => query.GetSeries(id.Number, owner, ProcessBehaviorMetricType.Throughput, from, to), Times.Once);
                        break;
                    default:
                        withinSle.Verify(query => query.GetSeries(id.Number, owner, horizon, from, to), Times.Once);
                        break;
                }
            }

            public void VerifyPercentilesRead(Kind kind, int horizon)
            {
                var id = KnownUnit(kind);
                percentiles.Verify(query => query.GetSeries(id.Number, kind == Kind.Leaf ? OwnerType.Team : OwnerType.Portfolio, MetricType.CycleTime, horizon, null, null), Times.Once);
            }

            public void VerifyNothingRead()
            {
                Assert.That(percentiles.Invocations.Count + processBehavior.Invocations.Count + withinSle.Invocations.Count, Is.Zero,
                    "WHAT: a refused request still read recorded days. WHY: a refusal answers before any read. HOW: return the refusal before calling a series.");
            }

            public void VerifyNoUnitLookedUp()
            {
                Assert.That(units.Invocations, Is.Empty, "WHAT: a refused request still looked the unit up. WHY: a refusal answers before the unit is looked up, so a bad window never reads as not found. HOW: refuse first.");
            }

            public void VerifyUnitLookedUpOnItsOwnLevelOnly(Kind kind)
            {
                using (Assert.EnterMultipleScope())
                {
                    units.Verify(reader => reader.FindTeam(It.IsAny<int>()), kind == Kind.Leaf ? Times.AtLeastOnce() : Times.Never());
                    units.Verify(reader => reader.FindPortfolio(It.IsAny<int>()), kind == Kind.Upper ? Times.AtLeastOnce() : Times.Never());
                }
            }

            private static UnitId KnownUnit(Kind kind) => kind == Kind.Leaf ? UnitId.ForTeam(1) : UnitId.ForPortfolio(2);

            private Answer Ask(Series series, UnitId unit, Request request)
            {
                var history = History.Over(percentiles.Object, processBehavior.Object, withinSle.Object, units.Object);

                return series switch
                {
                    Series.Percentiles => history.Ask("Percentiles", unit, MetricType.CycleTime, request.PercentilesHorizon, request.Start, request.End),
                    Series.ProcessBehavior => history.Ask("ProcessBehavior", unit, request.ProcessBehaviorType, request.Start, request.End),
                    _ => history.Ask("WithinSle", unit, request.Horizon, request.Start, request.End),
                };
            }
        }

        /// <summary>
        /// A reader's view of an answer: which variant it is, the recorded days it carries, and whether it is
        /// the same answer as another. A variant is named as the design names it: Refused, NoSuchUnit or Series.
        /// </summary>
        private sealed class Answer
        {
            private readonly object raw;

            public Answer(object raw)
            {
                this.raw = raw;
            }

            public string Variant => raw.GetType().Name.Split('`')[0];

            public object? RecordedDays
            {
                get
                {
                    var property = raw.GetType().GetProperty("RecordedDays");

                    if (property == null)
                    {
                        Assert.Fail($"WHAT: the {Variant} answer has no RecordedDays. WHY: a valid request returns the stored days as the series variant's RecordedDays. HOW: expose the series the variant read as the public property RecordedDays.");
                    }

                    return property.GetValue(raw);
                }
            }

            public bool IsSameAnswerAs(Answer other) => raw.Equals(other.raw);
        }

        private sealed class History
        {
            private const string PortTypeName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IOverTimeHistory";

            private readonly Type portType;

            private readonly object instance;

            private History(Type portType, object instance)
            {
                this.portType = portType;
                this.instance = instance;
            }

            public static History Over(IPercentilesOverTimeSeriesQuery percentiles, IProcessBehaviorSeriesQuery processBehavior, IWithinSleOverTimeSeriesQuery withinSle, IUnitReader units)
            {
                var portType = typeof(Team).Assembly.GetType(PortTypeName);

                if (portType == null)
                {
                    Assert.Fail($"WHAT: the over-time capability {PortTypeName} does not exist. WHY: window, horizon and type checks must live in one capability both unit kinds and the controllers call. HOW: add IOverTimeHistory with Percentiles, ProcessBehavior and WithinSle, each answering Refused, NoSuchUnit or Series.");
                }

                var implementation = typeof(Team).Assembly.GetTypes().FirstOrDefault(type => type.IsClass && !type.IsAbstract && portType!.IsAssignableFrom(type));

                if (implementation == null)
                {
                    Assert.Fail($"WHAT: nothing implements {PortTypeName}. WHY: controllers ask it for the series. HOW: add a class over the three series ports and the unit reader that implements it.");
                }

                return new History(portType!, Activator.CreateInstance(implementation!, percentiles, processBehavior, withinSle, units)!);
            }

            public Answer Ask(string method, params object?[] arguments)
            {
                var found = portType.GetMethod(method);

                if (found == null)
                {
                    Assert.Fail($"WHAT: the over-time capability has no {method}. WHY: each series is asked through it. HOW: add {method}(unit, ..., start, end).");
                }

                return new Answer(found!.Invoke(instance, arguments)!);
            }
        }
    }
}
