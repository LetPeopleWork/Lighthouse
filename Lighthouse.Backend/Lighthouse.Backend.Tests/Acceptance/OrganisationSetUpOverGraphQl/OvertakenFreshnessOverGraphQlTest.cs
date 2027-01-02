using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>A change of data freshness that another save of the levels gets in front of.</summary>
    [TestFixture]
    public class OvertakenFreshnessOverGraphQlTest : GraphQlAtThePortTest
    {
        private readonly AnotherSaveOfTheLevels anotherSave = new();

        [Test]
        public async Task A_freshness_that_another_save_overtakes_is_refused_as_changed_meanwhile()
        {
            await GivenTheOrganisationIsSetUp();
            var before = await Freshness();
            anotherSave.ComesFirst = true;

            var answer = await WhenAsked(Alex, "mutation M { setDataFreshness(level: 1, maxAgeMinutes: 30) { refusal { reason message } } }");

            var refusal = JsonNode.Parse(answer)?["data"]?["setDataFreshness"]?["refusal"];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(anotherSave.CameFirst, Is.True, "Setting up the scenario: the other save did not get in before the freshness was saved.");
                Assert.That($"{refusal?["reason"]}: {refusal?["message"]}", Is.EqualTo("CHANGED_MEANWHILE: Someone changed the levels meanwhile. Load them again and retry."), $"WHAT: an overtaken save is not refused as changed meanwhile. WHY: it must not show as an unexpected error. HOW: answer the overtaken save. {answer}");
                Assert.That(await Freshness(), Is.EqualTo(before), "WHAT: an overtaken save stored something. WHY: a refusal stores nothing.");
            }
        }

        private async Task GivenTheOrganisationIsSetUp()
        {
            await GivenAccessRulesAreOn(services =>
            {
                services.AddOrganisationSetup();
                services.AddOptionalFeatureAndTerminologySeeding();
                services.AddOrganisationStructure();
                services.AddWorkItems();
                services.AddSingleton(Mock.Of<IUnitRefresh>());
                services.AddSingleton(Mock.Of<ILicenseService>());
                services.AddScoped<IOrganisationStructureStore>(provider => anotherSave.Beating(provider.GetRequiredService<LighthouseAppContext>()));
            });

            using var scope = TheHarness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task<string[]> Freshness()
        {
            using var scope = TheHarness.NewScope();
            var levels = await scope.ServiceProvider.GetRequiredService<ILevelFreshnessSettings>().All(CancellationToken.None);
            return [.. levels.Select(level => $"{level.Key.ToNumber()}: {level.Value}").Order()];
        }

        private sealed class AnotherSaveOfTheLevels
        {
            public bool ComesFirst { get; set; }

            public bool CameFirst { get; private set; }

            public IOrganisationStructureStore Beating(LighthouseAppContext context) => new Store(this, context);

            private sealed class Store(AnotherSaveOfTheLevels other, LighthouseAppContext context) : IOrganisationStructureStore
            {
                private readonly OrganisationStructureStore real = new(context);

                public Task<OrganisationStructure?> Load(CancellationToken cancellationToken) => real.Load(cancellationToken);

                public Task<StructureForChange?> LoadForChange(CancellationToken cancellationToken) => real.LoadForChange(cancellationToken);

                public Task<bool> SaveIfUnchanged(StructureForChange change, CancellationToken cancellationToken) => real.SaveIfUnchanged(change, cancellationToken);

                public async Task Save(OrganisationStructure structure, CancellationToken cancellationToken)
                {
                    if (other.ComesFirst)
                    {
                        // The save under test keeps the row as it was read here, and the other save writes after that.
                        await context.OrganisationStructures.Include(record => record.Levels).SingleAsync(cancellationToken);
                        other.CameFirst = await context.OrganisationStructures
                            .ExecuteUpdateAsync(record => record.SetProperty(stored => stored.ConcurrencyToken, Guid.NewGuid()), cancellationToken) == 1;
                    }

                    await real.Save(structure, cancellationToken);
                }
            }
        }
    }
}
