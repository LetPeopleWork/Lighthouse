using HotChocolate.Language;
using Lighthouse.Backend.Tests.API.Swagger;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>
    /// The committed schema file, from which the frontend's types are generated, is the schema the code builds. A developer
    /// rewrites it with a switch; a build server only compares.
    /// </summary>
    [TestFixture]
    public class CommittedGraphQlSchemaTest
    {
        private const string WriteSwitch = "LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA";

        private const string RewriteCommand =
            "LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA=1 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~CommittedGraphQlSchemaTest";

        private static readonly string[] WordsOfTwoLevelsOnly = ["Team", "Portfolio", "OwnerKind"];

        private static readonly string[] WhatNamesAUnitsReports = ["Unit", "unit", "level", "number", "reports"];

        private string builtText = string.Empty;

        [OneTimeSetUp]
        public async Task BuildTheSchemaOnce()
        {
            var schema = await TheSchemaLighthouseBuilds.With();
            builtText = schema.ToString().ReplaceLineEndings("\n").TrimEnd('\n') + "\n";
        }

        [Test]
        public void The_committed_schema_is_the_schema_the_code_builds()
        {
            var path = CommittedSchemaPath();
            if (OpenApiDocumentWriter.ShouldRegenerate(name => Environment.GetEnvironmentVariable(name == OpenApiDocumentWriter.WriteSwitch ? WriteSwitch : name)))
            {
                OpenApiDocumentWriter.Write(path, builtText);
                Assert.Pass("The committed schema was rewritten; review and commit it.");
            }

            var committed = File.Exists(path) ? File.ReadAllBytes(path) : null;

            Assert.That(committed, Is.EqualTo(OpenApiDocumentWriter.ToFileBytes(builtText)),
                $"WHAT: {(committed is null ? "Lighthouse.Frontend/schema.graphql does not exist" : "Lighthouse.Frontend/schema.graphql differs from the schema the code builds")}. WHY: the frontend's types come from that file, so a difference reaches the browser unseen. HOW: run `{RewriteCommand}` and commit the file.");
        }

        [Test]
        public void The_schema_names_units_on_levels_and_never_the_two_kinds_of_unit_from_before()
        {
            var names = NamesIn(Utf8GraphQLParser.Parse(builtText)).ToHashSet(StringComparer.Ordinal);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(names, Is.SupersetOf(WhatNamesAUnitsReports), "WHAT: the schema offers no unit with its reports. WHY: a client asks for the reports of a unit it names by level and number. HOW: add the field unit and its reports to the schema.");
                Assert.That(names.Where(name => WordsOfTwoLevelsOnly.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase))), Is.Empty, "WHAT: these names speak of Teams or Portfolios. WHY: an organization has any number of levels with names of its own, and a name in the schema stays for years. HOW: name the unit and its level instead.");
            }
        }

        private static string CommittedSchemaPath()
        {
            var openApiFolder = Path.GetDirectoryName(OpenApiDocumentWriter.CommittedDocumentPath())!;
            return Path.GetFullPath(Path.Combine(openApiFolder, "..", "..", "Lighthouse.Frontend", "schema.graphql"));
        }

        private static IEnumerable<string> NamesIn(ISyntaxNode node)
            => node.GetNodes().SelectMany(NamesIn).Concat(node is NameNode name ? [name.Value] : []);
    }
}
