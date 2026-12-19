using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts.Deliveries
{
    /// <summary>
    /// What a caller is told on the wire about the Deliveries of a unit: the same routes under both version prefixes,
    /// and who may make or change one. What a Delivery holds is asserted at the port.
    /// </summary>
    public class DeliveriesWireContractTest : WireContractTest
    {
        private static readonly int[] NoFeatures = [];

        private static readonly string[] OnlyTheJiraRelease = ["jira-release"];

        private static readonly string[] OnlyLaunch = ["Launch"];

        private static readonly DateTime ADateSomebodyPicked = new(2099, 9, 30, 0, 0, 0, DateTimeKind.Utc);

        private static readonly WorkTrackingSystems[] SystemsThatOfferNoDeliverySources =
        [
            WorkTrackingSystems.AzureDevOps,
            WorkTrackingSystems.Linear,
            WorkTrackingSystems.ServiceNow,
            WorkTrackingSystems.Csv,
        ];

        private bool premium = true;

        [SetUp]
        public void StartWithAPremiumLicence() => premium = true;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                var licence = new Mock<ILicenseService>();
                licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => licence.Object);

                // Only Jira is swapped, so the other trackers answer with their production connectors.
                var jira = new Mock<IJiraWorkTrackingConnector>();
                var releases = jira.As<IDeliverySourceProvider>();
                releases.Setup(provider => provider.AvailableSources(It.IsAny<WorkTrackingSystemConnection>()))
                    .Returns([new DeliverySourceDescriptor("jira-release", "Jira Release")]);
                releases.Setup(provider => provider.GetOptions(It.IsAny<WorkTrackingSystemConnection>(), "jira-release"))
                    .ReturnsAsync([]);
                releases.Setup(provider => provider.ResolveMany(It.IsAny<WorkTrackingSystemConnection>(), "jira-release", It.IsAny<IReadOnlyList<string>>(), It.IsAny<DeliverySourceSweepPurpose>()))
                    .ReturnsAsync((WorkTrackingSystemConnection _, string _, IReadOnlyList<string> references, DeliverySourceSweepPurpose _) =>
                        (IReadOnlyDictionary<string, DeliverySourceResolution>)references.ToDictionary(
                            reference => reference,
                            reference => (DeliverySourceResolution)new DeliverySourceResolution.Resolved(new DeliverySourceSnapshot("Release 3.0", ADateSomebodyPicked, []))));
                services.RemoveAll<IJiraWorkTrackingConnector>();
                services.AddScoped(_ => jira.Object);
            }));

        [TestCase("api/v1")]
        [TestCase("api/latest")]
        public async Task A_writer_of_the_unit_makes_a_Delivery_and_a_reader_of_it_is_forbidden_to_make_or_change_one(string prefix)
        {
            var unit = await AUnit();
            var request = new { name = "Launch", date = ADateSomebodyPicked, featureIds = NoFeatures, selectionMode = "Manual" };

            using var refusedCreate = await Client.AsPortfolioViewer(unit).PostAsJsonAsync($"/{prefix}/deliveries/portfolio/{unit}", request);
            using var created = await Client.AsPortfolioAdmin(unit).PostAsJsonAsync($"/{prefix}/deliveries/portfolio/{unit}", request);
            var deliveryId = await TheOnlyDeliveryOf(prefix, unit);
            using var refusedUpdate = await Client.AsPortfolioViewer(unit).PutAsJsonAsync($"/{prefix}/deliveries/{deliveryId}", request with { name = "Renamed" });
            var afterTheRefusals = await TheNamesOf(prefix, unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusedCreate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's create was answered {(int)refusedCreate.StatusCode}. WHY: making a Delivery takes write access on the unit. HOW: guard the POST with write access on the unit named in the route.");
                Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the writer's create was answered {(int)created.StatusCode}. WHY: a writer of the unit makes its Deliveries under both prefixes. HOW: answer 200.");
                Assert.That(refusedUpdate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's edit was answered {(int)refusedUpdate.StatusCode}. WHY: changing a Delivery takes write access on its unit. HOW: check write access on the Delivery's unit.");
                Assert.That(afterTheRefusals, Is.EqualTo(OnlyLaunch), "WHAT: a refused request left a Delivery behind or changed one. WHY: a refused request changes nothing. HOW: refuse before writing.");
            }
        }

        [TestCase("api/v1")]
        [TestCase("api/latest")]
        public async Task A_writer_of_the_unit_reads_its_delivery_sources_picker_and_preview_under_both_prefixes(string prefix)
        {
            var unit = await AUnit();

            using var sources = await Client.AsPortfolioAdmin(unit).GetAsync($"/{prefix}/portfolios/{unit}/delivery-sources");
            using var options = await Client.AsPortfolioAdmin(unit).GetAsync($"/{prefix}/portfolios/{unit}/delivery-sources/jira-release/options");
            using var preview = await Client.AsPortfolioAdmin(unit).PostAsJsonAsync($"/{prefix}/portfolios/{unit}/delivery-sources/jira-release/preview", new { sourceReference = "10007" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sources.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the sources were answered {(int)sources.StatusCode} under {prefix}. WHY: a writer lists the sources of the unit's connection. HOW: serve the route under both prefixes.");
                Assert.That(JsonElement.Parse(await sources.Content.ReadAsStringAsync()).EnumerateArray().Select(source => source.GetProperty("key").GetString()), Is.EqualTo(OnlyTheJiraRelease));
                Assert.That(options.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the picker was answered {(int)options.StatusCode} under {prefix}. WHY: a Premium writer opens the picker. HOW: serve the route under both prefixes.");
                Assert.That(preview.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the preview was answered {(int)preview.StatusCode} under {prefix}. WHY: a Premium writer previews a Release. HOW: serve the route under both prefixes.");
            }
        }

        [TestCaseSource(nameof(SystemsThatOfferNoDeliverySources))]
        public async Task A_unit_on_a_tracker_that_cannot_read_delivery_objects_is_offered_an_empty_list(WorkTrackingSystems system)
        {
            var unit = await AUnit(system);

            using var sources = await Client.AsPortfolioAdmin(unit).GetAsync($"/api/latest/portfolios/{unit}/delivery-sources");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sources.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the sources of a {system} unit were answered {(int)sources.StatusCode}. WHY: no production connector but Jira reads delivery objects, and its absence is answered with an empty list. HOW: answer an empty list when the connector offers no source port.");
                Assert.That(JsonElement.Parse(await sources.Content.ReadAsStringAsync()).GetArrayLength(), Is.Zero);
            }
        }

        [Test]
        public async Task A_reader_may_see_which_sources_exist_but_not_what_binding_one_would_mean()
        {
            var unit = await AUnit();

            using var sources = await Client.AsPortfolioViewer(unit).GetAsync($"/api/latest/portfolios/{unit}/delivery-sources");
            using var options = await Client.AsPortfolioViewer(unit).GetAsync($"/api/latest/portfolios/{unit}/delivery-sources/jira-release/options");
            using var preview = await Client.AsPortfolioViewer(unit).PostAsJsonAsync($"/api/latest/portfolios/{unit}/delivery-sources/jira-release/preview", new { sourceReference = "10007" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sources.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: a reader's source list was answered {(int)sources.StatusCode}. WHY: listing needs read access only. HOW: guard the list with read access.");
                Assert.That(options.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's picker was answered {(int)options.StatusCode}. WHY: the picker sweeps the connection and needs write access. HOW: guard it with write access on the unit.");
                Assert.That(preview.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's preview was answered {(int)preview.StatusCode}. WHY: previewing a binding needs write access. HOW: guard it with write access on the unit.");
            }
        }

        [Test]
        public async Task An_instance_without_premium_still_lists_the_sources_and_is_refused_the_picker_and_the_preview()
        {
            var unit = await AUnit();
            premium = false;

            using var sources = await Client.AsPortfolioAdmin(unit).GetAsync($"/api/latest/portfolios/{unit}/delivery-sources");
            using var options = await Client.AsPortfolioAdmin(unit).GetAsync($"/api/latest/portfolios/{unit}/delivery-sources/jira-release/options");
            using var preview = await Client.AsPortfolioAdmin(unit).PostAsJsonAsync($"/api/latest/portfolios/{unit}/delivery-sources/jira-release/preview", new { sourceReference = "10007" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sources.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the source list without Premium was answered {(int)sources.StatusCode}. WHY: the tab renders its own locked state, so listing is not gated. HOW: leave the list without the licence guard.");
                Assert.That(options.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: the picker without Premium was answered {(int)options.StatusCode}. WHY: following a Release is Premium. HOW: guard it with the Premium licence.");
                Assert.That(preview.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: the preview without Premium was answered {(int)preview.StatusCode}. WHY: following a Release is Premium. HOW: guard it with the Premium licence.");
            }
        }

        private async Task<int> AUnit(WorkTrackingSystems system = WorkTrackingSystems.Jira)
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = new Portfolio
            {
                Name = "Apollo",
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = system },
                DataRetrievalValue = "project = APOLLO",
            };
            context.Portfolios.Add(unit);
            await context.SaveChangesAsync();
            return unit.Id;
        }

        private async Task<JsonElement> TheActiveDeliveries(string prefix, int unit)
        {
            using var read = await Client.AsPortfolioAdmin(unit).GetAsync($"/{prefix}/deliveries/portfolio/{unit}");
            Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the Deliveries of the unit were answered {(int)read.StatusCode} under {prefix}. WHY: a writer reads what they made. HOW: answer 200.");
            return JsonElement.Parse(await read.Content.ReadAsStringAsync()).GetProperty("active").Clone();
        }

        private async Task<int> TheOnlyDeliveryOf(string prefix, int unit) => (await TheActiveDeliveries(prefix, unit)).EnumerateArray().Single().GetProperty("id").GetInt32();

        private async Task<List<string?>> TheNamesOf(string prefix, int unit)
            => (await TheActiveDeliveries(prefix, unit)).EnumerateArray().Select(delivery => delivery.GetProperty("name").GetString()).ToList();
    }
}
