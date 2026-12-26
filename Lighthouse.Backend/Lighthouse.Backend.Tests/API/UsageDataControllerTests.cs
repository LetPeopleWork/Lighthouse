using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models.UsageData;
using Lighthouse.Backend.Platform.UsageData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// Reading what a browser posted. Everything here is a number or a choice from a closed list,
    /// and every part is optional on the wire because a whole number left out of a message arrives
    /// as zero rather than as absent - so the reader has to establish that a value was actually sent.
    /// The cost of getting that wrong lands on the smallest values there are, which are also the
    /// commonest: the first event of a visit, reported the instant it happened, is zero twice over.
    /// </summary>
    [TestFixture]
    [Category("epic-5733-opt-in-usage-data")]
    public class UsageDataControllerTests
    {
        private const string APresentedToken = "a-token-a-browser-presented";

        private static readonly UsageDataReportSection[] ThroughputAndWip = [UsageDataReportSection.Throughput, UsageDataReportSection.Wip];

        private static readonly JsonSerializerOptions AsTheApplicationReadsIt =
            new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        /// <summary>
        /// Zero is a real answer to both questions. An event reported the moment it happened waited
        /// no time at all, and the first event of a visit is the zeroth in its order - so a reader
        /// that requires these to be positive throws away the opening event of every visit anybody
        /// ever makes, and the figures start one event late for everyone.
        /// </summary>
        [TestCase(0, 0, TestName = "AnEventTakenIn(the first one, reported at once)")]
        [TestCase(0, 4, TestName = "AnEventTakenIn(reported at once, later in the visit)")]
        [TestCase(2500, 0, TestName = "AnEventTakenIn(the first one, held on to for a while)")]
        public async Task AnEventCarryingTheSmallestNumbersThereAre_IsStillAnEvent(int offsetMs, int sequence)
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchReporting(offsetMs, sequence), APresentedToken, TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>(),
                    "a perfectly ordinary event was refused");
                Assert.That(queue.TryTakeNext(out var waiting), Is.True,
                    "the event was accepted and then not kept, so nothing about the opening moment "
                    + "of anybody's visit ever reaches the figures");
                Assert.That(waiting!.Events[0].OffsetMs, Is.EqualTo(offsetMs),
                    "how long the browser held on to the event was not read as sent");
                Assert.That(waiting.Events[0].Sequence, Is.EqualTo(sequence),
                    "where the event sat in the visit was not read as sent");
            }
        }

        /// <summary>
        /// The web page has never named a source and a tab still holding an old page never will, so a
        /// batch that names none is a browser's. A client names its own, and that name is what waits.
        /// </summary>
        [TestCase(null, UsageDataSource.Browser, TestName = "ABatchNamingNoSource_WaitsAsABrowsers")]
        [TestCase(UsageDataSource.Browser, UsageDataSource.Browser)]
        [TestCase(UsageDataSource.Cli, UsageDataSource.Cli)]
        [TestCase(UsageDataSource.Mcp, UsageDataSource.Mcp)]
        public async Task ABatch_WaitsUnderTheSourceItCameFrom(UsageDataSource? declared, UsageDataSource expected)
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchReporting(0, 0, declared), APresentedToken, TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>());
                Assert.That(queue.TryTakeNext(out var waiting), Is.True, "the batch was not kept");
                Assert.That(waiting!.Source, Is.EqualTo(expected),
                    "the batch waits under a source other than the one it came from, so its events "
                    + "would be counted under the wrong surface");
            }
        }

        /// <summary>
        /// A source travels as a name, but a bare number binds too, and a number that names none of
        /// the three would reach the collector as a fourth surface nobody declared.
        /// </summary>
        [Test]
        public async Task ABatchNamingASourceOutsideTheThree_IsRefusedAndNothingWaits()
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchReporting(0, 0, (UsageDataSource)7), APresentedToken,
                TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestResult>(),
                    "a source that is none of the three was taken in");
                Assert.That(queue.TryTakeNext(out _), Is.False,
                    "the batch was refused and kept anyway");
            }
        }

        /// <summary>
        /// A number no browser of ours can produce means the message was not written by our page, and
        /// there is nothing to be gained from guessing what was meant.
        /// </summary>
        [TestCase(-1, 0, TestName = "AnEventRefused(a delay that ran backwards)")]
        [TestCase(0, -1, TestName = "AnEventRefused(a position before the first)")]
        public async Task AnEventCarryingANumberNoBrowserCouldHaveSent_IsRefusedRatherThanGuessed(
            int offsetMs, int sequence)
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchReporting(offsetMs, sequence), APresentedToken, TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestResult>(),
                    "a message our own page could not have written was accepted");
                Assert.That(queue.TryTakeNext(out _), Is.False,
                    "it was refused and kept anyway, so what the collector is told came from "
                    + "something other than this product's own page");
            }
        }

        /// <summary>
        /// The only answer here that says anything back. Our own page is the only thing that posts
        /// to it, so an answer it cannot read is our bug rather than somebody probing - and the two
        /// words it will accept are the whole of what whoever is debugging needs.
        /// </summary>
        [TestCase("maybe")]
        [TestCase("")]
        [TestCase("GRANTED?")]
        public async Task AnAnswerThatIsNeitherOfTheTwo_SaysWhichTwoItWouldHaveTaken(string given)
        {
            var controller = AController(new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>()), null);

            var answer = await controller.RecordDecision(
                new UsageDataConsentRequestDto(given), TestContext.CurrentContext.CancellationToken);

            var refusal = answer.Result as BadRequestObjectResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Not.Null, "an answer that is neither of the two was recorded");
                Assert.That(refusal!.Value?.ToString(), Does.Contain("granted").And.Contains("declined"),
                    "the refusal does not name the two answers it would have taken, so whoever is "
                    + "looking at a page that stopped working has nothing to go on");
            }
        }

        /// <summary>
        /// A tab opening may say roughly how many Features its page holds, and that band waits with it.
        /// </summary>
        [Test]
        public async Task ATabOpeningCarryingABand_WaitsWithThatBand()
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchOf(APortfolioTabOpening(UsageDataFeaturesHeld.From400)), APresentedToken,
                TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>(), "a tab opening with one of the six bands was refused");
                Assert.That(queue.TryTakeNext(out var waiting), Is.True, "the opening was accepted and then not kept");
                Assert.That(waiting!.Events[0].FeaturesHeld, Is.EqualTo(UsageDataFeaturesHeld.From400),
                    "the band was not kept as it was sent");
            }
        }

        /// <summary>
        /// A number that names none of the six bands could be a count of Features, and a count could
        /// single out one instance.
        /// </summary>
        [TestCase(920)]
        [TestCase(6)]
        public async Task ATabOpeningCarryingABandOutsideTheSix_IsRefusedAndNothingWaits(int band)
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchOf(APortfolioTabOpening((UsageDataFeaturesHeld)band)), APresentedToken,
                TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestResult>(), "a band that is none of the six was taken in");
                Assert.That(queue.TryTakeNext(out _), Is.False, "the opening was refused and kept anyway");
            }
        }

        /// <summary>
        /// Only the two tab openings have a page whose size they could report.
        /// </summary>
        [Test]
        public async Task AReportBeingCreatedCarryingABand_IsRefusedAndNothingWaits()
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var aReportCreated = new UsageDataEventDto(
                UsageDataEventName.ReportCreated,
                Route: null,
                WorkTrackingSystem: null,
                OptionalFeature: null,
                Enabled: null,
                SizingMoment: null,
                OffsetMs: 0,
                Sequence: 0,
                ReportTemplate: UsageDataReportTemplate.ThenAndNow,
                FeaturesHeld: UsageDataFeaturesHeld.From400);

            var answer = await controller.HandInEvents(
                ABatchOf(aReportCreated), APresentedToken, TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestResult>(), "a band on an event that opens no page was taken in");
                Assert.That(queue.TryTakeNext(out _), Is.False, "the event was refused and kept anyway");
            }
        }

        /// <summary>
        /// A band travels by its name only. Read as the application reads every message, a number - bare
        /// or in quotes - is not a band, including the numbers the six bands are stored as.
        /// </summary>
        [TestCase("920")]
        [TestCase("4")]
        [TestCase("0")]
        [TestCase("\"920\"")]
        [TestCase("\"4\"")]
        public void ABandWrittenAsANumber_IsNotReadAsABand(string written)
        {
            Assert.That(() => ReadAsTheApplicationReadsIt(written), Throws.InstanceOf<JsonException>(),
                $"{written} was read as a band, so a count of Features could pass for one");
        }

        [Test]
        public void ABandWrittenByItsName_IsReadAsThatBand()
        {
            Assert.That(ReadAsTheApplicationReadsIt("\"From101To399\"").FeaturesHeld,
                Is.EqualTo(UsageDataFeaturesHeld.From101To399));
        }

        /// <summary>
        /// The sections a created report shows wait with it, read from the message as the application reads every message.
        /// </summary>
        [Test]
        public async Task AReportBeingCreatedWithItsSections_WaitsWithThem()
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            await controller.HandInEvents(
                ABatchOf(ReadAReportCreatedShowing("Throughput", "Wip")), APresentedToken, TestContext.CurrentContext.CancellationToken);

            Assert.That(queue.TryTakeNext(out var waiting) ? waiting.Events.Single().ReportSections : null, Is.EqualTo(ThroughputAndWip));
        }

        /// <summary>
        /// Adding or removing a level is counted by the level's place counted from the Teams, as a plain whole number, and
        /// that number waits with it. The Teams are the first place, so the level right above them is the second.
        /// </summary>
        [TestCase(UsageDataEventName.LevelAdded, 7)]
        [TestCase(UsageDataEventName.LevelRemoved, 2)]
        public async Task ALevelAddedOrRemoved_WaitsWithItsPlace(UsageDataEventName name, int place)
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchOf(ALevelChange(name, place)), APresentedToken, TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>(), $"{name} on place {place} was refused");
                Assert.That(queue.TryTakeNext(out var waiting), Is.True, $"{name} was accepted and then not kept");
                Assert.That(waiting?.Events[0].LevelPlace, Is.EqualTo(place),
                    $"{name} waits without the place it was sent with, so the level change is counted on no place");
            }
        }

        /// <summary>
        /// A level change from a browser still on the bundle before places existed carries none, and a place that is the
        /// Teams' own, or no place at all, names no level that can be added or removed. Its batch is refused and nothing
        /// of it is counted. A number far beyond any organization's levels is refused too, so a place can never pass for
        /// an id.
        /// </summary>
        [TestCase(UsageDataEventName.LevelAdded, null, TestName = "ALevelAddedWithoutAPlace_IsRefusedAndNothingWaits")]
        [TestCase(UsageDataEventName.LevelRemoved, null, TestName = "ALevelRemovedWithoutAPlace_IsRefusedAndNothingWaits")]
        [TestCase(UsageDataEventName.LevelAdded, 1, TestName = "ALevelAddedOnTheTeamsPlace_IsRefusedAndNothingWaits")]
        [TestCase(UsageDataEventName.LevelAdded, 0, TestName = "ALevelAddedOnPlaceZero_IsRefusedAndNothingWaits")]
        [TestCase(UsageDataEventName.LevelRemoved, -3, TestName = "ALevelRemovedOnANegativePlace_IsRefusedAndNothingWaits")]
        [TestCase(UsageDataEventName.LevelAdded, 101, TestName = "ALevelAddedOnAPlaceNoOrganizationHas_IsRefusedAndNothingWaits")]
        public async Task ALevelAddedOrRemovedOnNoPlaceAboveTheTeams_IsRefusedAndNothingWaits(UsageDataEventName name, int? place)
        {
            var queue = new UsageDataEventQueue(Mock.Of<ILogger<UsageDataEventQueue>>());
            var controller = AController(queue, ABrowserThatAgreed());

            var answer = await controller.HandInEvents(
                ABatchOf(ALevelChange(name, place)), APresentedToken, TestContext.CurrentContext.CancellationToken);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestResult>(), $"{name} on place {place?.ToString() ?? "none"} was taken in");
                Assert.That(queue.TryTakeNext(out _), Is.False, $"{name} on place {place?.ToString() ?? "none"} was refused and kept anyway");
            }
        }

        [Test]
        public void APlaceWrittenAsAWholeNumber_IsReadAsThatNumber()
        {
            Assert.That(ReadALevelAddedOn("7").LevelPlace, Is.EqualTo(7));
        }

        /// <summary>
        /// The place is only ever a number. A word, a fraction or a number written as text is not read as a place.
        /// </summary>
        [TestCase("\"Second\"")]
        [TestCase("\"7\"")]
        [TestCase("2.5")]
        public void APlaceWrittenAsAnythingButAWholeNumber_IsNotReadAsAPlace(string written)
        {
            Assert.That(() => ReadALevelAddedOn(written), Throws.InstanceOf<JsonException>(),
                $"{written} was read as a level's place, so something other than a number could travel in it");
        }

        private static UsageDataEventDto ReadALevelAddedOn(string place)
        {
            return JsonSerializer.Deserialize<UsageDataEventDto>(
                $"{{\"name\":\"LevelAdded\",\"levelPlace\":{place},\"offsetMs\":0,\"sequence\":0}}", AsTheApplicationReadsIt)!;
        }

        private static UsageDataEventDto ALevelChange(UsageDataEventName name, int? place)
        {
            return new UsageDataEventDto(
                name,
                Route: null,
                WorkTrackingSystem: null,
                OptionalFeature: null,
                Enabled: null,
                SizingMoment: null,
                OffsetMs: 0,
                Sequence: 0,
                LevelPlace: place);
        }

        private static UsageDataEventDto ReadAsTheApplicationReadsIt(string band)
        {
            return JsonSerializer.Deserialize<UsageDataEventDto>(
                $"{{\"name\":\"PortfolioTabOpened\",\"route\":\"PortfolioDetail_Features\",\"featuresHeld\":{band},\"offsetMs\":0,\"sequence\":0}}",
                AsTheApplicationReadsIt)!;
        }

        private static UsageDataEventDto ReadAReportCreatedShowing(params string[] sections)
        {
            return JsonSerializer.Deserialize<UsageDataEventDto>(
                $"{{\"name\":\"ReportCreated\",\"reportTemplate\":\"ThenAndNow\",\"reportSections\":{JsonSerializer.Serialize(sections)},\"offsetMs\":0,\"sequence\":0}}",
                AsTheApplicationReadsIt)!;
        }

        private static UsageDataEventDto APortfolioTabOpening(UsageDataFeaturesHeld band)
        {
            return new UsageDataEventDto(
                UsageDataEventName.PortfolioTabOpened,
                UsageDataRouteKey.PortfolioDetail_Features,
                WorkTrackingSystem: null,
                OptionalFeature: null,
                Enabled: null,
                SizingMoment: null,
                OffsetMs: 0,
                Sequence: 0,
                FeaturesHeld: band);
        }

        private static UsageDataEventBatchDto ABatchOf(UsageDataEventDto reported)
        {
            return new UsageDataEventBatchDto([reported]);
        }

        private static UsageDataEventBatchDto ABatchReporting(
            int offsetMs, int sequence, UsageDataSource? source = null)
        {
            return new UsageDataEventBatchDto(
                [new UsageDataEventDto(
                    UsageDataEventName.TeamTabOpened,
                    UsageDataRouteKey.TeamDetail_Metrics,
                    WorkTrackingSystem: null,
                    OptionalFeature: null,
                    Enabled: null,
                    SizingMoment: null,
                    offsetMs,
                    sequence)],
                source);
        }

        private static UsageDataEmitPermit ABrowserThatAgreed()
        {
            return new UsageDataEmitPermit("a-pseudonym-this-browser-is-counted-under");
        }

        private static UsageDataController AController(IUsageDataEventQueue queue, UsageDataEmitPermit? permit)
        {
            var gate = new Mock<IUsageDataGate>();
            gate.Setup(agreeing => agreeing.RequestPermitAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(permit);

            var consents = new Mock<IUsageDataConsentService>();
            consents
                .Setup(service => service.RecordDecisionAsync(
                    It.IsAny<UsageDataDecision>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("a-token-this-instance-minted");

            return new UsageDataController(consents.Object, gate.Object, queue);
        }
    }
}
