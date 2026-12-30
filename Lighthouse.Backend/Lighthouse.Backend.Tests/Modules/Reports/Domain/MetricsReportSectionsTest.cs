using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class MetricsReportSectionsTest
    {
        private const string Arrivals = """{"id":"s2","kind":"chart","settings":{"chart":"arrivals"}}""";

        private static readonly MetricsReportSection[] OnlyArrivals = [new("s2", "arrivals")];

        [TestCase("7", TestName = "An entry that is a number")]
        [TestCase("null", TestName = "An entry that is nothing")]
        [TestCase("""{"kind":"chart","settings":{"chart":"throughput"}}""", TestName = "An entry without an id")]
        [TestCase("""{"id":1,"kind":"chart","settings":{"chart":"throughput"}}""", TestName = "An entry whose id is a number")]
        [TestCase("""{"id":"s1","settings":{"chart":"throughput"}}""", TestName = "An entry without a kind")]
        [TestCase("""{"id":"s1","kind":"text","settings":{"chart":"throughput"}}""", TestName = "An entry of another kind that names a chart too")]
        [TestCase("""{"id":"s1","kind":"chart"}""", TestName = "A chart without settings")]
        [TestCase("""{"id":"s1","kind":"chart","settings":"throughput"}""", TestName = "A chart whose settings are a word")]
        [TestCase("""{"id":"s1","kind":"chart","settings":{"chart":["throughput"]}}""", TestName = "A chart named by a list")]
        public void What_this_version_cannot_read_is_left_out_and_the_rest_still_opens(string entry)
        {
            Assert.That(Read($"[{entry},{Arrivals}]"), Is.EqualTo(OnlyArrivals));
        }

        [TestCase("null")]
        [TestCase("{}")]
        [TestCase("\"s1\"")]
        public void Stored_sections_that_are_no_list_read_as_none(string stored)
        {
            Assert.That(Read(stored), Is.Empty);
        }

        [Test]
        public void A_row_without_sections_reads_as_none()
        {
            Assert.That(MetricsReportSections.Read(default, LevelRole.Leaf).Sections, Is.Empty);
        }

        [Test]
        public void Of_two_stored_sections_with_one_id_the_first_is_read()
        {
            Assert.That(Read($$$"""[{{{Arrivals}}},{"id":"s2","kind":"chart","settings":{"chart":"throughput"}}]"""), Is.EqualTo(OnlyArrivals));
        }

        [Test]
        public void An_edit_keeps_entries_without_an_id_and_the_second_of_two_with_one_id()
        {
            const string secondWithThatId = """{"id":"s2","kind":"chart","settings":{"chart":"throughput"}}""";
            var stored = MetricsReportSections.Read(JsonElement.Parse($"[7,{Arrivals},null,{secondWithThatId}]"), LevelRole.Leaf);

            var edited = stored.Edited([new AskedMetricsSection("arrivals", "s2")]).Value!;

            Assert.That(edited.Stored().GetRawText(), Is.EqualTo($"[{Arrivals},7,null,{secondWithThatId}]"));
        }

        [TestCase(""" "name" """, "none", TestName = "A list that is a word")]
        [TestCase("""{"columns":"name"}""", "none", TestName = "A list whose columns are a word")]
        [TestCase("""{"columns":["name","state"],"orderBy":"state","descending":true,"first":500}""", "name,state by state True 500", TestName = "A list this version can read")]
        [TestCase("""{"columns":["name","state"],"orderBy":3,"first":"5"}""", "name,state by name False ", TestName = "A list whose order is a number and whose count is a word")]
        [TestCase("""{"columns":["name","state"],"orderBy":"type","first":0}""", "name,state by name False ", TestName = "A list ordered by a column it does not have, with no rows")]
        [TestCase("""{"columns":["name","state"],"first":501}""", "name,state by name False ", TestName = "A list without an order, with too many rows")]
        public void Of_a_stored_list_what_can_be_read_is_shown(string stored, string shown)
        {
            var list = Read($$$"""[{"id":"s1","kind":"chart","settings":{"chart":"throughput","list":{{{stored}}}}}]""").Single().List;

            Assert.That(list is null ? "none" : $"{string.Join(",", list.Columns)} by {list.OrderBy} {list.Descending} {list.First}", Is.EqualTo(shown));
        }

        [Test]
        public void A_list_sent_without_a_count_shows_every_item_again()
        {
            var stored = MetricsReportSections.Read(JsonElement.Parse("""[{"id":"s1","kind":"chart","settings":{"chart":"throughput","list":{"columns":["name"],"orderBy":"name","descending":false,"first":5}}}]"""), LevelRole.Leaf);

            var edited = stored.Edited([new AskedMetricsSection("throughput", "s1", List: JsonElement.Parse("""{"columns":["name"],"orderBy":"name","descending":false}"""))]).Value!;

            Assert.That(edited.Sections.Single().List!.First, Is.Null);
        }

        private static IReadOnlyList<MetricsReportSection> Read(string stored) => MetricsReportSections.Read(JsonElement.Parse(stored), LevelRole.Leaf).Sections;
    }
}
