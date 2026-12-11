using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Extensions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Startup;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Startup;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The settings a Team keeps for Forecasting and a Portfolio keeps for Work Items are held twice, in their own
    /// columns for the previous release and in the record of the module that owns them. Reading the column is how an
    /// answer goes stale when the record changes, so only the places that must still read both may do it. The list of
    /// those places only shrinks: a new reader reads the record.
    /// </summary>
    [TestFixture]
    public class UnitColumnsKeptInTwoPlacesArchUnitTest
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        private static IEnumerable<Type> TheUnitsThatHoldTheColumns => [typeof(Team), typeof(Portfolio)];

        private static IEnumerable<string> TheTeamColumns =>
        [
            nameof(Team.FeatureWIP), nameof(Team.UseFixedDatesForThroughput), nameof(Team.ThroughputHistory),
            nameof(Team.ThroughputHistoryStartDate), nameof(Team.ThroughputHistoryEndDate), nameof(Team.ForecastFilterRuleSetJson),
            nameof(Team.GetThroughputSettings),
        ];

        private static IEnumerable<string> ThePortfolioColumns =>
        [
            nameof(Portfolio.DefaultAmountOfWorkItemsPerFeature), nameof(Portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems),
            nameof(Portfolio.PercentileHistoryInDays), nameof(Portfolio.DefaultWorkItemPercentile),
            nameof(Portfolio.OverrideRealChildCountStates), nameof(Portfolio.InfersDefaultFeatureSize),
        ];

        /// <summary>The three stores with their fallback for a unit without a record, the records' copy methods, and the three start-up copies. The table mapping in the database context names a column without reading an answer from it and is allowed by member.</summary>
        private static IEnumerable<Type> ThePlacesThatMayReadTheColumns =>
        [
            typeof(LeafCapacityStore), typeof(DefaultSizeGuessStore), typeof(ForecastInputFingerprintStore),
            typeof(LeafCapacity), typeof(DefaultSizeGuess), typeof(ForecastFingerprint),
            typeof(LeafCapacitySeeder), typeof(DefaultSizeGuessSeeder), typeof(ForecastFingerprintSeeder),
        ];

        [Test]
        public void OnlyTheStoresTheirRecordsAndTheStartUpCopies_ReadTheSettingsColumnsAnotherModuleOwns()
        {
            var columnReads = Architecture.MethodMembers
                .Where(member => TheUnitsThatHoldTheColumns.Any(unit => member.DeclaringType.FullName == unit.FullName))
                .Where(member => IsReadOfAColumn(member, member.DeclaringType.FullName == typeof(Team).FullName ? TheTeamColumns : ThePortfolioColumns))
                .ToList();
            var places = ThePlacesThatMayReadTheColumns.Select(place => place.FullName!).ToList();

            var readers = Architecture.Classes
                .Where(candidate => !IsOneOf(candidate, TheUnitsThatHoldTheColumns.Select(unit => unit.FullName!)))
                .Where(candidate => !IsOneOf(candidate, places))
                .SelectMany(candidate => candidate.Members.Where(member => !IsTheTableMapping(candidate, member)).SelectMany(member => member.GetMethodCallDependencies()
                    .Where(call => columnReads.Contains(call.TargetMember))
                    .Select(call => $"{candidate.FullName} reads {call.TargetMember.DeclaringType.Name}.{call.TargetMember.Name}")))
                .Distinct()
                .Order()
                .ToList();

            Assert.That(readers, Is.Empty,
                $"These places read a column that another module holds the record of: {Environment.NewLine}{string.Join(Environment.NewLine, readers)}{Environment.NewLine}" +
                "A Team's Feature WIP, throughput window and forecast filter belong to Forecasting, and a Portfolio's default size and whether it is guessed belong to Work Items. " +
                "Read them from the record: ILeafCapacityStore for a Team, IDefaultSizeGuessStore for a Portfolio. Only the three stores, the records' copy methods and the three start-up copies read the columns, and that list only shrinks.");
        }

        [Test]
        public void TheColumnReadsTheRuleWatchesAreFoundInTheStoresThemselves()
        {
            var reads = Architecture.MethodMembers
                .Where(member => member.DeclaringType.FullName == typeof(Team).FullName)
                .Where(member => IsReadOfAColumn(member, TheTeamColumns))
                .ToList();
            var storeReadsTheColumns = Architecture.Classes
                .Where(candidate => candidate.FullName == typeof(LeafCapacity).FullName)
                .SelectMany(candidate => candidate.Members.SelectMany(member => member.GetMethodCallDependencies()))
                .Any(call => reads.Contains(call.TargetMember));

            Assert.That(storeReadsTheColumns, Is.True,
                "The rule that keeps the column reads in the stores finds no read of a Team column in the Team's forecasting record, where the copy of the columns sits, so it would pass for any code. Name the members the rule watches as they are called in the model.");
        }

        private static bool IsReadOfAColumn(MethodMember member, IEnumerable<string> columns)
            => columns.Any(column => member.Name.StartsWith($"get_{column}(", StringComparison.Ordinal) || member.Name.StartsWith($"{column}(", StringComparison.Ordinal));

        private static bool IsTheTableMapping(Class candidate, IMember member)
            => IsOneOf(candidate, [typeof(LighthouseAppContext).FullName!]) && member.Name.Contains("OnModelCreating", StringComparison.Ordinal);

        private static bool IsOneOf(Class candidate, IEnumerable<string> fullNames)
            => fullNames.Any(fullName => candidate.FullName == fullName || candidate.FullName.StartsWith(fullName + "+", StringComparison.Ordinal));
    }
}
