using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Models.UsageData;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UsageData;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Integration.UsageData
{
    /// <summary>
    /// What "every report in one place, created and removed in bulk" adds to the usage data a consenting browser,
    /// or a client, hands in: four events that carry their name and nothing else - the Reports page shown, a bulk
    /// creation sent, a bulk removal sent, and one PDF of several reports started. Not how many reports or owners,
    /// not which, not their names, windows, outcomes or reasons. Each is appended after the PDF export, so every
    /// event named before keeps the number older browsers and instances still send.
    ///
    /// Written as what a browser posts and what reaches the collector, naming everything as text, because that is
    /// how it travels. No web host runs: the message goes through the controller, the queue and the way out as
    /// they are, and only the collector at the far end is a stand-in.
    /// </summary>
    [TestFixture]
    [Category("epic-5733-opt-in-usage-data")]
    [Category("epic-6350-bulk-reports")]
    public class BulkReportsUsageEventTests
    {
        private const string TheLastEventNamedBeforeThem = "ReportPdfExportStarted";

        private const string UsageDataPage = "docs/settings/usagedata.md";

        private static readonly JsonSerializerOptions AsTheApplicationReadsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        private static readonly Dictionary<string, int> EveryEventNamedBeforeThem = new(StringComparer.Ordinal)
        {
            ["TeamTabOpened"] = 0,
            ["PortfolioTabOpened"] = 1,
            ["TeamCreated"] = 2,
            ["TeamDeleted"] = 3,
            ["PortfolioCreated"] = 4,
            ["PortfolioDeleted"] = 5,
            ["TeamManualForecastRun"] = 6,
            ["WorkTrackingSystemConnected"] = 7,
            ["TeamRefreshTriggered"] = 8,
            ["PortfolioRefreshTriggered"] = 9,
            ["OptionalFeatureToggled"] = 10,
            ["TeamForecastRealityCheckRun"] = 11,
            ["TeamRefinementConfigured"] = 12,
            ["TeamSizingVoteCast"] = 13,
            ["TeamSizingReadinessReached"] = 14,
            ["TeamRefinementDayVerdictShown"] = 15,
            ["ReportCreated"] = 16,
            ["ReportOpened"] = 17,
            ["ReportDeleted"] = 18,
            ["WorkTrackingSystemFieldsChanged"] = 19,
            ["ReportPdfExportStarted"] = 20,
        };

        private static readonly string[] EverythingThePageSaysTravels =
        [
            "version",
            "deployment_mode",
            "licence_tier",
            "auth_enabled",
            "source",
            "$ip",
            "$geoip_disable",
        ];

        // One of the four over the address: that each may carry nothing is proven on the declaration of every event.
        [Test]
        public async Task A_bulk_creation_travels_with_its_name_and_nothing_else()
        {
            var messages = EveryMessageIn(await WhatTheCollectorReceivesFor(AnEvent("ReportBulkCreationStarted")));
            Assert.That(messages, Has.Count.EqualTo(1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(messages[0].GetProperty("event").GetString(), Is.EqualTo("ReportBulkCreationStarted"));
                Assert.That(PropertyNames(messages[0].GetProperty("properties")), Is.EquivalentTo(EverythingThePageSaysTravels),
                    "nothing about the reports, their owners, how many there were or how a run ended may travel with the event");
            }
        }

        /// <summary>The name is the contract and the number is whatever is next when the slice lands, so this pins the order, never the number.</summary>
        [TestCase("AllReportsListed")]
        [TestCase("ReportBulkCreationStarted")]
        [TestCase("ReportBulkRemovalStarted")]
        [TestCase("ReportCombinedPdfExportStarted")]
        public void The_event_is_appended_after_the_PDF_export_never_inserted(string name)
        {
            var named = TheEventsUsageDataNames();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(named.Keys, Does.Contain(name), $"{name} is not on the list");
                Assert.That(
                    named.TryGetValue(name, out var itsNumber) ? itsNumber - named[TheLastEventNamedBeforeThem] : 0,
                    Is.GreaterThan(0),
                    $"{name} must come after {TheLastEventNamedBeforeThem}");
            }
        }

        // Holds today and must keep holding as each of the four is appended.
        [Test]
        public void Every_event_named_before_them_keeps_its_number()
        {
            var named = TheEventsUsageDataNames();
            var before = EveryEventNamedBeforeThem.Keys.Where(named.ContainsKey).ToDictionary(key => key, key => named[key], StringComparer.Ordinal);

            Assert.That(before, Is.EquivalentTo(EveryEventNamedBeforeThem), "an event named before these changed its number");
        }

        // Data leaving that the page does not describe is data nobody was told about.
        [TestCase("Every report was listed")]
        [TestCase("Reports were created for several Teams or Portfolios")]
        [TestCase("Several reports were removed at once")]
        [TestCase("Several reports were exported as one PDF")]
        public void The_usage_data_page_has_one_row_for_the_event_saying_nothing_travels_with_it(string rowSays)
        {
            var rows = RowsStartingWith(rowSays);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Has.Count.EqualTo(1), "the page has one row for the event");
                Assert.That(rows, Has.All.Contains("Nothing"));
            }
        }

        [TestCase("A report was created", "Create reports")]
        [TestCase("A report was deleted", "already gone")]
        [TestCase("A report was exported as a PDF", "one report selected")]
        public void The_usage_data_page_says_what_the_bulk_actions_add_to_an_existing_event(string rowSays, string itNowSays)
        {
            var rows = RowsStartingWith(rowSays);

            Assert.That(rows, Has.Count.EqualTo(1).And.All.Contains(itNowSays));
        }

        // --- Steps ---

        private static async Task<string> WhatTheCollectorReceivesFor(string posted)
        {
            var permit = new UsageDataEmitPermit("a-pseudonym-this-browser-is-counted-under");
            var gate = Mock.Of<IUsageDataGate>(agreeing => agreeing.RequestPermitAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult<UsageDataEmitPermit?>(permit));
            var queue = new UsageDataEventQueue(NullLogger<UsageDataEventQueue>.Instance);

            await new UsageDataController(Mock.Of<IUsageDataConsentService>(), gate, queue)
                .HandInEvents(JsonSerializer.Deserialize<UsageDataEventBatchDto>(posted, AsTheApplicationReadsIt)!, "a-token", CancellationToken.None);
            Assert.That(queue.TryTakeNext(out var waiting), Is.True, $"{posted} was not kept");

            using var collector = new TheCollector();
            var clients = Mock.Of<IHttpClientFactory>(factory => factory.CreateClient(It.IsAny<string>()) == new HttpClient(collector, false));
            var instance = Mock.Of<IUsageDataInstanceProperties>(properties => properties.Describe() == new UsageDataInstanceFacts("v26.9.13", UsageDataDeploymentMode.Docker, "Community", false, true));
            var configuration = Mock.Of<IOptionsMonitor<UsageDataConfiguration>>(options => options.CurrentValue == new UsageDataConfiguration { CollectorBaseUrl = "https://collector.usage-data-tests.invalid/", ProjectApiKey = "a-key" });

            await new PostHogUsageDataPublisher(clients, configuration, instance, Mock.Of<ILighthouseClock>(), NullLogger<PostHogUsageDataPublisher>.Instance)
                .PublishAsync(permit, waiting!, CancellationToken.None);
            return collector.Received;
        }

        private static string AnEvent(string name)
            => $"{{\"events\":[{{\"name\":\"{name}\",\"offsetMs\":0,\"sequence\":0}}]}}";

        private static List<JsonElement> EveryMessageIn(string sent)
        {
            if (string.IsNullOrEmpty(sent))
            {
                return [];
            }

            using var document = JsonDocument.Parse(sent);
            return [.. document.RootElement.EnumerateArray().Select(message => message.Clone())];
        }

        private static List<string> PropertyNames(JsonElement carried)
            => [.. carried.EnumerateObject().Select(property => property.Name)];

        private static Dictionary<string, int> TheEventsUsageDataNames()
        {
            var vocabulary = typeof(Backend.Program).Assembly.GetTypes()
                .First(type => type.IsEnum && type.Name.Equals("UsageDataEventName", StringComparison.Ordinal));

            return Enum.GetNames(vocabulary).ToDictionary(name => name, name => (int)Enum.Parse(vocabulary, name), StringComparer.Ordinal);
        }

        private static List<string> RowsStartingWith(string rowSays)
            => [.. TheUsageDataPage().Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.StartsWith($"| {rowSays} |", StringComparison.Ordinal))];

        private static string TheUsageDataPage()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Lighthouse.sln could not be found to anchor the docs read.");
            var repositoryRoot = Directory.GetParent(directory!.FullName)!.FullName;

            return File.ReadAllText(Path.Combine(repositoryRoot, UsageDataPage.Replace('/', Path.DirectorySeparatorChar)));
        }

        /// <summary>Answers in place of the network and keeps what it was posted.</summary>
        private sealed class TheCollector : HttpMessageHandler
        {
            public string Received { get; private set; } = string.Empty;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Received = request.Content is { } content ? await content.ReadAsStringAsync(cancellationToken) : string.Empty;
                return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
            }
        }
    }
}
