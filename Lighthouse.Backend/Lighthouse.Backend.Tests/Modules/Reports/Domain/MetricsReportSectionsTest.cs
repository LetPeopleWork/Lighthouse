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

        private static IReadOnlyList<MetricsReportSection> Read(string stored) => MetricsReportSections.Read(JsonElement.Parse(stored), LevelRole.Leaf).Sections;
    }
}
