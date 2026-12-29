using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API.DTO;

namespace Lighthouse.Backend.Tests.Integration.UsageData
{
    /// <summary>
    /// What exporting a report as a PDF adds to the usage data a consenting browser hands in, and what the page
    /// that lists all of it says about that. Choosing Export PDF travels as one event carrying which type of
    /// report it was, from the same closed list a report being created or opened names. The page drawn for
    /// printing is not a page anyone opened, so its address is never published.
    ///
    /// What reaches the collector is shown for every report event together, which event may carry which part on
    /// the declaration itself, and the number each name travels as beside the events named after this one.
    /// </summary>
    [TestFixture]
    [Category("epic-5733-opt-in-usage-data")]
    [Category("epic-6298-report-pdf-export")]
    public class ReportPdfExportUsageEventTests
    {
        private const string UsageDataPage = "docs/settings/usagedata.md";

        private static readonly JsonSerializerOptions AsTheApplicationReadsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        // The browser knows a report by this key; sent as it is, it names no type on usage data's own list.
        [Test]
        public void A_PDF_export_naming_a_type_that_is_not_on_the_list_is_not_read()
        {
            const string posted = "{\"events\":[{\"name\":\"ReportPdfExportStarted\",\"reportTemplate\":\"then-and-now\",\"offsetMs\":0,\"sequence\":0}]}";

            Assert.That(() => JsonSerializer.Deserialize<UsageDataEventBatchDto>(posted, AsTheApplicationReadsIt),
                Throws.InstanceOf<JsonException>().With.Message.Contains("reportTemplate"));
        }

        // Data leaving that the page does not describe is data nobody was told about.
        [TestCase("A report was exported as a PDF", "`ThenAndNow`, for *Then & Now*, or `Metrics`, for *Metrics*")]
        [TestCase("Which type of report", "created, opened or exported as a PDF")]
        public void The_usage_data_page_says_that_an_export_names_its_type_of_report(string rowSays, string rowNames)
        {
            var rows = TheUsageDataPage().Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.StartsWith($"| {rowSays} |", StringComparison.Ordinal))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Has.Count.EqualTo(1), $"the page has one row starting \"{rowSays}\"");
                Assert.That(rows, Has.All.Contains(rowNames));
            }
        }

        [Test]
        public void The_usage_data_page_publishes_no_print_address()
        {
            Assert.That(TheUsageDataPage(), Does.Not.Contain("/print/"));
        }

        private static string TheUsageDataPage()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Lighthouse.sln could not be found to anchor the docs read.");
            var repositoryRoot = Directory.GetParent(directory!.FullName)!.FullName;

            return File.ReadAllText(Path.Combine(repositoryRoot, UsageDataPage.Replace('/', Path.DirectorySeparatorChar)));
        }
    }
}
