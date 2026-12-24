using Lighthouse.Backend.Platform.Seeding;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The start-up runs the seeders one after the other, in the order the start-up code registers them, so that
    /// order is behaviour: a seeder may read what an earlier one has written. Moving a registration, or gathering
    /// several into one extension method, can change the order while every seeder's own test stays green. The
    /// expected order is written out by hand on purpose: a list computed from the registrations would follow any
    /// reordering and could never fail. It holds class names without namespaces, so moving a seeder keeps it valid.
    /// </summary>
    [TestFixture]
    public class StartUpSeederOrderPinTest
    {
        private static readonly string[] SeederOrder =
        [
            "AppSettingSeeder",
            "InstallTimestampSeeder",
            "OptionalFeatureSeeder",
            "TerminologySeeder",
            "OrganisationStructureMigrator",
            "LevelFreshnessSeeder",
            "LevelDefaultsSeeder",
            "RefreshLogSeeder",
            "ApiKeyOwnerReconciliationSeeder",
            "ForecastInputsForgottenAtStartSeeder",
            "CategoryListNormalisationSeeder",
            "EveryoneSignedInSeeder",
            "PredefinedAdditionalFieldsSeeder",
        ];

        [Test]
        public void Seeders_AreHandedOutAtStartUpInTheOrderWrittenOutHere()
        {
            var handedOut = StartUpDomainEventHandlers.TheStartUpRegistrations()
                .Where(registration => registration.ServiceType == typeof(ISeeder))
                .Select(registration => registration.ImplementationType?.Name ?? "a seeder registered through a factory")
                .ToList();

            Assert.That(handedOut, Is.EqualTo(SeederOrder),
                "The seeders no longer come in the order written out here, or one was added or lost. " +
                "The start-up runs them in this order, and a later one reads what an earlier one wrote: the levels, for example, are made from the terminology. " +
                "Put the registrations back in their old order, or, if the new order is intended, change the list in this test in the same commit and say why.");
        }
    }
}
