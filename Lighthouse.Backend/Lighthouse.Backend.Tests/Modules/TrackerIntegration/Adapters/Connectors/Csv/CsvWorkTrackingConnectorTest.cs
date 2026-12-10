using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.Csv
{
    public class CsvWorkTrackingConnectorTest() : IntegrationTestBase
    {
        private static readonly string[] TheFirstEpic = ["EPIC-001"];

        private static readonly string[] BothEpics = ["EPIC-001", "EPIC-002"];

        [Test]
        [TestCase("empty-file.txt", false)]
        [TestCase("invalid-missing-required.csv", false)]
        [TestCase("invalid-not-csv.csv", false)]
        [TestCase("invalid-wrong-csv.csv", false)]
        [TestCase("team-valid-all-optional.csv", true)]
        [TestCase("team-valid-required-only.csv", true)]
        [TestCase("team-valid-with-optional.csv", true)]
        public async Task ValidateTeam_ChecksIfValidCsv(string csvFileName, bool expectedResult)
        {
            var subject = CreateSubject();
            var team = new Team
            {
                DataRetrievalValue = LoadCsvFile(csvFileName),
                StoredOn = CreateCsvWorkTrackingConnection(),
                WorkItemTypes = ["Story"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Done"]
            };

            var result = await subject.ValidateTeamSettings(team.OnItsConnection());

            Assert.That(result.IsValid, Is.EqualTo(expectedResult));
        }

        [Test]
        public async Task ValidateTeam_ChecksIfValid_ReturnsFalseWorkItemTypesAreMissing()
        {
            var subject = CreateSubject();
            var team = new Team
            {
                DataRetrievalValue = LoadCsvFile("team-valid-all-optional.csv"),
                StoredOn = CreateCsvWorkTrackingConnection(),
                WorkItemTypes = [],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Done"]
            };
            
            var result = await subject.ValidateTeamSettings(team.OnItsConnection());

            Assert.That(result.IsValid, Is.False);
        }
        
        [Test]
        [TestCase(new[]{"New"}, new[]{"Active"}, new string[0])]
        [TestCase(new[]{"New"}, new string[0], new[] {"Done"})]
        [TestCase(new string[0], new[]{"Active"}, new[] {"Done"})]
        [TestCase(new[]{"New"}, new string[0], new string[0])]
        [TestCase(new string[0], new[]{"Active"}, new string[0])]
        [TestCase(new string[0], new string[0], new[] {"Done"})]
        [TestCase(new string[0], new string[0], new string[0])]
        public async Task ValidateTeam_ChecksIfValid_ReturnsFalseIfStateCategoryIsEmpty(string[] toDoStates, string[] doingStates, string[] doneStates)
        {
            var subject = CreateSubject();
            var team = new Team
            {
                DataRetrievalValue = LoadCsvFile("team-valid-all-optional.csv"),
                StoredOn = CreateCsvWorkTrackingConnection(),
                WorkItemTypes = ["Story"],
                ToDoStates = toDoStates.ToList(),
                DoingStates = doingStates.ToList(),
                DoneStates = doneStates.ToList()
            };
            
            var result = await subject.ValidateTeamSettings(team.OnItsConnection());

            Assert.That(result.IsValid, Is.False);
        }

        [Test]
        public async Task ValidateConnection_ReturnsTrueIfAllOptionsAreFilledIn()
        {
            var subject = CreateSubject();

            var connection = GetWorkTrackingSystemFactory().CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);

            var result = await subject.ValidateConnection(connection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.Code, Is.EqualTo("valid"));
                Assert.That(result.Message, Is.EqualTo("Connection validated successfully."));
            }
        }

        [Test]
        [TestCase(CsvWorkTrackingOptionNames.Delimiter)]
        [TestCase(CsvWorkTrackingOptionNames.DateTimeFormat)]
        [TestCase(CsvWorkTrackingOptionNames.IdHeader)]
        [TestCase(CsvWorkTrackingOptionNames.NameHeader)]
        [TestCase(CsvWorkTrackingOptionNames.StateHeader)]
        [TestCase(CsvWorkTrackingOptionNames.TypeHeader)]
        [TestCase(CsvWorkTrackingOptionNames.StartedDateHeader)]
        [TestCase(CsvWorkTrackingOptionNames.ClosedDateHeader)]
        public async Task ValidateConnection_ReturnsFalseIfSingleRequiredOptionIsNotFilledIn(string optionKey)
        {
            var subject = CreateSubject();

            var connection = GetWorkTrackingSystemFactory().CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
            var option = connection.Options.Single(o => o.Key == optionKey);
            option.Value = string.Empty;

            var result = await subject.ValidateConnection(connection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.False);
                Assert.That(result.Code, Is.EqualTo("missing_required_option"));
                Assert.That(result.Message, Is.EqualTo("Some required CSV connection options are missing."));
            }
        }

        [TestCase(CsvWorkTrackingOptionNames.CreatedDateHeader)]
        [TestCase(CsvWorkTrackingOptionNames.ParentReferenceIdHeader)]
        [TestCase(CsvWorkTrackingOptionNames.TagsHeader)]
        [TestCase(CsvWorkTrackingOptionNames.UrlHeader)]
        [TestCase(CsvWorkTrackingOptionNames.EstimatedSizeHeader)]
        [TestCase(CsvWorkTrackingOptionNames.OwningTeamHeader)]
        public async Task ValidateConnection_ReturnsTrueEvenIfOptionalOptionIsNotFilledIn(string optionKey)
        {
            var subject = CreateSubject();

            var connection = GetWorkTrackingSystemFactory().CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
            var option = connection.Options.Single(o => o.Key == optionKey);
            option.Value = string.Empty;

            var result = await subject.ValidateConnection(connection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.Code, Is.EqualTo("valid"));
                Assert.That(result.Message, Is.EqualTo("Connection validated successfully."));
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_NoOptionalRows_LoadsCorrect()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyRequiredWorkItemFields(workItems[0], "ITEM-001", "User Story Title", "In Progress", StateCategories.Doing, "User Story", new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 01, 25, 0, 0, 0, DateTimeKind.Utc));
                VerifyRequiredWorkItemFields(workItems[1], "ITEM-002", "Bug Title", "Done", StateCategories.Done, "Bug", new DateTime(2025, 01, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 01, 18, 0, 0, 0, DateTimeKind.Utc));
                VerifyRequiredWorkItemFields(workItems[2], "ITEM-003", "Database cleanup task", "To Do", StateCategories.ToDo, "Task", new DateTime(2025, 01, 25, 0, 0, 0, DateTimeKind.Utc), null);
                VerifyRequiredWorkItemFields(workItems[3], "ITEM-004", "Refactor auth module", "In Progress", StateCategories.Doing, "Task", new DateTime(2025, 01, 30, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 02, 05, 0, 0, 0, DateTimeKind.Utc));
                VerifyRequiredWorkItemFields(workItems[4], "ITEM-005", "Improve logging", "Done", StateCategories.Done, "Task", new DateTime(2025, 01, 22, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 01, 28, 0, 0, 0, DateTimeKind.Utc));

                var workItem = workItems[0];
                Assert.That(workItem.TeamId, Is.EqualTo(team.Id));
                Assert.That(workItem.Team, Is.EqualTo(team));
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_OptionalRows_LoadsCorrect()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-all-optional.csv");

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyOptionalWorkItemFields(workItems[0], new DateTime(2025, 01, 15, 0, 0, 0, DateTimeKind.Utc), "EPIC-001", ["frontend", "feature"], "https://system.com/item/1");
                VerifyOptionalWorkItemFields(workItems[1], new DateTime(2025, 01, 10, 0, 0, 0, DateTimeKind.Utc), string.Empty, ["critical"], string.Empty);
                VerifyOptionalWorkItemFields(workItems[2], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), "EPIC-001", ["maintenance", "blocked"], string.Empty);
                VerifyOptionalWorkItemFields(workItems[3], new DateTime(2025, 01, 28, 0, 0, 0, DateTimeKind.Utc), "EPIC-003", ["backend", "security"], "https://system.com/item/4");
                VerifyOptionalWorkItemFields(workItems[4], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), string.Empty, [], string.Empty);
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_OptionalRows_OptionalColumnHeaderMissing_IgnoresMissing()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-all-optional.csv");

            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.CreatedDateHeader, string.Empty);
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.TagsHeader, string.Empty);
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.ParentReferenceIdHeader, string.Empty);

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyOptionalWorkItemFields(workItems[0], null, string.Empty, [], "https://system.com/item/1");
                VerifyOptionalWorkItemFields(workItems[1], null, string.Empty, [], string.Empty);
                VerifyOptionalWorkItemFields(workItems[2], null, string.Empty, [], string.Empty);
                VerifyOptionalWorkItemFields(workItems[3], null, string.Empty, [], "https://system.com/item/4");
                VerifyOptionalWorkItemFields(workItems[4], null, string.Empty, [], string.Empty);
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_AdditionalFieldColumns_ReadsEachDefinedFieldAndSkipsEmptyCellsAndMissingColumns()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-additional-fields.csv");
            team.WorkTrackingSystemConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Story Points", Reference = "Story Points" });
            team.WorkTrackingSystemConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 8, DisplayName = "Risk", Reference = "Risk" });

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItems, Has.Count.EqualTo(2));
                Assert.That(workItems[0].AdditionalFieldValues, Is.EquivalentTo(new Dictionary<int, string?> { [7] = "5" }));
                Assert.That(workItems[1].AdditionalFieldValues, Is.Empty);
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_SomeOptionalRows_LoadsCorrect()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-with-optional.csv");

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyOptionalWorkItemFields(workItems[0], new DateTime(2025, 01, 15, 0, 0, 0, DateTimeKind.Utc), string.Empty, ["frontend", "feature"], "https://system.com/item/1");
                VerifyOptionalWorkItemFields(workItems[1], new DateTime(2025, 01, 10, 0, 0, 0, DateTimeKind.Utc), string.Empty, ["critical", "bug"], "https://system.com/item/2");
                VerifyOptionalWorkItemFields(workItems[2], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), string.Empty, ["maintenance", "blocked"], string.Empty);
                VerifyOptionalWorkItemFields(workItems[3], new DateTime(2025, 01, 28, 0, 0, 0, DateTimeKind.Utc), string.Empty, ["backend", "security"], "https://system.com/item/4");
                VerifyOptionalWorkItemFields(workItems[4], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), string.Empty, [], "https://system.com/item/5");
            }
        }

        [Test]
        [TestCase("empty-file.txt", false)]
        [TestCase("invalid-missing-required.csv", false)]
        [TestCase("invalid-not-csv.csv", false)]
        [TestCase("invalid-wrong-csv.csv", false)]
        [TestCase("project-valid-required-only.csv", true)]
        [TestCase("project-valid-all-optional.csv", true)]
        [TestCase("project-valid-with-optional.csv", true)]
        public async Task ValidateProject_ChecksIfValidCsv(string csvFileName, bool expectedResult)
        {
            var subject = CreateSubject();
            var project = new Portfolio
            {
                DataRetrievalValue = LoadCsvFile(csvFileName),
                StoredOn = CreateCsvWorkTrackingConnection(),
            };

            var result = await subject.ValidatePortfolioSettings(project.OnItsConnection());

            Assert.That(result.IsValid, Is.EqualTo(expectedResult));
        }

        [Test]
        public async Task GetFeaturesForPortfolio_NoOptionalRows_LoadsCorrect()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-required-only.csv");

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyRequiredWorkItemFields(features[0], "EPIC-001", "Epic Title", "In Progress", StateCategories.Doing, "Epic", new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 01, 25, 0, 0, 0, DateTimeKind.Utc));
                VerifyRequiredWorkItemFields(features[1], "EPIC-002", "Feature Title", "Done", StateCategories.Done, "Feature", new DateTime(2025, 01, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 01, 18, 0, 0, 0, DateTimeKind.Utc));
                VerifyRequiredWorkItemFields(features[2], "EPIC-003", "Database cleanup Container", "To Do", StateCategories.ToDo, "Epic", new DateTime(2025, 01, 25, 0, 0, 0, DateTimeKind.Utc), null);
                VerifyRequiredWorkItemFields(features[3], "EPIC-004", "Refactor auth module", "In Progress", StateCategories.Doing, "Epic", new DateTime(2025, 01, 30, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 02, 05, 0, 0, 0, DateTimeKind.Utc));
                VerifyRequiredWorkItemFields(features[4], "EPIC-005", "Improve logging", "Done", StateCategories.Done, "Epic", new DateTime(2025, 01, 22, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 01, 28, 0, 0, 0, DateTimeKind.Utc));
            }
        }

        [Test]
        public async Task GetFeaturesForPortfolio_OptionalRows_LoadsCorrect()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-all-optional.csv");

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyOptionalFeatureFields(features[0], new DateTime(2025, 01, 15, 0, 0, 0, DateTimeKind.Utc), ["frontend", "feature"], "https://system.com/item/1", 8, "Frontend Team");
                VerifyOptionalFeatureFields(features[1], new DateTime(2025, 01, 10, 0, 0, 0, DateTimeKind.Utc), ["critical"], string.Empty, 3, string.Empty);
                VerifyOptionalFeatureFields(features[2], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), ["maintenance", "blocked"], string.Empty, 1, "Frontend Team");
                VerifyOptionalFeatureFields(features[3], new DateTime(2025, 01, 28, 0, 0, 0, DateTimeKind.Utc), ["backend", "security"], "https://system.com/item/4", 5, "Backend Team");
                VerifyOptionalFeatureFields(features[4], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), [], string.Empty, 2, string.Empty);
            }
        }

        [Test]
        public async Task GetFeaturesForPortfolio_DependsOnColumn_ReadsEveryReferenceTheRowNames()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-depends-on.csv");

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(features[0].DependsOnReferences.Select(reference => reference.ReferenceId), Is.Empty);
                Assert.That(features[1].DependsOnReferences.Select(reference => reference.ReferenceId), Is.EqualTo(TheFirstEpic));
                Assert.That(features[2].DependsOnReferences.Select(reference => reference.ReferenceId), Is.EqualTo(BothEpics));
                Assert.That(features[3].DependsOnReferences.Select(reference => reference.ReferenceId), Is.EqualTo(BothEpics));
            }
        }

        [Test]
        public async Task GetFeaturesForPortfolio_DependsOnColumnRead_ReferenceComesFromTheTrackersOwnLink()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-depends-on.csv");

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(features[1].DependsOnReferences.Single().Source, Is.EqualTo(DependencySource.TrackerLink));
        }

        [Test]
        public async Task GetFeaturesForPortfolio_NoDependsOnColumnConfigured_ReadsNothingEvenWhenTheFileHasOne()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-depends-on.csv");
            AdjustWorkTrackingSystemOption(project.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.DependsOnHeader, string.Empty);

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(features.SelectMany(feature => feature.DependsOnReferences), Is.Empty);
        }

        [Test]
        public async Task GetFeaturesForPortfolio_SomeOptionalRows_LoadsCorrect()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-with-optional.csv");

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                VerifyOptionalFeatureFields(features[0], new DateTime(2025, 01, 15, 0, 0, 0, DateTimeKind.Utc), ["frontend", "feature"], "https://system.com/item/1", 8, "Frontend Team");
                VerifyOptionalFeatureFields(features[1], new DateTime(2025, 01, 10, 0, 0, 0, DateTimeKind.Utc), ["critical", "bug"], "https://system.com/item/2", 3, "Platform Team");
                VerifyOptionalFeatureFields(features[2], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), ["maintenance", "blocked"], string.Empty, 1, "Operations");
                VerifyOptionalFeatureFields(features[3], new DateTime(2025, 01, 28, 0, 0, 0, DateTimeKind.Utc), ["backend", "security"], "https://system.com/item/4", 5, "Backend Team");
                VerifyOptionalFeatureFields(features[4], new DateTime(2025, 01, 20, 0, 0, 0, DateTimeKind.Utc), [], "https://system.com/item/5", 2, "Backend Team");
            }
        }

        [Test]
        [TestCase("", false)]
        [TestCase("StateSince", true)]
        public void SupportsTransitionHistory_DependsOnStateEnteredDateColumnBeingConfigured(string stateEnteredDateColumn, bool expectedSupport)
        {
            var subject = CreateSubject();
            var connection = CreateCsvWorkTrackingConnection();
            AdjustWorkTrackingSystemOption(connection, CsvWorkTrackingOptionNames.StateEnteredDateHeader, stateEnteredDateColumn);

            var support = subject.SupportsTransitionHistory(connection);

            Assert.That(support, Is.EqualTo(expectedSupport));
        }

        [Test]
        public async Task GetWorkItemsForTeam_StateEnteredDateConfigured_EmitsTransitionIntoMappedCurrentStateForInProgressItems()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-state-since.csv");
            team.StateMappings = [new StateMapping { Name = "Doing", States = ["In Progress"] }];
            team.DoingStates = ["Doing"];
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.StateEnteredDateHeader, "StateSince");

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            var inProgressItem = workItems.Single(w => w.ReferenceId == "ITEM-001");
            var doneItem = workItems.Single(w => w.ReferenceId == "ITEM-002");
            var inProgressWithoutDate = workItems.Single(w => w.ReferenceId == "ITEM-005");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(inProgressItem.SyncedTransitions, Has.Count.EqualTo(1));
                Assert.That(inProgressItem.SyncedTransitions[0].FromState, Is.Empty);
                Assert.That(inProgressItem.SyncedTransitions[0].ToState, Is.EqualTo("Doing"));
                Assert.That(inProgressItem.SyncedTransitions[0].TransitionedAt, Is.EqualTo(new DateTime(2025, 01, 22, 0, 0, 0, DateTimeKind.Utc)));
                Assert.That(doneItem.SyncedTransitions, Is.Empty);
                Assert.That(inProgressWithoutDate.SyncedTransitions, Is.Empty);
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_StateEnteredDateNotConfigured_EmitsNoTransitions()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-state-since.csv");

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(workItems.SelectMany(w => w.SyncedTransitions), Is.Empty);
        }

        [Test]
        public async Task GetWorkItemsForTeam_DemoJourneySynthesisEnabledForCompletedItem_SynthesizesInterpolatedExitChainEndingAtClosedDate()
        {
            var subject = CreateSubject();
            var team = CreateInterpolatedDemoJourneyTeam();

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            var done = workItems.Single(w => w.ReferenceId == "DONE-1");
            var transitions = done.SyncedTransitions;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(transitions, Has.Count.EqualTo(3),
                    "Three Doing states yield two interpolated exit transitions plus the closing Done transition.");

                Assert.That(transitions[0].FromState, Is.EqualTo("In Progress"));
                Assert.That(transitions[0].ToState, Is.EqualTo("Review"));
                Assert.That(transitions[0].TransitionedAt, Is.EqualTo(new DateTime(2025, 01, 14, 0, 0, 0, DateTimeKind.Utc)),
                    "First exit lands one even split (12-day span / 3 states = 4 days) after StartedDate.");
                Assert.That(transitions[1].FromState, Is.EqualTo("Review"));
                Assert.That(transitions[1].ToState, Is.EqualTo("Test"));
                Assert.That(transitions[1].TransitionedAt, Is.EqualTo(new DateTime(2025, 01, 18, 0, 0, 0, DateTimeKind.Utc)),
                    "Second exit lands two even splits (8 days) after StartedDate, proving the index-scaled tick math.");

                Assert.That(transitions[2].FromState, Is.EqualTo("Test"),
                    "The closing transition leaves the last Doing state.");
                Assert.That(transitions[2].ToState, Is.EqualTo("Done"),
                    "The closing transition lands on the mapped Done state from DoneStates.");
                Assert.That(transitions[2].TransitionedAt, Is.EqualTo(new DateTime(2025, 01, 22, 0, 0, 0, DateTimeKind.Utc)),
                    "The closing transition is timestamped at the item's Closed Date so age-at-exit of the last Doing state equals cycle time.");

                var entered = transitions.Select(t => t.TransitionedAt).Prepend(done.StartedDate!.Value).ToList();
                Assert.That(entered, Is.Ordered.Ascending,
                    "Interpolated entries advance monotonically from StartedDate to ClosedDate.");
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_DemoJourneySynthesisDisabled_EmitsOnlyCurrentStateTransitionForInProgressItem()
        {
            var subject = CreateSubject();
            var team = CreateInterpolatedDemoJourneyTeam();
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo, bool.FalseString);

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            var done = workItems.Single(w => w.ReferenceId == "DONE-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(done.SyncedTransitions, Is.Empty,
                    "With journey synthesis off, a Done item gets no synthesized journey - real CSV imports must never receive fabricated transitions.");
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_StateEnteredColumnUnconfigured_NeverSynthesizesJourney_EvenWhenSynthesisFlagOn()
        {
            var subject = CreateSubject();
            var team = CreateInterpolatedDemoJourneyTeam();
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.StateEnteredDateHeader, string.Empty);

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            var done = workItems.Single(w => w.ReferenceId == "DONE-1");

            Assert.That(done.SyncedTransitions, Is.Empty,
                "Without a StateEnteredDate column, transition history is unsupported, so no journey may be synthesized regardless of the demo flag.");
        }

        [Test]
        public async Task GetWorkItemsForTeam_SynthesisFlagOptionAbsentEntirely_DefaultsToNoSynthesis()
        {
            var subject = CreateSubject();
            var team = CreateInterpolatedDemoJourneyTeam();
            team.WorkTrackingSystemConnection.Options.RemoveAll(o => o.Key == CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo);

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            var done = workItems.Single(w => w.ReferenceId == "DONE-1");

            Assert.That(done.SyncedTransitions, Is.Empty,
                "A connection that never declares the synthesis option must default to no synthesis rather than failing.");
        }

        private Team CreateInterpolatedDemoJourneyTeam()
        {
            var team = CreateTeam("team-valid-demo-journey-synthesis.csv");
            team.ToDoStates = ["To Do"];
            team.DoingStates = ["In Progress", "Review", "Test"];
            team.DoneStates = ["Done"];
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.StateEnteredDateHeader, "StateSince");
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo, bool.TrueString);

            return team;
        }

        [Test]
        public async Task GetWorkItemsForTeam_WrongType_Ignores()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");

            team.WorkItemTypes.Remove("Task");

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(workItems, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task GetWorkItemsForTeam_WrongState_Ignores()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");

            team.ToDoStates = ["New"];

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(workItems, Has.Count.EqualTo(4));
        }

        [Test]
        public async Task GetFeaturesForPortfolio_WrongType_Ignores()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-required-only.csv");

            project.WorkItemTypes.Remove("Feature");

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(features, Has.Count.EqualTo(4));
        }

        [Test]
        public async Task TaskGetFeaturesForPortfolio_WrongState_Ignores()
        {
            var subject = CreateSubject();
            var project = CreateProject("project-valid-required-only.csv");

            project.ToDoStates = ["New"];

            var features = (await subject.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(features, Has.Count.EqualTo(4));
        }

        private static void VerifyRequiredWorkItemFields(WorkItemBase workItem, string referenceId, string name, string state, StateCategories stateCategory, string type, DateTime startedDate, DateTime? closedDate)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItem.ReferenceId, Is.EqualTo(referenceId));
                Assert.That(workItem.Name, Is.EqualTo(name));
                Assert.That(workItem.Type, Is.EqualTo(type));
                Assert.That(workItem.State, Is.EqualTo(state));
                
                Assert.That(workItem.StartedDate, Is.EqualTo(startedDate));
                Assert.That(workItem.StartedDate?.Kind ?? DateTimeKind.Utc, Is.EqualTo(DateTimeKind.Utc));
                
                Assert.That(workItem.ClosedDate, Is.EqualTo(closedDate));
                Assert.That(workItem.ClosedDate?.Kind ?? DateTimeKind.Utc, Is.EqualTo(DateTimeKind.Utc));

                Assert.That(workItem.StateCategory, Is.EqualTo(stateCategory));
            }
        }

        private static void VerifyOptionalWorkItemFields(WorkItemBase workItem, DateTime? createdDate, string? parentReferenceId, string[] tags, string? url)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItem.CreatedDate, Is.EqualTo(createdDate));
                Assert.That(workItem.CreatedDate?.Kind ?? DateTimeKind.Utc, Is.EqualTo(DateTimeKind.Utc));

                Assert.That(workItem.ParentReferenceId, Is.EqualTo(parentReferenceId));
                Assert.That(workItem.Url, Is.EqualTo(url));

                foreach (var tag in tags)
                {
                    Assert.That(workItem.Tags, Does.Contain(tag));
                }
            }
        }

        private static void VerifyOptionalFeatureFields(Feature feature, DateTime? createdDate, string[] tags, string? url, int estimatedSize, string owningTeam)
        {
            VerifyOptionalWorkItemFields(feature, createdDate, string.Empty, tags, url);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(feature.EstimatedSize, Is.EqualTo(estimatedSize));
                Assert.That(feature.OwningTeam, Is.EqualTo(owningTeam));
            }
        }

        [Test]
        [TestCase("")]
        [TestCase("\n\n")]
        public async Task GetWorkItemsForTeam_UploadHasNoHeaderRow_FailsRatherThanAnsweringWithNoItems(string upload)
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");
            team.DataRetrievalValue = upload;

            await Assert.ThrowsAsync<InvalidDataException>(() => subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None));
        }

        [Test]
        [TestCase("ID,Name,State,Type,Started Date,Closed Date\nITEM-1,Bad\"quote,To Do,Task,,\n")]
        [TestCase("ID,Name,State,Type,Started Date,Closed Date\nITEM-1,\"Bad\"quote,To Do,Task,,\n")]
        [TestCase("ID,Name,State,Type,Started Date,Closed Date\nITEM-1,\"Never closed,To Do,Task,,\n")]
        public async Task GetWorkItemsForTeam_UploadHasMalformedQuoting_FailsRatherThanGuessingTheValue(string upload)
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");
            team.DataRetrievalValue = upload;

            await Assert.CatchAsync<Exception>(() => subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None));
        }

        [Test]
        [TestCase(";")]
        [TestCase("\t")]
        [TestCase("||")]
        [TestCase("§")]
        public async Task GetWorkItemsForTeam_AnyDelimiterTheConnectionNames_ReadsTheColumns(string delimiter)
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");
            team.DataRetrievalValue = team.DataRetrievalValue.Replace(",", delimiter);
            AdjustWorkTrackingSystemOption(team.WorkTrackingSystemConnection, CsvWorkTrackingOptionNames.Delimiter, delimiter);

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItems, Has.Count.EqualTo(5));
                Assert.That(workItems[0].ReferenceId, Is.EqualTo("ITEM-001"));
                Assert.That(workItems[0].Name, Is.EqualTo("User Story Title"));
            }
        }

        [Test]
        public async Task GetWorkItemsForTeam_RowStopsShortOfAnOptionalColumn_ReadsItAsNothing()
        {
            var subject = CreateSubject();
            var team = CreateTeam("team-valid-required-only.csv");
            team.DataRetrievalValue = "ID,Name,State,Type,Started Date,Closed Date,Tags\nITEM-1,Short row,To Do,Task,,\n";

            var workItems = (await subject.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ToList();

            Assert.That(workItems.Single().Tags, Is.Empty);
        }

        private static string LoadCsvFile(string csvFileName)
        {
            var csvFileContent = File.ReadAllText($"Modules/TrackerIntegration/Adapters/Connectors/Csv/{csvFileName}");
            return csvFileContent;
        }

        private Team CreateTeam(string csvFile)
        {
            var team = new Team
            {
                Id = 1886,
                DataRetrievalValue = LoadCsvFile(csvFile),
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["done"],
                WorkItemTypes = ["User Story", "bug", "Task"],
                StoredOn = CreateCsvWorkTrackingConnection(),
            };

            return team;
        }

        private Portfolio CreateProject(string csvFile)
        {
            var project = new Portfolio
            {
                Id = 1886,
                DataRetrievalValue = LoadCsvFile(csvFile),
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                WorkItemTypes = ["Feature", "Epic"],
                StoredOn = CreateCsvWorkTrackingConnection(),
            };

            return project;
        }

        private static void AdjustWorkTrackingSystemOption(WorkTrackingSystemConnection connection, string key, string value)
        {
            connection.Options.Single(o => o.Key == key).Value = value;
        }

        private WorkTrackingSystemConnection CreateCsvWorkTrackingConnection()
        {
            var connection = GetWorkTrackingSystemFactory().CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);

            AdjustWorkTrackingSystemOption(connection, CsvWorkTrackingOptionNames.DateTimeFormat, "yyyy-MM-dd");
            AdjustWorkTrackingSystemOption(connection, CsvWorkTrackingOptionNames.TagSeparator, "|");

            return connection;
        }

        private CsvWorkTrackingConnector CreateSubject()
        {
            return ServiceProvider.GetService<CsvWorkTrackingConnector>() ?? throw new InvalidOperationException("Could not resolve Work Tracking Connector");
        }

        private IWorkTrackingSystemFactory GetWorkTrackingSystemFactory()
        {
            return ServiceProvider.GetService<IWorkTrackingSystemFactory>() ?? throw new InvalidOperationException("Could not resolve Work Tracking System Factory");
        }

        private WorkTrackingSystemConnectionRepository GetWorkTrackingSystemRepository()
        {
            var repo = (WorkTrackingSystemConnectionRepository)ServiceProvider.GetService<IRepository<WorkTrackingSystemConnection>>() ?? throw new InvalidOperationException("Could not resolve Work Tracking System Connection Repo");
            return repo;
        }
    }
}
