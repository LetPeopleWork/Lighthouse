using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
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

        private static readonly string[] OnlyLaunch = ["Launch"];

        private static readonly DateTime ADateSomebodyPicked = new(2099, 9, 30, 0, 0, 0, DateTimeKind.Utc);

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                var licence = new Mock<ILicenseService>();
                licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => licence.Object);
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

        private async Task<int> AUnit()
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
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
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
