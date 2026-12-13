using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Tests.API.Swagger;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What the published API description (the committed openapi/v1.json) tells a client about the unit routes: the unit
    /// and the collection of a level, with refresh, settings and items, are listed, and every old address that the unit
    /// routes replace, taken from the table the wire contract compares them with, is marked deprecated. It reads the
    /// file only and starts no host.
    /// </summary>
    [TestFixture]
    public partial class UnitRoutesApiDescriptionTest
    {
        private static readonly string[] TheFiveUnitPaths = ["collection", "unit", "refresh", "settings", "items"];

        [GeneratedRegex(@"^/api/v1/levels/\{[^}]+\}/units(/\{[^}]+\}(/refresh|/settings|/items)?)?$")]
        private static partial Regex UnitPath();

        [Test]
        public void The_API_description_lists_the_unit_routes_and_marks_the_old_routes_they_replace_deprecated()
        {
            var paths = JsonNode.Parse(File.ReadAllText(OpenApiDocumentWriter.CommittedDocumentPath()))!["paths"]!.AsObject();
            var listed = paths.Select(path => path.Key).Where(path => UnitPath().IsMatch(path)).ToList();
            var replaced = UnitRoutesWireContractTest.TheOldAndTheUnitRoutes.Select(routes => routes.Old).ToList();
            var oldPaths = paths.Where(path => replaced.Any(route => IsTheAddressOf(path.Key, route))).ToList();
            var notDeprecated = oldPaths
                .SelectMany(path => path.Value!.AsObject().Select(operation => (Path: path.Key, Verb: operation.Key, Marked: operation.Value?["deprecated"]?.GetValue<bool>() == true)))
                .Where(operation => !operation.Marked).Select(operation => $"{operation.Verb.ToUpperInvariant()} {operation.Path}").ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Select(KindOf).Distinct(), Is.EquivalentTo(TheFiveUnitPaths),
                    $"WHAT: the unit paths are {string.Join(", ", listed)}. WHY: a client reads and changes a unit, lists and creates a level's units, and reads a unit's items there. HOW: publish /levels/{{level}}/units, .../{{unit}}, and its /refresh, /settings and /items.");
                Assert.That(oldPaths, Has.Count.EqualTo(replaced.Count),
                    "WHAT: the description misses some old route the unit routes replace. WHY: they still answer. HOW: keep every old route in the description.");
                Assert.That(notDeprecated, Is.Empty,
                    "WHAT: these old operations are not marked deprecated. WHY: a client learns from the description to move to the unit routes. HOW: mark each operation of the old controllers deprecated.");
            }
        }

        private static string KindOf(string path) => path.EndsWith("/refresh") ? "refresh" : path.EndsWith("/settings") ? "settings" : path.EndsWith("/items") ? "items" : path.EndsWith("/units") ? "collection" : "unit";

        /// <summary>Whether the description's path is this old address, the number of the unit being a path parameter there. Case is ignored as routing ignores it: the collections are described as /Teams and /Portfolios, after their controllers' names.</summary>
        private static bool IsTheAddressOf(string documentedPath, string oldRoute)
        {
            var documented = documentedPath.Split('/', StringSplitOptions.RemoveEmptyEntries).Skip(2).ToArray();
            var old = oldRoute.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return documented.Length == old.Length && documented.Zip(old).All(pair => int.TryParse(pair.Second, out _) ? pair.First.StartsWith('{') : string.Equals(pair.First, pair.Second, StringComparison.OrdinalIgnoreCase));
        }
    }
}
