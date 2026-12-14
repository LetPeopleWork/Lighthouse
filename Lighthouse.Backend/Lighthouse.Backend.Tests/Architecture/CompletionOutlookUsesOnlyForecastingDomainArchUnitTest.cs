using System.Text.RegularExpressions;
using ArchUnitNET.NUnit;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class CompletionOutlookUsesOnlyForecastingDomainArchUnitTest
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        private static readonly Type[] TheOutlookAndWhatItsSignatureNames =
            [.. new[] { typeof(CompletionOutlook), typeof(ForecastRow), typeof(NoForecastReason) }
                .SelectMany(type => type.GetNestedTypes().Prepend(type))];

        // A property built from the types, not a string field: the namespace-move checks read every string field of the test
        // assembly as a rule pattern, and this pattern follows Forecasting's Contracts and Domain wherever they move.
        private static string AnythingOfTheBackendOutsideForecastingsContractsAndDomain
        {
            get
            {
                var models = typeof(Feature).Namespace!;
                var backend = models[..models.LastIndexOf('.')];
                var contracts = typeof(CompletionOutlook).Namespace!;
                var domain = typeof(ForecastSample).Namespace!;

                return $@"^(?!(?:{Regex.Escape(contracts)}|{Regex.Escape(domain)})(\.|$)){Regex.Escape(backend)}(\.|$)";
            }
        }

        // Forecasting's Contracts are held to the kernel, the base library and other Contracts, and its Domain to the kernel
        // and the base library, by their own rules; together with this one the outlook reaches nothing else, transitively.
        [Test]
        public void TheCompletionOutlook_IsDecidedFromForecastingsContractsDomainAndPlainValuesAlone()
        {
            Types().That().Are(TheOutlookAndWhatItsSignatureNames)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(AnythingOfTheBackendOutsideForecastingsContractsAndDomain))
                .Because(
                    "the outlook decides the date of items on every level, so it must not read an item, a Team or a stored " +
                    "forecast itself: its callers hand it rows and reasons, and it can be checked on plain values alone.")
                .Check(Architecture);
        }
    }
}
