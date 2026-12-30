using HotChocolate.Types;
using Lighthouse.Backend.API;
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
    // from the controller and from the schema field that both read through it.
    [TestFixture]
    public class ConnectionReadsWriteNothingArchitectureTest
    {
        private static readonly string[] Writes = ["Add", "Update", "Remove", "SignOut", "ApplyConcurrencyTokenForEdit", "SaveChanges"];

        private static readonly string[] KnownOffenders = [];

        private static readonly string?[] FollowedFromEveryRead = [typeof(ConnectionList).FullName, typeof(ConnectionLoader).FullName];

        [Test]
        public void NoQueryFieldOfTheSchemaReachesAWriteOfTheConnectionStore()
        {
            using var module = ModuleDefinition.ReadModule(typeof(ConnectionFields).Assembly.Location);

            var fields = module.Types.Where(AddsToTheQuery).SelectMany(type => type.Methods.Where(method => method is { IsPublic: true, IsConstructor: false })).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    fields.Select(field => $"{field.DeclaringType.Name}.{field.Name}"),
                    Does.Contain($"{nameof(ConnectionFields)}.{nameof(ConnectionFields.GetConnections)}"),
                    "WHAT: the field that lists the connections was not looked at. WHY: this test then says nothing about it. HOW: find every class that adds fields to Query.");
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

            var offenders = controllers
                .SelectMany(controller => controller.Methods.Where(IsAGetAction).Select(action => (controller, action)))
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

        private static bool AddsToTheQuery(TypeDefinition type)
            => type.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == typeof(ExtendObjectTypeAttribute).FullName
                && attribute.ConstructorArguments.Any(argument => argument.Value is "Query"));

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

        private static IEnumerable<string> WritesReachedFrom(MethodDefinition action)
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

                    if (member.DeclaringType.FullName == typeof(IConnectionStore).FullName && Writes.Contains(member.Name))
                    {
                        yield return member.Name;
                    }

                    if (instruction.OpCode.OperandType == OperandType.InlineType || member.Resolve() is not MethodDefinition target || !IsFollowed(target.DeclaringType, action))
                    {
                        continue;
                    }

                    pending.Push(target);
                }
            }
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
