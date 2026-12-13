using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// An item above the leaf units has one holder only while every change of the holder is one conditional update. A
    /// second writer, or a whole-Feature save that sets it, could give an item two holders in turn without either refresh
    /// noticing. So the holder has no setter, and the holder store is the only code that updates it.
    /// </summary>
    [TestFixture]
    public class OnlyTheHolderStoreWritesTheHolderArchUnitTest
    {
        [Test]
        public void The_holder_of_an_item_has_no_setter()
        {
            var holder = typeof(Feature).GetProperty(nameof(Feature.HolderUnitId), BindingFlags.Instance | BindingFlags.Public)!;

            Assert.That(holder.GetSetMethod(nonPublic: true), Is.Null,
                "Feature.HolderUnitId has a setter, so any code holding a Feature can change who holds it and a save writes that over "
                + "the conditional update. Keep it get-only and change the holder through ItemHolderStore.");
        }

        [Test]
        public void Only_the_holder_store_updates_the_holder_of_an_item()
        {
            var module = IlDependencies.ReadModule(typeof(Feature).Assembly);
            var writers = module.Types
                .SelectMany(EveryTypeWithin)
                .Where(type => type.Methods.Any(UpdatesTheHolder))
                .Select(OutermostName)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(writers, Is.EqualTo(new[] { typeof(ItemHolderStore).FullName }),
                $"These types update the holder of an item: [{string.Join(", ", writers)}]. Only ItemHolderStore may: it is the one "
                + "writer of an item's holder, and each of its updates is conditional, so two upper units never both hold an item. "
                + "Move the update into ItemHolderStore, or say there why it may touch the Features table.");
        }

        // A column update names its column in an expression tree, which the compiler writes as a token of the getter.
        private static bool UpdatesTheHolder(MethodDefinition method)
            => method.HasBody
                && method.Body.Instructions.Any(instruction =>
                    instruction.OpCode.FlowControl == FlowControl.Call
                    && instruction.Operand is MethodReference called
                    && called.Name == "SetProperty"
                    && called.DeclaringType is GenericInstanceType setters
                    && setters.GenericArguments.Any(argument => argument.FullName == typeof(Feature).FullName))
                && method.Body.Instructions.Any(instruction =>
                    instruction.OpCode == OpCodes.Ldtoken
                    && instruction.Operand is MethodReference getter
                    && getter.Name == $"get_{nameof(Feature.HolderUnitId)}"
                    && getter.DeclaringType.FullName == typeof(Feature).FullName);

        private static IEnumerable<TypeDefinition> EveryTypeWithin(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(EveryTypeWithin)];

        private static string OutermostName(TypeDefinition type)
        {
            while (type.DeclaringType is { } outer)
            {
                type = outer;
            }

            return type.FullName;
        }
    }
}
