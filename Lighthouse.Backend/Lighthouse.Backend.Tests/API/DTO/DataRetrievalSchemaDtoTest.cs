using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class DataRetrievalSchemaDtoTest
    {
        // The example DD-5 names: non-reference fields only, so it cannot select nothing (#5610).
        private const string WorkedExample = "active=true^priority=1";

        private static readonly DateOnly Today = new(2026, 7, 31);

        [Test]
        [TestCase(WorkTrackingSystems.Linear, "linear.team", "wizard-select", true, false)]
        [TestCase(WorkTrackingSystems.AzureDevOps, "ado.wiql", "freetext", true, true)]
        [TestCase(WorkTrackingSystems.Jira, "jira.jql", "freetext", true, true)]
        [TestCase(WorkTrackingSystems.Csv, "csv.filedata", "file-upload", true, true)]
        [TestCase(WorkTrackingSystems.ServiceNow, "servicenow.query", "freetext", true, true)]
        [TestCase(WorkTrackingSystems.KanbanAsCode, "kanbanascode.workflowfile", "freetext", true, false)]
        public void ForTeam_ReturnsCorrectSchema(WorkTrackingSystems system, string expectedKey, string expectedInputKind, bool expectedIsRequired, bool expectedIsWorkItemTypesRequired)
        {
            var schema = DataRetrievalSchemaDto.ForTeam(system);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.Key, Is.EqualTo(expectedKey));
                Assert.That(schema.InputKind, Is.EqualTo(expectedInputKind));
                Assert.That(schema.IsRequired, Is.EqualTo(expectedIsRequired));
                Assert.That(schema.IsWorkItemTypesRequired, Is.EqualTo(expectedIsWorkItemTypesRequired));
                Assert.That(schema.DisplayLabel, Is.Not.Empty);
            }
        }

        [Test]
        public void ForTeam_Linear_HasWizardHint()
        {
            var schema = DataRetrievalSchemaDto.ForTeam(WorkTrackingSystems.Linear);

            Assert.That(schema.WizardHint, Is.EqualTo("linear-team-select"));
        }

        [Test]
        [TestCase(WorkTrackingSystems.Linear, "linear.projects", "none", false, false)]
        [TestCase(WorkTrackingSystems.AzureDevOps, "ado.wiql", "freetext", true, true)]
        [TestCase(WorkTrackingSystems.Jira, "jira.jql", "freetext", true, true)]
        [TestCase(WorkTrackingSystems.Csv, "csv.filedata", "file-upload", true, true)]
        [TestCase(WorkTrackingSystems.ServiceNow, "servicenow.query", "none", false, false)]
        [TestCase(WorkTrackingSystems.KanbanAsCode, "kanbanascode.workflowfile", "freetext", true, false)]
        public void ForPortfolio_ReturnsCorrectSchema(WorkTrackingSystems system, string expectedKey, string expectedInputKind, bool expectedIsRequired, bool expectedIsWorkItemTypesRequired)
        {
            var schema = DataRetrievalSchemaDto.ForPortfolio(system);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.Key, Is.EqualTo(expectedKey));
                Assert.That(schema.InputKind, Is.EqualTo(expectedInputKind));
                Assert.That(schema.IsRequired, Is.EqualTo(expectedIsRequired));
                Assert.That(schema.IsWorkItemTypesRequired, Is.EqualTo(expectedIsWorkItemTypesRequired));
                Assert.That(schema.DisplayLabel, Is.Not.Empty);
            }
        }

        [Test]
        public void ForPortfolio_Linear_HasNoWizardHint()
        {
            var schema = DataRetrievalSchemaDto.ForPortfolio(WorkTrackingSystems.Linear);

            Assert.That(schema.WizardHint, Is.Null);
        }

        [Test]
        public void ForTeam_ServiceNow_HasNoWizardHint()
        {
            var schema = DataRetrievalSchemaDto.ForTeam(WorkTrackingSystems.ServiceNow);

            Assert.That(schema.WizardHint, Is.Null);
        }

        // Story #5611, AC-B4 / ADR-123 decision 6 as amended 2026-07-31. Every ServiceNow team says
        // which kinds of work are its own — whatever table its connection reads. A field that is
        // hidden and still honoured by the read is the hazard the conditional carried, and no
        // ServiceNow team was ever shipped for it to protect. Neither component changes: they
        // already gate on this flag; what changes is what the schema says.
        //
        // Stated on the connection that carries no options at all, which is the shape every
        // ServiceNow connection now has: the table is gone from the option set entirely, so there is
        // nothing left for the schema to be a function of.
        [Test]
        public void AServiceNowTeam_IsAskedWhichKindsOfWorkAreItsOwn()
        {
            var schema = UnitSettingsForms.TeamSetting(ATeamOnAConnectionWithNoOptions().OnItsConnection(), Today).DataRetrievalSchema;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.IsWorkItemTypesRequired, Is.True);
                Assert.That(schema.Key, Is.EqualTo("servicenow.query"),
                    "Still the ServiceNow arm — a fallback that happens to require the field would pass this for the wrong reason.");
            }
        }

        private static Team ATeamOnAConnectionWithNoOptions()
        {
            return new Team
            {
                Name = "Service Desk",
                StoredOn = new WorkTrackingSystemConnection
                {
                    Name = "Acme ServiceNow",
                    WorkTrackingSystem = WorkTrackingSystems.ServiceNow,
                },
            };
        }

        // Story #5610 slice 01, AC-A1 / AC-A4 / DD-5. The first real user of the connector stopped at
        // an empty box labelled "ServiceNow Query (Encoded Query)" with nothing anywhere in the
        // product saying what an encoded query is. The example is the one DD-5 names; it is pinned
        // against the literal because a test that compares the value to the constant it came from
        // survives blanking the constant.
        [Test]
        public void AServiceNowTeamsQueryField_ShowsAWorkedExampleOfTheQueryItWants()
        {
            var schema = DataRetrievalSchemaDto.ForTeam(WorkTrackingSystems.ServiceNow);

            Assert.That(schema.Placeholder, Is.EqualTo(WorkedExample));
        }

        // One instruction, not a catalogue of failure modes (AC-A4 withdrawn 2026-08-01). ServiceNow
        // itself hands out a correct encoded query from a filter breadcrumb; naming that path is the
        // whole point of the guidance. Pinned against the literal — the frontend twin has to say this
        // byte for byte.
        [Test]
        public void AServiceNowTeamsQueryField_PointsAtWhereServiceNowWillHandYouAGoodQuery()
        {
            var help = DataRetrievalSchemaDto.ForTeam(WorkTrackingSystems.ServiceNow).HelpText;

            Assert.That(help, Is.EqualTo("To get an encoded query, filter a list in ServiceNow, right-click the filter breadcrumb, and choose Copy query"));
        }

        [Test]
        public void TheFieldOfACardRepository_ShowsTheExamplePathOfAWorkflowFile()
        {
            Assert.That(DataRetrievalSchemaDto.ForTeam(WorkTrackingSystems.KanbanAsCode).Placeholder, Is.EqualTo("features/workflow.md"));
        }

        // AC-A2. The guidance is carried by the schema, so a connector that has nothing to explain
        // renders exactly what it renders today. Stated as an absence claim, which is why it is a pin
        // rather than a red test: it exists to fail the day somebody adds copy to a shared arm.
        [Test]
        [TestCase(WorkTrackingSystems.Jira)]
        [TestCase(WorkTrackingSystems.AzureDevOps)]
        [TestCase(WorkTrackingSystems.Linear)]
        [TestCase(WorkTrackingSystems.Csv)]
        public void AConnectorWithNothingToExplain_LeavesItsQueryFieldExactlyAsItWas(WorkTrackingSystems system)
        {
            var schema = DataRetrievalSchemaDto.ForTeam(system);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.Placeholder, Is.Null);
                Assert.That(schema.HelpText, Is.Null);
            }
        }

        // AC-A6. ServiceNow portfolios render no query field at all, so guidance there would be help
        // for a surface that does not exist.
        [Test]
        public void AServiceNowPortfolio_IsOfferedNoGuidanceForAFieldItNeverRenders()
        {
            var schema = DataRetrievalSchemaDto.ForPortfolio(WorkTrackingSystems.ServiceNow);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.InputKind, Is.EqualTo("none"));
                Assert.That(schema.Placeholder, Is.Null);
                Assert.That(schema.HelpText, Is.Null);
            }
        }

        // Gives the switch the exhaustiveness the frontend Record gets from its type system (Bug #5613).
        [Test]
        public void SchemaFactories_EveryDeclaredWorkTrackingSystem_DoesNotUseTheQueryFallback()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var system in Enum.GetValues<WorkTrackingSystems>())
                {
                    Assert.That(DataRetrievalSchemaDto.ForTeam(system).Key, Is.Not.EqualTo("query"), $"Team schema for {system} falls through to the fallback arm");
                    Assert.That(DataRetrievalSchemaDto.ForPortfolio(system).Key, Is.Not.EqualTo("query"), $"Portfolio schema for {system} falls through to the fallback arm");
                }
            }
        }
    }
}
