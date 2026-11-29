using ArchUnitNET.NUnit;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class BlackoutForecastShiftSeamArchUnitTest
    {
        private const string BlackoutPeriodStoreFullName = "Lighthouse.Backend.Modules.OrganisationSetup.Application.IBlackoutPeriodStore";
        private const string ForecastModelsNamespace = "Lighthouse.Backend.Models.Forecast";
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void ForecastModels_DoNotDependOnRepositories()
        {
            Classes().That().ResideInNamespace(ForecastModelsNamespace)
                .Should().NotDependOnAny(Types().That().HaveFullNameMatching(RepositoryRecognition.RepositoryContracts).Or().HaveFullName(BlackoutPeriodStoreFullName))
                .Because(
                    "ADR-058 / DC-2 (A1): the day↔date blackout translation is threaded into the forecast models as an " +
                    "IReadOnlyList<BlackoutPeriod> parameter, never a repository dependency. Forecast models must not " +
                    "acquire a repository or the blackout period store — the assembly layer fetches the global periods and passes them inward.")
                .Check(Architecture);
        }

        [Test]
        public void FeatureAndDeliveryModels_DoNotDependOnRepositories()
        {
            Classes().That().HaveFullName("Lighthouse.Backend.Models.Feature").Or().HaveFullName("Lighthouse.Backend.Models.Delivery")
                .Should().NotDependOnAny(Types().That().HaveFullNameMatching(RepositoryRecognition.RepositoryContracts).Or().HaveFullName(BlackoutPeriodStoreFullName))
                .Because(
                    "ADR-058 enforcement: Feature.GetLikelhoodForDate and Delivery.CalculateMetrics receive the blackout periods " +
                    "as a parameter (A1) and must not depend on a repository or the blackout period store (upholds the brief's Models ↛ Repositories invariant).")
                .Check(Architecture);
        }
    }
}
