using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Lighthouse.Backend.Modules.WorkItems.Domain;

namespace Lighthouse.Backend.Tests.Architecture
{
    // Read straight from the compiled code rather than through the architecture loader: a Release build moves an
    // async method's body into a nested helper type, and the loader does not see what that helper uses.
    [TestFixture]
    public class ConnectionSaveArchitectureTest
    {
        private static readonly Type[] LeftToTheConnectionSave = [typeof(IDomainEventDispatcher), typeof(FetchFingerprint)];

        [TestCase("Lighthouse.Backend.API.WorkTrackingSystemConnectionController")]
        [TestCase("Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.ConnectionChanges")]
        public void WhatEditsAConnection_LeavesWhoToUpdateAfterASaveToTheConnectionSave(string name)
        {
            using var module = ModuleDefinition.ReadModule(typeof(WorkTrackingSystemConnectionController).Assembly.Location);
            var controller = module.GetType(name);
            Assert.That(controller, Is.Not.Null, $"{name} does not exist, so nothing is checked");
            var forbidden = LeftToTheConnectionSave.Select(type => type.FullName!).ToHashSet(StringComparer.Ordinal);

            var used = TheTypeAndEveryTypeNestedInIt(controller)
                .SelectMany(EveryTypeItNames)
                .Where(forbidden.Contains)
                .Distinct()
                .ToList();

            Assert.That(
                used,
                Is.Empty,
                "which Teams and Portfolios a connection save sets updating is decided in one place, the connection " +
                "save; a controller that compared fetch shapes or published events itself would be a second place " +
                "for that decision to drift");
        }

        [TestCase("Lighthouse.Backend.API.ConnectionWriteBackMappingsController")]
        [TestCase("Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.WriteBackMappingsAdministrationService")]
        public void SavingOneLevelsWriteBack_LeavesStoringAndWhoToUpdateToTheConnectionSave(string name)
        {
            using var module = ModuleDefinition.ReadModule(typeof(WorkTrackingSystemConnectionController).Assembly.Location);
            var type = module.GetType(name);
            Assert.That(type, Is.Not.Null, $"{name} does not exist, so nothing is checked");

            var forbidden = LeftToTheConnectionSave.Append(typeof(IConnectionStore)).Select(each => each.FullName!).ToHashSet(StringComparer.Ordinal);
            var used = TheTypeAndEveryTypeNestedInIt(type).SelectMany(EveryTypeItNames).Where(forbidden.Contains).Distinct().ToList();

            Assert.That(used, Is.Empty, "a level's write-back is stored through the connection save; storing it or publishing a fetch change here would be a second place for that to drift");
        }

        [TestCase("Lighthouse.Backend.API.WorkTrackingSystemConnectionController")]
        [TestCase("Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.ConnectionChanges")]
        [TestCase("Lighthouse.Backend.API.ConnectionAdditionalFieldsController")]
        public void NothingThatSaves_AddsRemovesOrEditsAnAdditionalFieldItself(string name)
        {
            using var module = ModuleDefinition.ReadModule(typeof(WorkTrackingSystemConnectionController).Assembly.Location);
            var controller = module.GetType(name);
            Assert.That(controller, Is.Not.Null, $"{name} does not exist, so nothing is checked");

            var changes = TheTypeAndEveryTypeNestedInIt(controller)
                .SelectMany(type => type.Methods)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Select(instruction => instruction.Operand as MethodReference)
                .OfType<MethodReference>()
                .Where(ChangesAnAdditionalField)
                .Select(method => method.FullName)
                .Distinct()
                .ToList();

            Assert.That(changes, Is.Empty, "how a sent field list changes the stored one is decided on the connection, once; a controller that did it itself would be a second owner of that rule");
        }

        private static bool ChangesAnAdditionalField(MethodReference method)
        {
            const string Field = "Lighthouse.Backend.Models.AdditionalFieldDefinition";
            var owner = method.DeclaringType.FullName;

            return (owner == $"System.Collections.Generic.List`1<{Field}>" && (method.Name.StartsWith("Add", StringComparison.Ordinal) || method.Name.StartsWith("Remove", StringComparison.Ordinal)))
                || (owner == Field && (method.Name == "set_DisplayName" || method.Name == "set_Reference"));
        }

        private static IEnumerable<TypeDefinition> TheTypeAndEveryTypeNestedInIt(TypeDefinition type)
            => type.NestedTypes.SelectMany(TheTypeAndEveryTypeNestedInIt).Prepend(type);

        private static IEnumerable<string> EveryTypeItNames(TypeDefinition type)
        {
            foreach (var field in type.Fields)
            {
                yield return field.FieldType.FullName;
            }

            foreach (var method in type.Methods)
            {
                foreach (var parameter in method.Parameters)
                {
                    yield return parameter.ParameterType.FullName;
                }

                if (!method.HasBody)
                {
                    continue;
                }

                foreach (var instruction in method.Body.Instructions)
                {
                    var named = instruction.Operand switch
                    {
                        MemberReference { DeclaringType: not null } member when instruction.OpCode.OperandType != OperandType.InlineType => member.DeclaringType.FullName,
                        TypeReference typeReference => typeReference.FullName,
                        _ => null,
                    };

                    if (named is not null)
                    {
                        yield return named;
                    }
                }
            }
        }
    }
}
