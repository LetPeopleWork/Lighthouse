using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Models.UsageData;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UsageData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Integration.UsageData
{
    /// <summary>
    /// What Reports add to the usage data a consenting browser hands in. A report being created, opened or exported
    /// as a PDF each travel as one event carrying which type of report it was, from a closed list, and nothing
    /// else - not its name, its owner, its dates or its numbers. Only a Then and Now report being created also says
    /// which sections it shows. A report being deleted travels as its name alone. Opening the Reports tab is the existing tab opening, naming one more tab of a Team or a
    /// Portfolio.
    ///
    /// Written as what a browser posts and what reaches the collector, naming everything as text, because that
    /// is how it travels. Whether a browser that did not agree sends anything is the pipe's promise and is
    /// pinned once for every event by the fixtures beside this one.
    ///
    /// No web host runs: the message goes through the controller, the queue and the way out as they are, and only the
    /// collector at the far end is a stand-in.
    /// </summary>
    [TestFixture]
    [Category("epic-5733-opt-in-usage-data")]
    [Category("epic-5878-baseline")]
    public class ReportUsageEventsTests
    {
        private const string ReportCreated = "ReportCreated";

        private const string ReportOpened = "ReportOpened";

        private const string ReportDeleted = "ReportDeleted";

        private const string ReportPdfExportStarted = "ReportPdfExportStarted";

        private const string ThenAndNow = "ThenAndNow";

        private const string Metrics = "Metrics";

        private const string TabOpened = "TeamTabOpened";

        private const string TemplateOnTheWire = "report_template";

        private const string SectionsOnTheWire = "report_sections";

        private const string TheLastEventNamedBeforeReports = "TeamRefinementDayVerdictShown";

        private const string TeamReportsTab = "TeamDetail_Reports";

        private const string PortfolioReportsTab = "PortfolioDetail_Reports";

        private const string PortfolioTabOpened = "PortfolioTabOpened";

        private const string UsageDataPage = "docs/settings/usagedata.md";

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

        private static readonly string[] EverythingThePageSaysTravelsWithACreatedReport = [.. EverythingThePageSaysTravels, TemplateOnTheWire, SectionsOnTheWire];

        private static readonly JsonSerializerOptions AsTheApplicationReadsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        private static readonly string[] CycleTimeAndArrivals = ["CycleTime", "Arrivals"];

        // Which event may carry which part is proven on the declaration itself; this is the one that carries the most.
        [Test]
        public async Task A_report_created_travels_with_its_type_and_its_sections_and_nothing_else()
        {
            var messages = EveryMessageIn(await WhatTheCollectorReceivesFor(AnEvent(ReportCreated, $",\"reportTemplate\":\"{ThenAndNow}\",\"reportSections\":[\"Arrivals\",\"CycleTime\"]")));
            Assert.That(messages, Has.Count.EqualTo(1));

            var properties = messages[0].GetProperty("properties");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(messages[0].GetProperty("event").GetString(), Is.EqualTo(ReportCreated));
                Assert.That(PropertyNames(properties), Is.EquivalentTo(EverythingThePageSaysTravelsWithACreatedReport),
                    "nothing about the report, its owner, its windows, its numbers or the order of its sections may travel with the event");
                Assert.That(properties.GetProperty(TemplateOnTheWire).GetString(), Is.EqualTo(ThenAndNow));
                Assert.That(properties.GetProperty(SectionsOnTheWire).EnumerateArray().Select(section => section.GetString()), Is.EqualTo(CycleTimeAndArrivals));
            }
        }

        [TestCase(ReportCreated)]
        [TestCase(ReportOpened)]
        [TestCase(ReportPdfExportStarted)]
        public async Task A_metrics_report_travels_with_its_type_and_says_nothing_about_its_charts(string name)
        {
            var messages = EveryMessageIn(await WhatTheCollectorReceivesFor(AnEvent(name, $",\"reportTemplate\":\"{Metrics}\"")));
            Assert.That(messages, Has.Count.EqualTo(1));

            var properties = messages[0].GetProperty("properties");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(messages[0].GetProperty("event").GetString(), Is.EqualTo(name));
                Assert.That(PropertyNames(properties), Is.EquivalentTo([.. EverythingThePageSaysTravels, TemplateOnTheWire]));
                Assert.That(properties.GetProperty(TemplateOnTheWire).GetString(), Is.EqualTo(Metrics));
            }
        }

        [TestCase(TabOpened, TeamReportsTab, "/teams/:id/reports")]
        [TestCase(PortfolioTabOpened, PortfolioReportsTab, "/portfolios/:id/reports")]
        public async Task Opening_the_Reports_tab_travels_as_a_tab_opening_naming_that_tab(string name, string tab, string publishedAddress)
        {
            var sent = await WhatTheCollectorReceivesFor(AnEvent(name, $",\"route\":\"{tab}\""));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sent, Does.Contain(name));
                Assert.That(sent, Does.Contain(publishedAddress));
            }
        }

        /// <summary>
        /// The name is the contract and the number is whatever is next when the slice lands, so this pins the
        /// order the names were appended in rather than their numbers.
        /// </summary>
        [TestCase(ReportCreated, TheLastEventNamedBeforeReports)]
        [TestCase(ReportOpened, ReportCreated)]
        [TestCase(ReportDeleted, ReportOpened)]
        public void The_report_events_are_appended_to_the_list_of_names_never_inserted(string name, string namedBefore)
            => ThenIsAppendedAfter("UsageDataEventName", name, namedBefore);

        [Test]
        public void The_report_types_are_appended_to_a_list_of_their_own()
        {
            var vocabulary = typeof(Backend.Program).Assembly.GetTypes()
                .FirstOrDefault(type => type.IsEnum && type.Name.Equals("UsageDataReportTemplate", StringComparison.Ordinal));

            var names = vocabulary is null ? [] : Enum.GetNames(vocabulary);

            Assert.That(names, Is.EqualTo(TheTypesInTheOrderTheyWereAppended), "the list of report types usage data may name");
        }

        // Data leaving that the page does not describe is data nobody was told about. Each row is found by what
        // its first column says, and must name what travels with it.
        [TestCase("A report was created", "`ThenAndNow`, for *Then & Now*, or `Metrics`, for *Metrics*")]
        [TestCase("A report was opened", "`ThenAndNow`, for *Then & Now*, or `Metrics`, for *Metrics*")]
        [TestCase("Which type of report", "| `ThenAndNow`, `Metrics` |")]
        [TestCase("A Team tab was opened", "seven Team tabs")]
        [TestCase("A Portfolio tab was opened", "six Portfolio tabs")]
        [TestCase("A report was deleted", "| Nothing")]
        public void The_usage_data_page_has_a_row_for_what_Reports_send(string rowSays, string rowNames)
        {
            var rows = TheUsageDataPage().Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.StartsWith($"| {rowSays} |", StringComparison.Ordinal))
                .ToList();

            Assert.That(rows, Has.Count.EqualTo(1), $"the page has one row starting \"{rowSays}\"");
            Assert.That(rows, Has.All.Contains(rowNames));
        }

        [TestCase("/teams/:id/reports")]
        [TestCase("/portfolios/:id/reports")]
        public void The_usage_data_page_lists_the_Reports_address_among_those_it_publishes(string address)
        {
            Assert.That(TheUsageDataPage(), Does.Contain($"`{address}`"));
        }

        // --- Steps ---

        private static readonly string[] TheTypesInTheOrderTheyWereAppended = [ThenAndNow, Metrics];

        /// <summary>What a browser that agreed posts, read as the application reads it, taken in, and sent on. The text is what the collector was posted.</summary>
        private static async Task<string> WhatTheCollectorReceivesFor(string posted)
        {
            var permit = new UsageDataEmitPermit("a-pseudonym-this-browser-is-counted-under");
            var gate = new Mock<IUsageDataGate>();
            gate.Setup(agreeing => agreeing.RequestPermitAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(permit);
            var queue = new UsageDataEventQueue(NullLogger<UsageDataEventQueue>.Instance);

            var answer = await new UsageDataController(Mock.Of<IUsageDataConsentService>(), gate.Object, queue)
                .HandInEvents(JsonSerializer.Deserialize<UsageDataEventBatchDto>(posted, AsTheApplicationReadsIt)!, "a-token", CancellationToken.None);

            var kept = queue.TryTakeNext(out var waiting);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NoContentResult>(), $"{posted} was refused");
                Assert.That(kept, Is.True, $"{posted} was accepted and not kept");
            }

            using var collector = new TheCollector();
            await TheWayOutTo(collector).PublishAsync(permit, waiting!, CancellationToken.None);
            return collector.Received;
        }

        private static PostHogUsageDataPublisher TheWayOutTo(TheCollector collector)
        {
            var clients = new Mock<IHttpClientFactory>();
            clients.Setup(factory => factory.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(collector, disposeHandler: false));
            var instance = new Mock<IUsageDataInstanceProperties>();
            instance.Setup(properties => properties.Describe()).Returns(new UsageDataInstanceFacts("v26.9.13", UsageDataDeploymentMode.Docker, "Community", AuthenticationEnabled: false, IsPublishedRelease: true));
            var configuration = new Mock<IOptionsMonitor<UsageDataConfiguration>>();
            configuration.Setup(options => options.CurrentValue).Returns(new UsageDataConfiguration { CollectorBaseUrl = "https://collector.usage-data-tests.invalid/", ProjectApiKey = "a-key" });

            return new PostHogUsageDataPublisher(
                clients.Object,
                configuration.Object,
                instance.Object,
                Mock.Of<ILighthouseClock>(clock => clock.Now == new DateTimeOffset(2026, 10, 2, 7, 0, 0, TimeSpan.Zero)),
                NullLogger<PostHogUsageDataPublisher>.Instance);
        }

        private static string AnEvent(string name, string parts)
            => $"{{\"events\":[{{\"name\":\"{name}\"{parts},\"offsetMs\":0,\"sequence\":0}}]}}";

        private static void ThenIsAppendedAfter(string list, string name, string namedBefore)
        {
            var vocabulary = typeof(Backend.Program).Assembly.GetTypes()
                .First(type => type.IsEnum && type.Name.Equals(list, StringComparison.Ordinal));
            var names = Enum.GetNames(vocabulary);
            var bothNamed = names.Contains(name) && names.Contains(namedBefore);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(names, Does.Contain(name), $"{name} is not on the list {list}");
                Assert.That(
                    bothNamed ? (int)Enum.Parse(vocabulary, name) - (int)Enum.Parse(vocabulary, namedBefore) : 0,
                    Is.GreaterThan(0),
                    $"{name} must come after {namedBefore}");
            }
        }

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

        private static string TheUsageDataPage()
            => File.ReadAllText(Path.Combine(RepositoryRoot(), UsageDataPage.Replace('/', Path.DirectorySeparatorChar)));

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Lighthouse.sln could not be found to anchor the docs read.");
            return Directory.GetParent(directory!.FullName)!.FullName;
        }

        /// <summary>Answers in place of the network and keeps what it was posted.</summary>
        private sealed class TheCollector : HttpMessageHandler
        {
            public string Received { get; private set; } = string.Empty;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Received = request.Content is { } content ? await content.ReadAsStringAsync(cancellationToken) : string.Empty;
                return new HttpResponseMessage(HttpStatusCode.OK);
            }
        }
    }
}
