using GreenDonut;
using HotChocolate.Types;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    // Read straight from the compiled code, async state machines and lambdas included, so a write hidden in a helper
    // method of the controller is found as well as one in the action itself. The list of connections is followed too,
    // from the controller and from the schema fields that all read through it.
    [TestFixture]
    public class ConnectionReadsWriteNothingArchitectureTest
    {
        private static readonly string[] Writes = ["Add", "Update", "Remove", "SignOut", "ApplyConcurrencyTokenForEdit", "SaveChanges"];

        private static readonly string[] KnownOffenders = [];

        private const string TheListIsNotFollowed =
            "WHAT: no read was followed into the list of connections. WHY: a write in there would go unseen. HOW: follow the calls into it.";

        private static readonly string?[] FollowedFromEveryRead = [typeof(ConnectionList).FullName, typeof(ConnectionLoader).FullName];

        [Test]
        public void NoFieldTheSchemaReadsReachesAWriteOfTheConnectionStore()
        {
            using var module = ModuleDefinition.ReadModule(typeof(ConnectionFields).Assembly.Location);

            var fields = module.Types.Where(AnswersAReadOfTheSchema).SelectMany(type => type.Methods.Where(method => !method.IsConstructor)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    fields.Select(field => $"{field.DeclaringType.Name}.{field.Name}"),
                    Is.SupersetOf(new[]
                    {
                        $"{nameof(ConnectionFields)}.{nameof(ConnectionFields.GetConnections)}",
                        $"{nameof(ConnectionType)}.{nameof(ConnectionType.OptionsOf)}",
                        $"{nameof(ConnectionUsageField)}.{nameof(ConnectionUsageField.GetUsedBy)}",
                        $"{nameof(ConnectionLoader)}.LoadBatchAsync",
                    }),
                    "WHAT: a method that answers for connections in the schema was not looked at. WHY: this test then says nothing about it. HOW: find every class that adds fields outside Mutation, declares a type or loads for one.");
                Assert.That(TypesReachedFrom(fields), Does.Contain(typeof(ConnectionList).FullName), TheListIsNotFollowed);
                Assert.That(
                    fields.SelectMany(field => WritesReachedFrom(field).Select(write => $"{field.DeclaringType.Name}.{field.Name} reaches IConnectionStore.{write}")).Distinct(),
                    Is.Empty,
                    "WHAT: these query fields write a connection. WHY: a read that persists changes data without an actor and races with saves. HOW: write in a mutation, and let the read only project.");
            }
        }

        [Test]
        public void NoReadActionOfTheApiReachesAWriteOfTheConnectionStore()
        {
            using var module = ModuleDefinition.ReadModule(typeof(WorkTrackingSystemConnectionController).Assembly.Location);

            var controllers = module.Types
                .SelectMany(EveryTypeWithNested)
                .Where(type => type.Namespace == typeof(WorkTrackingSystemConnectionController).Namespace && DerivesFromControllerBase(type))
                .ToList();

            Assert.That(
                controllers.Select(controller => controller.Name),
                Does.Contain(nameof(WorkTrackingSystemConnectionController)).And.Contain("PortfolioReportsController"),
                "the rule must scan every API controller, including those that reach ControllerBase through a base class of their own");

            var reads = controllers
                .SelectMany(controller => controller.Methods.Where(IsAGetAction).Select(action => (controller, action)))
                .ToList();

            Assert.That(TypesReachedFrom(reads.Select(read => read.action)), Does.Contain(typeof(ConnectionList).FullName), TheListIsNotFollowed);

            var offenders = reads
                .SelectMany(read => WritesReachedFrom(read.action).Select(write => $"{read.controller.Name}.{read.action.Name} reaches IConnectionStore.{write}"))
                .Distinct()
                .Except(KnownOffenders)
                .ToList();

            Assert.That(
                offenders,
                Is.Empty,
                "reading a connection must change no stored data: a read that persists changes data without an actor and " +
                "races with saves; keep the write at create, save or start, and let the read only project");
        }

        private static bool AnswersAReadOfTheSchema(TypeDefinition type)
            => type.BaseType?.GetElementType().FullName is { } parent && (parent == typeof(ObjectType<>).FullName || parent == typeof(BatchDataLoader<,>).FullName)
                || type.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == typeof(ExtendObjectTypeAttribute).FullName
                    && !attribute.ConstructorArguments.Any(argument => argument.Value is "Mutation"));

        private static bool DerivesFromControllerBase(TypeDefinition type)
        {
            for (var current = type.BaseType; current is not null; current = current.Resolve()?.BaseType)
            {
                if (current.FullName == typeof(ControllerBase).FullName)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAGetAction(MethodDefinition method)
            => method.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == typeof(HttpGetAttribute).FullName);

        private static IEnumerable<string> TypesReachedFrom(IEnumerable<MethodDefinition> reads)
            => reads.SelectMany(MethodsReachedFrom).Select(method => method.DeclaringType.FullName).Distinct();

        private static IEnumerable<string> WritesReachedFrom(MethodDefinition action)
            => MethodsReachedFrom(action)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Select(instruction => instruction.Operand)
                .OfType<MemberReference>()
                .Where(member => member.DeclaringType?.FullName == typeof(IConnectionStore).FullName && Writes.Contains(member.Name))
                .Select(member => member.Name);

        private static HashSet<MethodDefinition> MethodsReachedFrom(MethodDefinition action)
        {
            var seen = new HashSet<MethodDefinition>();
            var pending = new Stack<MethodDefinition>([action]);

            while (pending.TryPop(out var method))
            {
                if (!seen.Add(method) || !method.HasBody)
                {
                    continue;
                }

                foreach (var stateMachine in method.Body.Variables.Select(variable => variable.VariableType.Resolve()).Where(type => type is not null && type.Interfaces.Any(contract => contract.InterfaceType.Name == "IAsyncStateMachine") && IsFollowed(type, action)))
                {
                    stateMachine.Methods.ToList().ForEach(pending.Push);
                }

                foreach (var instruction in method.Body.Instructions)
                {
                    if (instruction.Operand is not MemberReference member || member.DeclaringType is null)
                    {
                        continue;
                    }

                    if (instruction.OpCode.OperandType == OperandType.InlineType || member.Resolve() is not MethodDefinition target || !IsFollowed(target.DeclaringType, action))
                    {
                        continue;
                    }

                    pending.Push(target);
                }
            }

            return seen;
        }

        private static bool IsFollowed(TypeDefinition type, MethodDefinition action)
        {
            var owner = type;
            while (owner.DeclaringType is not null)
            {
                owner = owner.DeclaringType;
            }

            return owner == action.DeclaringType || FollowedFromEveryRead.Contains(owner.FullName);
        }

        private static IEnumerable<TypeDefinition> EveryTypeWithNested(TypeDefinition type)
            => type.NestedTypes.SelectMany(EveryTypeWithNested).Prepend(type);
    }
}
