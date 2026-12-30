using System.Reflection;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Language;
using HotChocolate.Types;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>Finds out, before a GraphQL request runs, whether the operation it asks for waits for a tracker.</summary>
    internal static class TrackerQuestions
    {
        /// <summary>False as well for a request that cannot be read: the library refuses it, and quickly.</summary>
        public static bool AreAskedBy(IOperationRequest request, ISchemaDefinition schema)
            => Read(request) is { } document
                && OperationAskedFor(request, document) is { } operation
                && Fields(operation.SelectionSet, RootOf(operation, schema), new Fragments(document, schema)).Any(WaitsForATracker);

        private static DocumentNode? Read(IOperationRequest request)
        {
            try
            {
                return request.Document is { } document ? Utf8GraphQLParser.Parse(document.AsSpan()) : null;
            }
            catch (SyntaxException)
            {
                return null;
            }
        }

        private static OperationDefinitionNode? OperationAskedFor(IOperationRequest request, DocumentNode document)
            => document.Definitions.OfType<OperationDefinitionNode>()
                .FirstOrDefault(operation => string.IsNullOrEmpty(request.OperationName) || operation.Name?.Value == request.OperationName);

        private static ObjectType? RootOf(OperationDefinitionNode operation, ISchemaDefinition schema)
            => (operation.Operation == OperationType.Mutation ? schema.MutationType : schema.QueryType) as ObjectType;

        private static IEnumerable<ObjectField> Fields(SelectionSetNode? selections, ObjectType? type, Fragments fragments)
            => type is null || selections is null ? [] : selections.Selections.SelectMany(selection => Fields(selection, type, fragments));

        private static IEnumerable<ObjectField> Fields(ISelectionNode selection, ObjectType type, Fragments fragments) => selection switch
        {
            FieldNode asked => type.Fields.TryGetField(asked.Name.Value, out var field)
                ? Fields(asked.SelectionSet, field.Type.NamedType() as ObjectType, fragments).Prepend(field)
                : [],
            InlineFragmentNode inline => Fields(inline.SelectionSet, inline.TypeCondition is { } named ? fragments.TypeNamed(named) : type, fragments),
            FragmentSpreadNode spread when fragments.FirstUseOf(spread) is { } fragment => Fields(fragment.SelectionSet, fragments.TypeNamed(fragment.TypeCondition), fragments),
            _ => [],
        };

        private static bool WaitsForATracker(ObjectField field) => field.ResolverMember?.IsDefined(typeof(AsksTheTrackerAttribute), inherit: false) == true;

        /// <summary>
        /// The fragments of one request. Each is followed once: nothing has checked the request yet, so one could lead back
        /// into itself.
        /// </summary>
        private sealed class Fragments(DocumentNode document, ISchemaDefinition schema)
        {
            private readonly HashSet<string> followed = [];

            public FragmentDefinitionNode? FirstUseOf(FragmentSpreadNode spread)
                => followed.Add(spread.Name.Value)
                    ? document.Definitions.OfType<FragmentDefinitionNode>().FirstOrDefault(fragment => fragment.Name.Value == spread.Name.Value)
                    : null;

            public ObjectType? TypeNamed(NamedTypeNode name)
                => schema.Types.TryGetType<ObjectType>(name.Name.Value, out var type) ? type : null;
        }
    }
}
