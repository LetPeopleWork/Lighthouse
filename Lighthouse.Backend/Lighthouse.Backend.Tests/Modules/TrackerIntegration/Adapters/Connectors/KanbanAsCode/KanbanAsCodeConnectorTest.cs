using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    [TestFixture]
    public class KanbanAsCodeConnectorTest
    {
        private RepositoryInMemory repository = null!;

        private FolderListInMemory allowed = null!;

        private DiskInMemory disk = null!;

        private KanbanAsCodeConnector connector = null!;

        [SetUp]
        public void SetUp()
        {
            repository = new RepositoryInMemory();
            allowed = new FolderListInMemory { Folders = [Repos] };
            disk = new DiskInMemory();
            connector = new KanbanAsCodeConnector(repository, disk, new AllowedCardFolders(allowed, disk), Mock.Of<ICryptoService>(crypto => crypto.Decrypt("sealed") == "the-token"));
        }

        [TestCase(new[] { "a" }, "a/workflow.md cannot be used: state 'next' has no category.")]
        [TestCase(new[] { "a", "b" }, "a/workflow.md cannot be used: state 'next' has no category. b/workflow.md cannot be used: state 'next' has no category.")]
        public async Task ARepositoryWithOnlyBrokenWorkflowFiles_IsRefusedWithWhatIsWrongInEach(string[] folders, string message)
        {
            foreach (var folder in folders)
            {
                repository.Add($"{folder}/workflow.md", WithHeader($"key: {folder}\nstates: [{{ id: next }}]", Policies));
            }

            repository.Add("docs/workflow.md", "How we work, in prose.");

            Assert.That((await connector.ValidateConnection(AConnection())).Message, Is.EqualTo(message));
        }

        [Test]
        public async Task OneBrokenWorkflowFileBesideAUsableOne_DoesNotRefuseTheRepository()
        {
            repository.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", Policies)).Add("old/workflow.md", WithHeader("key: OLD\nstates: [{ id: next }]", Policies));

            Assert.That((await connector.ValidateConnection(AConnection())).IsValid, Is.True);
        }

        [TestCase(AuthenticationMethodKeys.KanbanAsCodeToken, "Basic")]
        [TestCase(AuthenticationMethodKeys.KanbanAsCodeOpen, null)]
        public async Task ATokenIsSentOnlyByTheWayInThatHasOne(string way, string? scheme)
        {
            repository.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", Policies));

            await connector.ValidateConnection(AConnection(way));

            using var request = repository.AskedAt!.RequestTo("/info/refs", content: null);
            Assert.That(request.Headers.Authorization?.Scheme, Is.EqualTo(scheme));
        }

        [TestCase("features/workflow.md", null)]
        [TestCase(" /features/workflow.md ", null)]
        [TestCase("", "Enter the path of a workflow file in the repository, for example features/workflow.md.")]
        [TestCase("features/missing.md", "There is no file features/missing.md on the default branch of this repository.")]
        [TestCase("README.md", "README.md is not a workflow file. A workflow file is called workflow.md, and its header has `key` and `states`.")]
        [TestCase("empty/workflow.md", "No cards were found in 'empty/cards', the folder named in empty/workflow.md.")]
        public async Task ATypedPath_IsAcceptedOnlyWhenItLeadsToAWorkflowFileWithCards(string path, string? refusal)
        {
            AFeatureBoardWith("id: LH1-1\ntitle: A\nstatus: next\ntransitions:\n  - { to: next, at: 2026-11-02T09:00:00Z }")
                .Add("README.md", "Welcome.")
                .Add("empty/workflow.md", WithHeader($"key: EM\n{States}", Policies));

            var verdict = await connector.ValidateTeamSettings(Reading(path, new Team()).OnItsConnection());

            Assert.That((verdict.IsValid, verdict.IsValid ? null : verdict.Message, verdict.FieldName), Is.EqualTo((refusal is null, refusal, refusal is null ? null : "DataRetrievalValue")));
        }

        [Test]
        public async Task AUnitThatNamesNoWorkflowFile_IsToldToNameOneInTheFolder()
        {
            var unit = Reading("", new Team());
            unit.StoredOn = AConnectionToTheFolder(Backlog);

            var verdict = await connector.ValidateTeamSettings(unit.OnItsConnection());

            Assert.That((verdict.Message, verdict.FieldName), Is.EqualTo(("Enter the path of a workflow file in the folder, for example features/workflow.md.", "DataRetrievalValue")));
        }

        [Test]
        public async Task AFolder_IsReadAtThePathThatWasJudgedAndNotAsItWasEntered()
        {
            disk.Files = [WorkflowFileAt(TheWorkflowPath)];

            await connector.ValidateConnection(AConnectionToTheFolder(Path.Combine(Repos, "shortcut", "..", "backlog")));

            Assert.That(disk.ReadFrom, Is.EqualTo(new[] { Backlog }));
        }

        private static IEnumerable<TestCaseData> WhatTheFormOfAUnitAsks()
        {
            yield return new TestCaseData((Func<KanbanAsCodeConnector, WorkTrackingSystemConnection, Task>)((asked, connection) => asked.GetBoards(connection))).SetArgDisplayNames("which workflow files there are");
            yield return new TestCaseData((Func<KanbanAsCodeConnector, WorkTrackingSystemConnection, Task>)((asked, connection) => asked.GetBoardInformation(connection, TheWorkflowPath))).SetArgDisplayNames("what one workflow file holds");
        }

        [TestCaseSource(nameof(WhatTheFormOfAUnitAsks))]
        public void AFolderThatIsNotAllowedAnyMore_IsNotReadForTheFormOfAUnitEither(Func<KanbanAsCodeConnector, WorkTrackingSystemConnection, Task> ask)
        {
            disk.Files = [WorkflowFileAt(TheWorkflowPath)];
            allowed.Folders = [];

            using var _ = Assert.EnterMultipleScope();
            Assert.That(
                () => ask(connector, AConnectionToTheFolder(Backlog)),
                Throws.InstanceOf<WorkTrackingReadException>().With.Message.EqualTo($"Lighthouse may not read the folder '{Backlog}'. A System Admin can allow it under Settings › System › Connections."));
            Assert.That(disk.ReadFrom, Is.Empty);
        }

        private static readonly Unit[] AUnitOnEachKindOfLevel = [new Team(), new Portfolio()];

        [TestCaseSource(nameof(AUnitOnEachKindOfLevel))]
        public async Task ACard_ArrivesWithItsFieldsAndWithItsStatesAndDatesReadThroughTheListsOfTheUnit(Unit unit)
        {
            AFeatureBoardWith(
                """
                id: LH1-1
                title: Export a report
                type: Bug
                labels: [web, reports]
                parent: EP-7
                order: 007
                url: https://example.test/items/1
                status: done
                transitions:
                  - { to: next, at: 2026-11-02T09:00:00Z }
                  - { to: build, at: 2026-11-03T09:00:00+01:00 }
                  - { to: test, at: 2026-11-04T09:00:00Z }
                  - { to: done, at: 2026-11-05T09:00:00Z }
                """);
            Reading(TheWorkflowPath, unit);
            unit.StateMappings = [new StateMapping { Name = "Working", States = ["Implementation", "Verification"] }];
            unit.DoingStates = ["Working"];

            var item = await TheOnlyItemOf(unit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((item.ReferenceId, item.Name, item.Type, item.ParentReferenceId, item.Order, item.Url), Is.EqualTo(("LH1-1", "Export a report", "Bug", "EP-7", "007", "https://example.test/items/1")));
            Assert.That(item.Tags, Is.EqualTo((string[])["web", "reports"]));
            Assert.That((item.State, item.StateCategory), Is.EqualTo(("Done", StateCategories.Done)));
            Assert.That((item.CreatedDate, item.StartedDate, item.ClosedDate), Is.EqualTo((OnDay(2, 9), OnDay(3, 8), OnDay(5, 9))));
            Assert.That(item.SyncedTransitions.Select(move => (move.ToState, move.TransitionedAt)), Is.EqualTo(new[] { ("Next", OnDay(2, 9)), ("Working", OnDay(3, 8)), ("Done", OnDay(5, 9)) }));
            Assert.That(item.TransitionsAreItsWholeHistory, Is.True);
        }

        [Test]
        public async Task WhatACardLeavesOut_IsEmptyOnItsItem()
        {
            AFeatureBoardWith("id: LH1-1\ntitle: A\nstatus: next\ntransitions:\n  - { to: next, at: 2026-11-02T09:00:00Z }");

            var item = await TheOnlyItemOf(Reading(TheWorkflowPath, new Team()));

            Assert.That((item.Order, item.ParentReferenceId), Is.EqualTo((string.Empty, string.Empty)));
        }

        [Test]
        public async Task AMoveBetweenTwoRefreshes_IsKeptOnlyAsTheCardTellsIt()
        {
            AFeatureBoardWith("id: LH1-1\ntitle: A\nstatus: done\ntransitions:\n  - { to: next, at: 2026-11-02T09:00:00Z }\n  - { to: done, at: 2026-11-05T09:00:00Z }");
            var item = (await connector.GetWorkItemsForTeam(Reading(TheWorkflowPath, new Team()).OnItsConnection(), CancellationToken.None)).Single();
            var timeOfTheRefresh = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc);

            var kept = WorkItemTransitionWriter.WithSyncDeltaTransition(connector, AConnection(), item, [.. item.SyncedTransitions], "Next", timeOfTheRefresh);

            Assert.That(kept.Select(move => (move.ToState, move.TransitionedAt)), Is.EqualTo(new[] { ("Next", OnDay(2, 9)), ("Done", OnDay(5, 9)) }));
        }

        private static DateTime? OnDay(int day, int hour) => new DateTime(2026, 11, day, hour, 0, 0, DateTimeKind.Utc);

        private RepositoryInMemory AFeatureBoardWith(string cardHeader)
            => repository.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", Policies)).Add("features/cards/LH1-1.md", WithHeader(cardHeader));

        private async Task<WorkItemBase> TheOnlyItemOf(Unit unit) => unit switch
        {
            Team leafUnit => (await connector.GetWorkItemsForTeam(leafUnit.OnItsConnection(), CancellationToken.None)).Single(),
            Portfolio upperUnit => (await connector.GetFeaturesForPortfolio(upperUnit.OnItsConnection(), CancellationToken.None)).Single(),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "This test does not know the kind of unit."),
        };

        private static TUnit Reading<TUnit>(string path, TUnit unit)
            where TUnit : Unit
        {
            unit.Name = "Checkout";
            unit.StoredOn = AConnection();
            unit.DataRetrievalValue = path;
            unit.ToDoStates = ["Next"];
            unit.DoingStates = ["Implementation", "Verification"];
            unit.DoneStates = ["Done"];
            return unit;
        }

        private static string Repos => Path.Combine(Path.GetPathRoot(Environment.CurrentDirectory)!, "storage", "repos");

        private static string Backlog => Path.Combine(Repos, "backlog");

        private static WorkTrackingSystemConnection AConnectionToTheFolder(string folder)
        {
            var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode, AuthenticationMethodKey = AuthenticationMethodKeys.KanbanAsCodeFolder };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = CardRepositoryOptionNames.Folder, Value = folder });
            return connection;
        }

        private static WorkTrackingSystemConnection AConnection(string way = AuthenticationMethodKeys.KanbanAsCodeOpen)
        {
            var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode, AuthenticationMethodKey = way };
            connection.Options.AddRange(
            [
                new WorkTrackingSystemConnectionOption { Key = CardRepositoryOptionNames.Address, Value = "https://git.example.test/backlog" },
                new WorkTrackingSystemConnectionOption { Key = CardRepositoryOptionNames.AccessToken, Value = "sealed", IsSecret = true },
            ]);
            return connection;
        }
    }
}
