using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using AdoWorkItem = Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models.WorkItem;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps
{
    /// <summary>The identity sweep reads the parent a record names in System.Parent, and an empty text when it names none.</summary>
    [TestFixture]
    public class AzureDevOpsParentFieldReadTest
    {
        [Test]
        public void A_record_naming_a_parent_gives_the_parent_as_text()
        {
            var record = new AdoWorkItem { Fields = new Dictionary<string, object> { [AzureDevOpsFieldNames.Parent] = 4711L } };

            Assert.That(record.ExtractParentFieldFromWorkItem(), Is.EqualTo("4711"));
        }

        [Test]
        public void A_record_without_the_field_gives_an_empty_text()
        {
            var record = new AdoWorkItem { Fields = new Dictionary<string, object>() };

            Assert.That(record.ExtractParentFieldFromWorkItem(), Is.Empty);
        }

        [Test]
        public void A_record_whose_field_is_null_gives_an_empty_text()
        {
            var record = new AdoWorkItem { Fields = new Dictionary<string, object> { [AzureDevOpsFieldNames.Parent] = null! } };

            Assert.That(record.ExtractParentFieldFromWorkItem(), Is.Empty);
        }
    }
}
