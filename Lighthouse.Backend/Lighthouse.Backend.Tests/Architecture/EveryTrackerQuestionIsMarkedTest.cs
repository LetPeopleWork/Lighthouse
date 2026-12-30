using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    // A field that waits for a tracker without the mark is cut off after thirty seconds, and only the slow tracker of a
    // customer would show it. So the compiled code is followed from every field of the schema to the connectors.
    [TestFixture]
    public class EveryTrackerQuestionIsMarkedTest
    {
        private const string TheMark = "AsksTheTrackerAttribute";

        // Work handed to these goes on after the answer, so no request waits for a tracker behind them.
        private static readonly string?[] NobodyWaitsBehind = [typeof(IDomainEventDispatcher).FullName, typeof(IUpdateQueueService).FullName];

        [Test]
        public void EveryFieldThatWaitsForATrackerSaysSo()
        {
            using var tests = ModuleDefinition.ReadModule(typeof(EveryTrackerQuestionIsMarkedTest).Assembly.Location);
            var product = tests.AssemblyResolver.Resolve(tests.AssemblyReferences.Single(reference => reference.Name == typeof(IWorkTrackingConnector).Assembly.GetName().Name));
            var code = new CompiledCode([.. product.MainModule.GetTypes(), tests.GetType(typeof(AsksATrackerWithoutSayingSo).FullName)]);

            var waiting = code.FieldsOfTheSchema().Where(code.WaitsForATracker).ToList();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(
                waiting.Select(field => field.Name),
                Has.Some.StartsWith("CheckConnection"),
                "WHAT: no field that checks a connection was found to wait for a tracker. WHY: it does wait, so either it is missing or this rule no longer sees what it is about. HOW: add the field to the schema, or follow the calls it makes.");
            Assert.That(
                waiting.Where(field => field.CustomAttributes.All(attribute => attribute.AttributeType.Name != TheMark)).Select(field => $"{field.DeclaringType.Name}.{field.Name}"),
                Is.EqualTo(new[] { $"{nameof(AsksATrackerWithoutSayingSo)}.{nameof(AsksATrackerWithoutSayingSo.GetVerdict)}" }),
                "WHAT: other fields than the planted one wait for a tracker without the mark, or the planted one was not found. WHY: their request is ended after thirty seconds although the connection allows more. HOW: mark them with AsksTheTracker.");
        }

        private sealed class CompiledCode(IReadOnlyList<TypeDefinition> types)
        {
            private readonly HashSet<string> questions = QuestionsATrackerAnswers(types);

            private readonly ILookup<string, TypeDefinition> implementations = types
                .Where(type => !type.IsInterface)
                .SelectMany(type => AncestorsOf(type).Select(ancestor => (ancestor, type)))
                .ToLookup(pair => pair.ancestor, pair => pair.type);

            public IEnumerable<MethodDefinition> FieldsOfTheSchema()
                => types
                    .Where(type => type.CustomAttributes.Any(attribute => attribute.AttributeType.Name.StartsWith(nameof(ExtendObjectTypeAttribute), StringComparison.Ordinal))
                        || type.BaseType?.GetElementType().FullName == typeof(ObjectType<>).FullName)
                    .SelectMany(type => type.Methods.Where(method => !method.IsConstructor));

            public bool WaitsForATracker(MethodDefinition field)
            {
                var seen = new HashSet<MethodDefinition>();
                var pending = new Stack<MethodDefinition>([field, .. field.Parameters.SelectMany(LoaderBehind)]);
                while (pending.TryPop(out var method))
                {
                    if (!seen.Add(method))
                    {
                        continue;
                    }

                    if (questions.Contains(NameOf(method)))
                    {
                        return true;
                    }

                    foreach (var next in CalledBy(method))
                    {
                        pending.Push(next);
                    }
                }

                return false;
            }

            private static HashSet<string> QuestionsATrackerAnswers(IReadOnlyList<TypeDefinition> types)
            {
                var connector = typeof(IWorkTrackingConnector).FullName!;
                var answered = types.Where(type => !type.IsInterface).Select(AncestorsOf).Where(ancestors => ancestors.Contains(connector)).SelectMany(ancestors => ancestors).ToHashSet();
                return [.. types
                    .Where(type => type.IsInterface && answered.Contains(type.FullName))
                    .SelectMany(type => type.Methods)
                    .Where(method => method.ReturnType.Name.StartsWith(nameof(Task), StringComparison.Ordinal))
                    .Select(NameOf)];
            }

            // The library calls a loader, so no call in our code leads into it.
            private static IEnumerable<MethodDefinition> LoaderBehind(ParameterDefinition parameter)
                => IsOurs(parameter.ParameterType) && parameter.ParameterType.Resolve() is { BaseType: { } parent } loader && parent.Name.Contains("DataLoader", StringComparison.Ordinal)
                    ? loader.Methods
                    : [];

            private IEnumerable<MethodDefinition> CalledBy(MethodDefinition method)
            {
                if (IsQueuedWork(method))
                {
                    return [];
                }

                return method.HasBody
                    ? [.. WrittenByTheCompilerFor(method), .. method.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>().Where(called => IsOurs(called.DeclaringType)).Select(called => called.Resolve()).OfType<MethodDefinition>().SelectMany(BodiesBehind)]
                    : [];
            }

            // Only work that is put into the queue is handed services of its own; it runs after the answer.
            private static bool IsQueuedWork(MethodDefinition method)
                => method.Parameters is [var only] && only.ParameterType.FullName == typeof(IServiceProvider).FullName && method.ReturnType.FullName == typeof(Task).FullName;

            // The body of an async method and of an iterator is in a type of its own.
            private static IEnumerable<MethodDefinition> WrittenByTheCompilerFor(MethodDefinition method)
                => method.CustomAttributes
                    .Where(attribute => attribute.AttributeType.Name.EndsWith("StateMachineAttribute", StringComparison.Ordinal))
                    .Select(attribute => ((TypeReference)attribute.ConstructorArguments[0].Value).Resolve())
                    .SelectMany(body => body.Methods);

            private IEnumerable<MethodDefinition> BodiesBehind(MethodDefinition called)
                => called.IsVirtual && !NobodyWaitsBehind.Contains(called.DeclaringType.FullName)
                    ? implementations[called.DeclaringType.FullName].SelectMany(type => type.Methods).Where(method => IsTheSameCall(method, called)).Append(called)
                    : [called];

            private static bool IsTheSameCall(MethodDefinition body, MethodDefinition called)
                => (body.Name == called.Name || body.Name.EndsWith($".{called.Name}", StringComparison.Ordinal)) && body.Parameters.Count == called.Parameters.Count;

            private static bool IsOurs(TypeReference type) => type.GetElementType().FullName.StartsWith("Lighthouse.Backend.", StringComparison.Ordinal);

            private static string NameOf(MethodDefinition method) => $"{method.DeclaringType.FullName}.{method.Name}";

            private static HashSet<string> AncestorsOf(TypeDefinition type)
            {
                var found = new HashSet<string>();
                var pending = new Stack<TypeDefinition>([type]);
                while (pending.TryPop(out var current))
                {
                    foreach (var parent in current.Interfaces.Select(contract => contract.InterfaceType).Append(current.BaseType).Where(parent => parent is not null && IsOurs(parent)))
                    {
                        if (found.Add(parent.GetElementType().FullName) && parent.Resolve() is { } resolved)
                        {
                            pending.Push(resolved);
                        }
                    }
                }

                return found;
            }
        }
    }

    /// <summary>The mistake the rule is about: a field that waits for a tracker and does not say so. It is in no schema.</summary>
    [ExtendObjectType("Query")]
    internal sealed class AsksATrackerWithoutSayingSo
    {
        public Task<ConnectionValidationResult> GetVerdict([Service] IConnectionCheck check) => check.Check(new WorkTrackingSystemConnection());
    }
}
