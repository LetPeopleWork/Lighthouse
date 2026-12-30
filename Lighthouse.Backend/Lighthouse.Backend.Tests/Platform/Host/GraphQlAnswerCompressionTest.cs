using HotChocolate.Execution.Configuration;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Platform.Host
{
    /// <summary>Which questions are vouched for. How the decision reaches the answer is tested where the address is.</summary>
    [TestFixture]
    public class GraphQlAnswerCompressionTest
    {
        [TestCase("plain", true)]
        [TestCase("answeredByHand", false)]
        [TestCase("changedOnTheWay", false)]
        [TestCase("addedByAnotherClass", false)]
        public async Task A_property_is_vouched_for_by_its_parent_only_while_it_is_answered_as_it_is(string property, bool isVouchedFor)
        {
            var schema = await TheSchemaLighthouseBuilds.With(AddTheRow);

            var answer = GraphQlAnswerCompression.VouchFor($"{{ row {{ {property} }} }}", schema);

            Assert.That(answer is not null, Is.EqualTo(isVouchedFor), $"WHAT: the question for '{property}' was judged wrongly. WHY: the mark on the parent speaks for what the parent holds, and code put in front of a property can answer anything. HOW: let only a property that is answered as it is follow its parent; everything else needs a mark.");
        }

        [TestCase("plain", true)]
        [TestCase("answeredByHand", false)]
        public async Task A_field_in_a_fragment_that_names_no_type_is_judged_on_the_type_around_it(string property, bool isVouchedFor)
        {
            var schema = await TheSchemaLighthouseBuilds.With(AddTheRow);

            var answer = GraphQlAnswerCompression.VouchFor($"{{ row {{ ... @include(if: true) {{ {property} }} }} }}", schema);

            Assert.That(answer is not null, Is.EqualTo(isVouchedFor), $"WHAT: the question for '{property}' in a fragment without a type was judged wrongly. WHY: such a fragment is answered like the fields around it, so it may neither hide a field without a mark nor keep a harmless answer uncompressed. HOW: judge its fields on the type the fragment stands in.");
        }

        [Test]
        public async Task Every_field_below_the_flow_metrics_of_a_unit_is_vouched_for()
        {
            var schema = await TheSchemaLighthouseBuilds.With();
            var fields = FieldsReachedFrom(schema.Types.GetType<ObjectType>("FlowMetrics"), schema.Types.GetType<ObjectType>("FlowMetricsOnDay"));

            var notVouchedFor = fields.Where(field => GraphQlAnswerCompression.VouchFor(AskingOnly(field), schema) is null).Select(field => $"{field.DeclaringType.Name}.{field.Name}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(fields.Select(field => field.DeclaringType.Name).Distinct(), Does.Contain("FlowItem").And.Contain("ComparisonDetail").And.Contain("FlowMetricsOnDay"), "WHAT: the items, the comparisons or the metrics of one day were not looked at. WHY: this test then says nothing about them. HOW: follow every field to the type it answers.");
                Assert.That(notVouchedFor, Is.Empty, "WHAT: these fields keep every answer they are in uncompressed. WHY: the charts ask lists of items that are slow on a poor connection. HOW: put [SafeToCompress] on the resolver, once you have checked that it answers no secret and no log text.");
            }
        }

        [TestCase("{ connections { id name tracker version highestPlace signIn { method needsReconnect grantedRights needsConsent } usedBy { leafUnits upperUnits } } }", true)]
        [TestCase("{ connections { id options { key } } }", false)]
        public async Task The_list_of_connections_is_vouched_for_as_long_as_it_asks_for_no_options(string question, bool isVouchedFor)
        {
            var schema = await TheSchemaLighthouseBuilds.With();

            var answer = GraphQlAnswerCompression.VouchFor(question, schema);

            Assert.That(answer is not null, Is.EqualTo(isVouchedFor), "WHAT: the list of connections was judged wrongly. WHY: the list is long on a slow connection, and its options stand next to what is known about the secrets. HOW: mark each field of a connection as safe to compress, except options.");
        }

        private static void AddTheRow(IRequestExecutorBuilder schema)
            => schema.AddTypeExtension<QueryWithAMarkedField>().AddType<RowType>().AddTypeExtension<PropertyOfAnotherClass>();

        private static string AskingOnly(ObjectField field)
            => $"fragment asked on {field.DeclaringType.Name} {{ {field.Name} {(field.Type.NamedType() is ObjectType ? "{ __typename }" : string.Empty)} }}";

        private static List<ObjectField> FieldsReachedFrom(params ObjectType[] starts)
        {
            var reached = new HashSet<ObjectType>(starts);
            var toFollow = new Queue<ObjectType>(reached);
            var fields = new List<ObjectField>();
            while (toFollow.TryDequeue(out var type))
            {
                fields.AddRange(type.Fields);
                foreach (var answered in type.Fields.Select(field => field.Type.NamedType()).OfType<ObjectType>().Where(reached.Add))
                {
                    toFollow.Enqueue(answered);
                }
            }

            return fields;
        }

        private sealed record Row(string Plain, string AnsweredByHand, string ChangedOnTheWay);

        [ExtendObjectType("Query")]
        private sealed class QueryWithAMarkedField
        {
            [SafeToCompress]
            [ChecksAccessItself("Says the same to everybody.")]
            public Row GetRow() => new("plain", "by hand", "on the way");
        }

        [ExtendObjectType("Row")]
        private sealed class PropertyOfAnotherClass
        {
            public string AddedByAnotherClass { get; } = "nobody vouched for this";
        }

        private sealed class RowType : ObjectType<Row>
        {
            protected override void Configure(IObjectTypeDescriptor<Row> descriptor)
            {
                descriptor.Field(row => row.AnsweredByHand).Resolve(_ => "something else");
                descriptor.Field(row => row.ChangedOnTheWay).Use(next => async context =>
                {
                    await next(context);
                    context.Result = "something else";
                });
            }
        }
    }
}
