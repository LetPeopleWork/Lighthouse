using System.Reflection;
using HotChocolate;
using HotChocolate.Language;
using HotChocolate.Types;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// Decides whether the answer to a GraphQL question may be compressed. The compressed size of an answer that holds a
    /// secret next to text an attacker can place there gives the secret away, so everything that is not known to be
    /// harmless is a no: a change, a question that cannot be read, a field the schema does not have, a field without a mark.
    /// </summary>
    public static class GraphQlAnswerCompression
    {
        private const string NameOfTheType = "__typename";

        /// <summary>Null unless every field of every operation and fragment sent is marked or follows a marked parent.</summary>
        public static SafeToCompressAnswer? VouchFor(string question, ISchemaDefinition schema)
            => Read(question) is { } document && document.Definitions.All(definition => IsVouchedFor(definition, schema))
                ? SafeToCompressAnswer.Vouched
                : null;

        private static DocumentNode? Read(string question)
        {
            try
            {
                return Utf8GraphQLParser.Parse(question);
            }
            catch (SyntaxException)
            {
                return null;
            }
        }

        private static bool IsVouchedFor(IDefinitionNode definition, ISchemaDefinition schema) => definition switch
        {
            OperationDefinitionNode { Operation: OperationType.Query } query => IsVouchedFor(query.SelectionSet, schema.QueryType as ObjectType, schema),
            FragmentDefinitionNode fragment => IsVouchedFor(fragment.SelectionSet, TypeNamed(fragment.TypeCondition, schema), schema),
            _ => false,
        };

        private static bool IsVouchedFor(SelectionSetNode selections, ObjectType? type, ISchemaDefinition schema)
            => type is not null && selections.Selections.All(selection => IsVouchedFor(selection, type, schema));

        private static bool IsVouchedFor(ISelectionNode selection, ObjectType type, ISchemaDefinition schema) => selection switch
        {
            FieldNode field => IsVouchedFor(field, type, schema),
            InlineFragmentNode fragment => IsVouchedFor(fragment.SelectionSet, fragment.TypeCondition is { } named ? TypeNamed(named, schema) : type, schema),
            // What it stands for is judged where the fragment is defined.
            FragmentSpreadNode => true,
            _ => false,
        };

        private static bool IsVouchedFor(FieldNode asked, ObjectType type, ISchemaDefinition schema)
        {
            if (asked.Name.Value == NameOfTheType)
            {
                return true;
            }

            return type.Fields.TryGetField(asked.Name.Value, out var field)
                && (IsMarked(field) || IsAPropertyOfTheParent(field, type))
                && (asked.SelectionSet is null || IsVouchedFor(asked.SelectionSet, field.Type.NamedType() as ObjectType, schema));
        }

        private static bool IsMarked(ObjectField field)
            => field.ResolverMember?.IsDefined(typeof(SafeToCompressAttribute), inherit: false) == true;

        // It holds only what the field above it answered, so the mark up there counts for it. A field another class adds does not,
        // and neither does a property with code in front of it: the library reads only an untouched one directly.
        private static bool IsAPropertyOfTheParent(ObjectField field, ObjectType type)
            => field.PureResolver is not null && field.ResolverMember is PropertyInfo { DeclaringType: { } declaredBy } && declaredBy.IsAssignableFrom(type.RuntimeType);

        private static ObjectType? TypeNamed(NamedTypeNode name, ISchemaDefinition schema)
            => schema.Types.TryGetType<ObjectType>(name.Name.Value, out var type) ? type : null;
    }
}
