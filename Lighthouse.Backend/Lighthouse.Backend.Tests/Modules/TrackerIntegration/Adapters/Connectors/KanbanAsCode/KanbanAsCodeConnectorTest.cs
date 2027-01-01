using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    [TestFixture]
    public class KanbanAsCodeConnectorTest
    {
        private RepositoryInMemory repository = null!;

        private KanbanAsCodeConnector connector = null!;

        [SetUp]
        public void SetUp()
        {
            repository = new RepositoryInMemory();
            connector = new KanbanAsCodeConnector(repository, Mock.Of<ICryptoService>(crypto => crypto.Decrypt("sealed") == "the-token"));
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

            var verdict = await connector.ValidateTeamSettings(AUnitReading(path));

            Assert.That((verdict.IsValid, verdict.IsValid ? null : verdict.Message, verdict.FieldName), Is.EqualTo((refusal is null, refusal, refusal is null ? null : "DataRetrievalValue")));
        }

        [Test]
        public async Task ACard_ArrivesWithItsFieldsAndWithItsStatesAndDatesReadThroughTheListsOfTheUnit()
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
            var unit = AUnitReading(TheWorkflowPath);
            unit.Team.StateMappings = [new StateMapping { Name = "Working", States = ["Implementation", "Verification"] }];
            unit.Team.DoingStates = ["Working"];

            var item = (await connector.GetWorkItemsForTeam(unit, CancellationToken.None)).Single();

            using var _ = Assert.EnterMultipleScope();
            Assert.That((item.ReferenceId, item.Name, item.Type, item.ParentReferenceId, item.Order, item.Url), Is.EqualTo(("LH1-1", "Export a report", "Bug", "EP-7", "007", "https://example.test/items/1")));
            Assert.That(item.Tags, Is.EqualTo((string[])["web", "reports"]));
            Assert.That((item.State, item.StateCategory), Is.EqualTo(("Done", StateCategories.Done)));
            Assert.That((item.CreatedDate, item.StartedDate, item.ClosedDate), Is.EqualTo((OnDay(2, 9), OnDay(3, 8), OnDay(5, 9))));
            Assert.That(item.SyncedTransitions.Select(move => (move.ToState, move.TransitionedAt)), Is.EqualTo(new[] { ("Next", OnDay(2, 9)), ("Working", OnDay(3, 8)), ("Done", OnDay(5, 9)) }));
            Assert.That(item.TransitionsAreItsWholeHistory, Is.True);
        }

        [Test]
        public async Task ACardThatWentBackToToDo_IsNeitherStartedNorClosedAnyMore()
        {
            AFeatureBoardWith(
                """
                id: LH1-1
                title: Export a report
                status: next
                transitions:
                  - { to: build, at: 2026-11-03T09:00:00Z }
                  - { to: done, at: 2026-11-05T09:00:00Z }
                  - { to: next, at: 2026-11-06T09:00:00Z }
                """);

            var item = (await connector.GetWorkItemsForTeam(AUnitReading(TheWorkflowPath), CancellationToken.None)).Single();

            Assert.That((item.StartedDate, item.ClosedDate), Is.EqualTo(((DateTime?)null, (DateTime?)null)));
        }

        [Test]
        public async Task WhatACardLeavesOut_IsEmptyOnItsItem()
        {
            AFeatureBoardWith("id: LH1-1\ntitle: A\nstatus: next\ntransitions:\n  - { to: next, at: 2026-11-02T09:00:00Z }");

            var item = (await connector.GetWorkItemsForTeam(AUnitReading(TheWorkflowPath), CancellationToken.None)).Single();

            Assert.That((item.Order, item.ParentReferenceId), Is.EqualTo((string.Empty, string.Empty)));
        }

        [Test]
        public async Task AMoveBetweenTwoRefreshes_IsKeptOnlyAsTheCardTellsIt()
        {
            AFeatureBoardWith("id: LH1-1\ntitle: A\nstatus: done\ntransitions:\n  - { to: next, at: 2026-11-02T09:00:00Z }\n  - { to: done, at: 2026-11-05T09:00:00Z }");
            var item = (await connector.GetWorkItemsForTeam(AUnitReading(TheWorkflowPath), CancellationToken.None)).Single();
            var timeOfTheRefresh = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc);

            var kept = WorkItemTransitionWriter.WithSyncDeltaTransition(connector, AConnection(), item, [.. item.SyncedTransitions], "Next", timeOfTheRefresh);

            Assert.That(kept.Select(move => (move.ToState, move.TransitionedAt)), Is.EqualTo(new[] { ("Next", OnDay(2, 9)), ("Done", OnDay(5, 9)) }));
        }

        [Test]
        public async Task AUnitAboveTheLowestLevel_ShowsACardWithItsFieldsAndItsMovesReadThroughItsOwnLists()
        {
            AFeatureBoardWith(
                """
                id: LH1-1
                title: Reporting
                type: Theme
                labels: [web, reports]
                parent: IN-7
                order: 007
                url: https://example.test/items/1
                status: test
                transitions:
                  - { to: next, at: 2026-11-02T09:00:00Z }
                  - { to: build, at: 2026-11-03T09:00:00Z }
                  - { to: test, at: 2026-11-04T09:00:00Z }
                """);
            var unit = new Portfolio
            {
                StoredOn = AConnection(),
                DataRetrievalValue = TheWorkflowPath,
                ToDoStates = ["Next"],
                DoingStates = ["Working"],
                StateMappings = [new StateMapping { Name = "Working", States = ["Implementation", "Verification"] }],
            };

            var item = (await connector.GetFeaturesForPortfolio(unit.OnItsConnection(), CancellationToken.None)).Single();

            using var _ = Assert.EnterMultipleScope();
            Assert.That((item.ReferenceId, item.Name, item.Type, item.ParentReferenceId, item.Order, item.Url), Is.EqualTo(("LH1-1", "Reporting", "Theme", "IN-7", "007", "https://example.test/items/1")));
            Assert.That(item.Tags, Is.EqualTo((string[])["web", "reports"]));
            Assert.That((item.State, item.StateCategory, item.CreatedDate, item.StartedDate), Is.EqualTo(("Working", StateCategories.Doing, OnDay(2, 9), OnDay(3, 9))));
            Assert.That(item.SyncedTransitions.Select(move => (move.ToState, move.TransitionedAt)), Is.EqualTo(new[] { ("Next", OnDay(2, 9)), ("Working", OnDay(3, 9)) }));
            Assert.That(item.TransitionsAreItsWholeHistory, Is.True);
        }

        private static DateTime? OnDay(int day, int hour) => new DateTime(2026, 11, day, hour, 0, 0, DateTimeKind.Utc);

        private RepositoryInMemory AFeatureBoardWith(string cardHeader)
            => repository.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", Policies)).Add("features/cards/LH1-1.md", WithHeader(cardHeader));

        private static TeamOnItsConnection AUnitReading(string path)
            => new Team
            {
                Name = "Checkout",
                StoredOn = AConnection(),
                DataRetrievalValue = path,
                ToDoStates = ["Next"],
                DoingStates = ["Implementation", "Verification"],
                DoneStates = ["Done"],
            }.OnItsConnection();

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
