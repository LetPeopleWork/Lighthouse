using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Every rule that depends on where a level sits asks LevelPosition, so a level added in between cannot be
    /// misplaced by a stray comparison of place numbers. The number itself is read only by the types that carry it
    /// from storage to the wire and back; any other method of the product that reads it, in any module and in any
    /// type added later, is named. The exempt set is closed and written next to the rule.
    /// </summary>
    [TestFixture]
    public class OnlyLevelPositionComparesPositionsArchUnitTest
    {
        /// <summary>
        /// The carriers of the place number, which only copy it from one carrier to the next, and the structure, which
        /// owns the order of its levels and cannot ask LevelPosition because its Domain reaches no Contracts. Never add a
        /// type that decides by the number.
        /// </summary>
        private static readonly string[] CarriersOfThePlaceNumber =
        [
            typeof(OrganisationStructure).FullName!,
            typeof(LevelPosition).FullName!,
            typeof(Level).FullName!,
            typeof(LevelView).FullName!,
            typeof(LevelRecord).FullName!,
            typeof(PlannedLevel).FullName!,
            typeof(LevelDto).FullName!,
            typeof(Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl.LevelAnswer).FullName!,
            typeof(LevelReach.UpTo).FullName!,
            typeof(OrganisationStructureStore).FullName!,
            typeof(OrganisationStructureQuery).FullName!,
            typeof(OrganisationStructureMigrationPlan).FullName!,
        ];

        private static readonly (string Owner, string Getter)[] PlaceNumbers =
        [
            (typeof(LevelPosition).FullName!, $"get_{nameof(LevelPosition.Place)}"),
            (typeof(Level).FullName!, $"get_{nameof(Level.Ordinal)}"),
            (typeof(LevelView).FullName!, $"get_{nameof(LevelView.Ordinal)}"),
            (typeof(LevelRecord).FullName!, $"get_{nameof(LevelRecord.Ordinal)}"),
            (typeof(PlannedLevel).FullName!, $"get_{nameof(PlannedLevel.Ordinal)}"),
        ];

        private static readonly OpCode[] OpCodesThatUseAMember = [OpCodes.Call, OpCodes.Callvirt, OpCodes.Ldftn, OpCodes.Ldvirtftn, OpCodes.Ldtoken];

        [Test]
        public void Only_the_carriers_of_the_place_number_read_it_so_every_comparison_of_positions_goes_through_LevelPosition()
        {
            var module = IlDependencies.ReadModule(typeof(LevelPosition).Assembly);
            Assert.That(module.Types.Select(type => type.FullName), Does.Contain(typeof(LevelPosition).FullName).And.Contain(typeof(Level).FullName),
                "the scan no longer sees LevelPosition and Level, so this check proves nothing");

            var readers = ReadersOfThePlaceNumberIn(module)
                .Where(reader => !CarriersOfThePlaceNumber.Contains(reader.Writer, StringComparer.Ordinal))
                .Select(reader => $"{reader.Writer}.{reader.Method} reads {reader.Member}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);

            InlineBaseline.AssertMatches(
                readers,
                [],
                "Ask LevelPosition where a level sits (IsLeaf, IsRightAboveTheLeaf, IsAbove, or ordering by Position) instead of reading the place number.");
        }

        // A lambda, an iterator or an async method counts for the type that wrote it.
        private static IEnumerable<(string Writer, string Method, string Member)> ReadersOfThePlaceNumberIn(ModuleDefinition module)
            => module.Types
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions
                    .Where(instruction => OpCodesThatUseAMember.Contains(instruction.OpCode) && instruction.Operand is MethodReference)
                    .Select(instruction => (MethodReference)instruction.Operand)
                    .Where(called => PlaceNumbers.Any(number => called.DeclaringType.FullName == number.Owner && called.Name == number.Getter))
                    .Select(called => (IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')), method.Name, $"{called.DeclaringType.FullName}.{called.Name}"))));

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}
