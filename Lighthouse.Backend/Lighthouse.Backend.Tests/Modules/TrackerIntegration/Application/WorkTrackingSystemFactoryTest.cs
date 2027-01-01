using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application
{
    public class WorkTrackingSystemFactoryTest
    {
        [Test]
        [TestCase(WorkTrackingSystems.AzureDevOps, "New AzureDevOps Connection")]
        [TestCase(WorkTrackingSystems.KanbanAsCode, "New Kanban as Code (Folder or git) Connection")]
        public void CreateDefaultConnectionForWorkTrackingSystem_CreatesDefaultConnection(WorkTrackingSystems workTrackingSystem, string expectedName)
        {
            var subject = CreateSubject();

            var defaultConnection = subject.CreateDefaultConnectionForWorkTrackingSystem(workTrackingSystem);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(defaultConnection.Id, Is.Zero);
                Assert.That(defaultConnection.Name, Is.EqualTo(expectedName));
                Assert.That(defaultConnection.WorkTrackingSystem, Is.EqualTo(workTrackingSystem));
            }
        }

        [Test]
        [TestCase(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsPat)]
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud)]
        [TestCase(WorkTrackingSystems.Linear, AuthenticationMethodKeys.LinearApiKey)]
        [TestCase(WorkTrackingSystems.Csv, AuthenticationMethodKeys.None)]
        public void CreateDefaultConnectionForWorkTrackingSystem_SetsAuthenticationMethodKey(
            WorkTrackingSystems workTrackingSystem, string expectedAuthMethodKey)
        {
            var subject = CreateSubject();

            var defaultConnection = subject.CreateDefaultConnectionForWorkTrackingSystem(workTrackingSystem);

            Assert.That(defaultConnection.AuthenticationMethodKey, Is.EqualTo(expectedAuthMethodKey));
        }

        [Test]
        public void CreateOptionsForWorkTrackingSystem_GivenAzureDevOps_ReturnsCorrectOptions()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.AzureDevOps);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.Options, Has.Count.EqualTo(3));
                Assert.That(ContainsOption(connection.Options, AzureDevOpsWorkTrackingOptionNames.Url), Is.True);
                Assert.That(ContainsOption(connection.Options, AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken, true), Is.True);
                Assert.That(ContainsOption(connection.Options, AzureDevOpsWorkTrackingOptionNames.RequestTimeoutInSeconds, false, true), Is.True);

                Assert.That(GetOptionValue(connection.Options, AzureDevOpsWorkTrackingOptionNames.RequestTimeoutInSeconds), Is.EqualTo("100"));
            }
        }

        [Test]
        public void CreateOptionsForWorkTrackingSystem_GivenJira_ReturnsCorrectOptions()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.Options, Has.Count.EqualTo(5));
                Assert.That(ContainsOption(connection.Options, JiraWorkTrackingOptionNames.Url), Is.True);
                Assert.That(ContainsOption(connection.Options, JiraWorkTrackingOptionNames.Username, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, JiraWorkTrackingOptionNames.ApiToken, true), Is.True);
                Assert.That(ContainsOption(connection.Options, JiraWorkTrackingOptionNames.RequestTimeoutInSeconds, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, JiraWorkTrackingOptionNames.IssuesPerRequest, false, true), Is.True);

                Assert.That(GetOptionValue(connection.Options, JiraWorkTrackingOptionNames.RequestTimeoutInSeconds), Is.EqualTo("100"));
                Assert.That(GetOptionValue(connection.Options, JiraWorkTrackingOptionNames.IssuesPerRequest), Is.EqualTo("1000"));
            }
        }

        [Test]
        public void CreateOptionsForWorkTrackingSystem_GivenLinear_ReturnsCorrectOptions()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Linear);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.Options, Has.Count.EqualTo(1));
                Assert.That(ContainsOption(connection.Options, LinearWorkTrackingOptionNames.ApiKey, true), Is.True);
            }
        }

        [Test]
        public void CreateOptionsForWorkTrackingSystem_GivenKanbanAsCode_ReturnsCorrectOptions()
        {
            var connection = CreateSubject().CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.KanbanAsCode);

            Assert.That(
                connection.Options.Select(option => (option.Key, option.Value, option.IsSecret, option.IsOptional)),
                Is.EqualTo(new[]
                {
                    (CardRepositoryOptionNames.Address, string.Empty, false, false),
                    (CardRepositoryOptionNames.Branch, string.Empty, false, true),
                    (CardRepositoryOptionNames.AccessToken, string.Empty, true, false),
                    (CardRepositoryOptionNames.Folder, string.Empty, false, false),
                }));
        }

        [Test]
        public void CreateOptionsForWorkTrackingSystem_GivenCsv_ReturnsCorrectOptions()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.Options, Has.Count.EqualTo(18));
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.Delimiter), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.DateTimeFormat), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.TagSeparator), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.IdHeader), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.NameHeader), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.StateHeader), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.TypeHeader), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.StartedDateHeader), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.ClosedDateHeader), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.CreatedDateHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.StateEnteredDateHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.ParentReferenceIdHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.TagsHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.UrlHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.OwningTeamHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.EstimatedSizeHeader, false, true), Is.True);
                Assert.That(ContainsOption(connection.Options, CsvWorkTrackingOptionNames.DependsOnHeader, false, true), Is.True);

                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.Delimiter), Is.EqualTo(","));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.DateTimeFormat), Is.EqualTo("yyyy-MM-dd HH:mm:ss"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.TagSeparator), Is.EqualTo(";"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.IdHeader), Is.EqualTo("ID"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.NameHeader), Is.EqualTo("Name"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.StateHeader), Is.EqualTo("State"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.TypeHeader), Is.EqualTo("Type"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.StartedDateHeader), Is.EqualTo("Started Date"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.ClosedDateHeader), Is.EqualTo("Closed Date"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.CreatedDateHeader), Is.EqualTo("Created Date"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.StateEnteredDateHeader), Is.EqualTo(string.Empty));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo), Is.EqualTo(bool.FalseString));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.ParentReferenceIdHeader), Is.EqualTo("Parent Reference Id"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.TagsHeader), Is.EqualTo("Tags"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.UrlHeader), Is.EqualTo("Url"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.OwningTeamHeader), Is.EqualTo("Owning Team"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.EstimatedSizeHeader), Is.EqualTo("Estimated Size"));
                Assert.That(GetOptionValue(connection.Options, CsvWorkTrackingOptionNames.DependsOnHeader), Is.EqualTo("Depends On"));
            }
        }

        [Test]
        public void CreateDefaultConnectionForWorkTrackingSystem_Csv_NoDefaultAdditionalFields()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);

            Assert.That(connection.AdditionalFieldDefinitions, Is.Empty);
        }

        [Test]
        public void CreateDefaultConnectionForWorkTrackingSystem_Linear_NoDefaultAdditionalFields()
        {
            var subject = CreateSubject();

            var connection = subject.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Linear);

            Assert.That(connection.AdditionalFieldDefinitions, Is.Empty);
        }

        private static bool ContainsOption(IEnumerable<WorkTrackingSystemConnectionOption> options, string key, bool isSecret = false, bool isOptional = false)
        {
            return options.Any(option => option.Key == key && option.IsSecret == isSecret && option.IsOptional == isOptional);
        }

        private static string GetOptionValue(IEnumerable<WorkTrackingSystemConnectionOption> options, string key)
        {
            return options.Single(o => o.Key == key).Value;
        }

        private static WorkTrackingSystemFactory CreateSubject()
        {
            return new WorkTrackingSystemFactory(Mock.Of<ILogger<WorkTrackingSystemFactory>>());
        }
    }
}
