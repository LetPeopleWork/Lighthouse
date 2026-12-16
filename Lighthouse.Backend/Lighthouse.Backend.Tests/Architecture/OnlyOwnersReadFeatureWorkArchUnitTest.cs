using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.FeatureWorkReaderFixtures;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The work the Teams hold for an item is read only by Work Items, Forecasting and the Teams' metrics, and by the
    /// types that declare it. Every other reader asks for an item's progress or its outlook instead, so a level above the
    /// Teams, which holds no such work, can never be read as finished. The readers outside those owners are listed next to
    /// the rule and compared in both directions, so a newcomer fails and is named, and a reader that stops reading must be
    /// deleted from the list; the list only shrinks. The comparison is driven with made-up types too, because the failure
    /// cannot be shown on the real code without breaking it.
    /// </summary>
    [TestFixture]
    public class OnlyOwnersReadFeatureWorkArchUnitTest
    {
        private const string AnyNamespace = ".*";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.FeatureWorkReaderFixtures$";

        private const string TheOwners = @"^Lighthouse\.Backend\.(Modules\.(WorkItems|Forecasting|FlowMetrics)|Models\.Metrics)(\.|$)";

        private static readonly (string Owner, string Property)[] TheWorkOfAnItem =
        [
            ("Lighthouse.Backend.Models.Feature", "FeatureWork"),
            ("Lighthouse.Backend.Models.FeatureWork", "RemainingWorkItems"),
            ("Lighthouse.Backend.Models.FeatureWork", "TotalWorkItems"),
        ];

        /// <summary>Readers outside the owners, written "Type.Member uses Owner.Property". It only shrinks: never add an entry.</summary>
        private static readonly string[] ReadersOutsideTheOwners =
        [
            "Lighthouse.Backend.API.DTO.DeliveryWithLikelihoodDto.CalculateDeliveryWork uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.API.DTO.DeliveryWithLikelihoodDto.CalculateDeliveryWork uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.API.DTO.DeliveryWithLikelihoodDto.CalculateDeliveryWork uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.API.DTO.FeatureDto..ctor uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.API.DTO.FeatureDto..ctor uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.API.DTO.FeatureDto..ctor uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.API.DTO.FeatureListRowDto..ctor uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.API.DTO.FeatureListRowDto..ctor uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.API.DTO.FeatureListRowDto..ctor uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.API.Helpers.TeamExtensions.CreateTeamDto uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Models.Forecast.ItemForecast.LeafUnitsWithoutForecast uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.Models.Forecast.ItemForecast.LikelihoodOn uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.Models.Forecast.ItemForecast.StartOf uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Modules.Promises.Application.DeliveryMetricValuesProjector.Project uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Modules.Promises.Application.DeliveryMetricValuesProjector.Project uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.Modules.Promises.Application.DeliveryMetricValuesProjector.Project uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.CalculateFeatureBreakdown uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.CalculateFeatureBreakdown uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.StillHasWork uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.StillHasWork uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.ToFeatureMetric uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.ToFeatureMetric uses Lighthouse.Backend.Models.FeatureWork.RemainingWorkItems",
            "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics.ToFeatureMetric uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository.FeaturesOfLeafUnit uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository.FeaturesWithRealWorkForTeam uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository.FeaturesWithRealWorkForTeam uses Lighthouse.Backend.Models.FeatureWork.TotalWorkItems",
            "Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository.FeaturesWithTheirWork uses Lighthouse.Backend.Models.Feature.FeatureWork",
            "Lighthouse.Backend.Services.Implementation.Repositories.FeatureRepository.FeaturesWorkedOnBy uses Lighthouse.Backend.Models.Feature.FeatureWork",
        ];

        /// <summary>The types that declare the work or map it in the model. Never add an entry.</summary>
        private static readonly string[] Declarers =
        [
            typeof(Feature).FullName!,
            typeof(FeatureWork).FullName!,
            "Lighthouse.Backend.Data.LighthouseAppContext",
        ];

        private static readonly OpCode[] OpCodesThatUseAMember = [OpCodes.Call, OpCodes.Callvirt, OpCodes.Ldftn, OpCodes.Ldvirtftn, OpCodes.Ldtoken];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(MadeUpReaderOfTheWork).Assembly));

        [Test]
        public void OnlyWorkItemsForecastingAndTheTeamsMetricsReadTheWorkOfAnItem_SoEveryoneElseAsksItsProgressOrOutlook()
        {
            Assert.That(
                ProductionModule.Value.Types.Select(type => type.FullName),
                Does.Contain(typeof(Feature).FullName).And.Contain(typeof(FeatureWork).FullName),
                "the scan no longer sees the Feature and its work, so this check proves nothing");

            AssertTheReadersAre(UsesIn(ProductionModule.Value, AnyNamespace), ReadersOutsideTheOwners);
        }

        [Test]
        public void AMadeUpReaderOutsideTheOwners_FailsAndIsNamedWhileAnOwnerIsNot()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAre(UsesIn(FixtureModule.Value, FixtureNamespace), []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpReaderOfTheWork).FullName}.{nameof(MadeUpReaderOfTheWork.RemainingOf)} uses {typeof(Feature).FullName}.FeatureWork"));
        }

        private static void AssertTheReadersAre(IEnumerable<string> found, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                found,
                listed,
                "Only Work Items, Forecasting and the Teams' metrics read the work the Teams hold for an item: ask the item's progress or its outlook instead.");

        private static List<string> UsesIn(ModuleDefinition module, string namespacePattern)
            => [.. module.Types
                .Where(type => Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions
                    .Where(instruction => OpCodesThatUseAMember.Contains(instruction.OpCode) && instruction.Operand is MethodReference)
                    .Select(instruction => (MethodReference)instruction.Operand)
                    .SelectMany(called => TheWorkOfAnItem
                        .Where(member => called.DeclaringType.FullName == member.Owner && called.Name == $"get_{member.Property}")
                        .Select(member => (Writer: Writer(type), Member: MemberOf(type, method), member.Owner, member.Property)))))
                .Where(use => !Regex.IsMatch(use.Writer, TheOwners, RegexOptions.None, TimeSpan.FromSeconds(1)) && !Declarers.Contains(use.Writer))
                .Select(use => $"{use.Writer}.{use.Member} uses {use.Owner}.{use.Property}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static string Writer(TypeDefinition type) => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'));

        // A lambda counts for the method that wrote it, so a listed entry does not move with a compiler-made name.
        private static string MemberOf(TypeDefinition type, MethodDefinition method)
        {
            var typeName = type.FullName.Replace('/', '+');
            var compilerMadeLevel = typeName[Writer(type).Length..].TrimStart('+');

            if (compilerMadeLevel.Length == 0)
            {
                return method.Name;
            }

            var open = method.Name.IndexOf('<', StringComparison.Ordinal);
            var close = method.Name.IndexOf('>', StringComparison.Ordinal);

            return open >= 0 && close > open ? method.Name[(open + 1)..close] : method.Name;
        }

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.FeatureWorkReaderFixtures
{
    internal sealed class MadeUpReaderOfTheWork
    {
        public int RemainingOf(Feature feature) => feature.FeatureWork.Sum(work => work.RemainingWorkItems);
    }
}
