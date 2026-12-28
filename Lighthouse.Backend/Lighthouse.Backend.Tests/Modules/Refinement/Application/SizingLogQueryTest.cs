using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Refinement.Application
{
    [TestFixture]
    public class SizingLogQueryTest
    {
        private const int TeamId = 12;

        private static readonly string[] OnlyGr1 = ["GR-1"];

        private static readonly bool[] OnlyMosLatestCommentIsOpen = [false, true, false, false];

        private static readonly DateTime VotedAt = new(2026, 10, 3, 9, 0, 0, DateTimeKind.Utc);

        private Mock<IUnitReader> unitReaderMock;

        private Mock<ISizingLogRepository> sizingLogMock;

        private List<WorkItem> workItems;

        private SizingLogQuery logQuery;

        private RefinementSettingsHeldInMemory refinementSettings = new();

        [SetUp]
        public void SetUp()
        {
            refinementSettings = new();
            unitReaderMock = new Mock<IUnitReader>();
            workItems = [];
            sizingLogMock = new Mock<ISizingLogRepository>();
            sizingLogMock
                .Setup(log => log.ReadForTeam(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(Enumerable.Empty<SizingLogEntry>());

            var workItemRepositoryMock = new Mock<IWorkItemRepository>();
            workItemRepositoryMock
                .Setup(repository => repository.ItemsOfTeam(It.IsAny<int>()))
                .Returns(() => workItems.ToList());

            logQuery = new SizingLogQuery(
                unitReaderMock.Object,
                refinementSettings,
                new RefinementList(workItemRepositoryMock.Object, refinementSettings),
                sizingLogMock.Object,
                new VoterIdentityResolver(Mock.Of<IAuthModeResolver>(resolver => resolver.Resolve() == new RuntimeAuthStatus { Mode = AuthMode.Disabled }), Mock.Of<IHttpContextAccessor>()));
        }

        [Test]
        public void TheLogOfAWorkItemReadsOldestFirstAndMarksOnlyTheReadersOwnEntries()
        {
            const string anaBrowserKey = "ana-browser-keeps-this-voter-key-x";
            var anaKey = SizingLogEntry.SelfDeclaredVoterKeyOf(anaBrowserKey);
            GivenTheTeamRefinesGr1();
            var recordedWithoutAKind = new DateTime(2026, 10, 3, 9, 15, 0, DateTimeKind.Unspecified);
            sizingLogMock
                .Setup(log => log.ReadForTeam(TeamId, It.Is<IReadOnlyCollection<string>>(references => references.SequenceEqual(OnlyGr1))))
                .Returns(
                [
                    VoteOn("GR-1", 3, anaKey, SizingAnswer.YesBut, "only if the export moves out"),
                    VoteOn("GR-1", 1, "self:jonas", SizingAnswer.Yes),
                    CommentOn("GR-1", 2, "self:mo", "Which API version?", recordedWithoutAKind),
                ]);

            var log = logQuery.LogOf(TeamId, "GR-1", anaBrowserKey);

            Assert.That(log?.Entries, Is.EqualTo(new[]
            {
                new SizingLogLine(SizingEntryKind.Vote, SizingAnswer.Yes, null, "self:jonas", SizingChannel.Web, VotedAt, false, false),
                new SizingLogLine(SizingEntryKind.Comment, null, "Which API version?", "self:mo", SizingChannel.Cli, DateTime.SpecifyKind(recordedWithoutAKind, DateTimeKind.Utc), false, true),
                new SizingLogLine(SizingEntryKind.Vote, SizingAnswer.YesBut, "only if the export moves out", anaKey, SizingChannel.Web, VotedAt, true, false),
            }));
        }

        [Test]
        public void TheLogSaysWhenEachEntryWasRecordedAsAUtcInstant()
        {
            GivenTheTeamRefinesGr1();
            sizingLogMock
                .Setup(log => log.ReadForTeam(TeamId, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns([CommentOn("GR-1", 1, "self:mo", "Why?", new DateTime(2026, 10, 3, 9, 15, 0, DateTimeKind.Unspecified))]);

            var log = logQuery.LogOf(TeamId, "GR-1", null);

            Assert.That(log?.Entries.Select(entry => entry.RecordedAt.Kind), Has.All.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public void WithoutAReaderKeyNoEntryIsTheReaders()
        {
            GivenTheTeamRefinesGr1();
            sizingLogMock
                .Setup(log => log.ReadForTeam(TeamId, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns([VoteOn("GR-1", 1, "self:jonas", SizingAnswer.Yes)]);

            var log = logQuery.LogOf(TeamId, "GR-1", null);

            Assert.That(log?.Entries.Select(entry => entry.IsMine), Has.All.False);
        }

        [Test]
        public void OnlyTheAskersLatestCommentIsMarkedAsTheOpenQuestionUntilTheyVote()
        {
            GivenTheTeamRefinesGr1();
            var askedAt = new DateTime(2026, 10, 3, 9, 15, 0, DateTimeKind.Utc);
            sizingLogMock
                .Setup(log => log.ReadForTeam(TeamId, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns(
                [
                    CommentOn("GR-1", 1, "self:mo", "Which API version?", askedAt),
                    CommentOn("GR-1", 2, "self:mo", "And which client?", askedAt),
                    CommentOn("GR-1", 3, "self:jonas", "Is the export in scope?", askedAt),
                    VoteOn("GR-1", 4, "self:jonas", SizingAnswer.Yes),
                ]);

            var log = logQuery.LogOf(TeamId, "GR-1", null);

            Assert.That(log?.Entries.Select(entry => entry.IsOpenQuestion), Is.EqualTo(OnlyMosLatestCommentIsOpen));
        }

        [TestCase("GR-2")]
        [TestCase("GR-999")]
        public void AWorkItemOutsideTheTeamsRefinementHasNoLog(string workItem)
        {
            GivenTheTeamRefinesGr1();
            workItems.Add(new WorkItem { TeamId = TeamId, ReferenceId = "GR-2", State = "Implementation", Order = "2" });

            var log = logQuery.LogOf(TeamId, workItem, null);

            Assert.That(log, Is.Null);
        }

        [Test]
        public void AnUnknownTeamOrOneThatDoesNotRefineHasNoLog()
        {
            var unknown = logQuery.LogOf(TeamId, "GR-1", null);
            GivenTheTeam(new Team { Id = TeamId });
            var notRefining = logQuery.LogOf(TeamId, "GR-1", null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unknown, Is.Null);
                Assert.That(notRefining, Is.Null);
            }
        }

        private static SizingLogEntry CommentOn(string workItemReference, int id, string voterKey, string comment, DateTime recordedAt) => new()
        {
            Id = id,
            TeamId = TeamId,
            WorkItemReferenceId = workItemReference,
            Kind = SizingEntryKind.Comment,
            Comment = comment,
            VoterKey = voterKey,
            VoterDisplayName = voterKey,
            RecordedAt = recordedAt,
            Channel = SizingChannel.Cli,
            YardstickSource = YardstickSource.CycleTimeFallback,
        };

        private void GivenTheTeamRefinesGr1()
        {
            refinementSettings.Keep(TeamId, new RefinementSettings { States = [new RefinementStateSetting { State = "Backlog" }] });
            GivenTheTeam(new Team { Id = TeamId });
            workItems.Add(new WorkItem { TeamId = TeamId, ReferenceId = "GR-1", State = "Backlog", Order = "1" });
        }

        private static SizingLogEntry VoteOn(string workItemReference, int id, string voterKey, SizingAnswer answer, string? comment = null) => new()
        {
            Id = id,
            TeamId = TeamId,
            WorkItemReferenceId = workItemReference,
            Kind = SizingEntryKind.Vote,
            Answer = answer,
            Comment = comment,
            VoterKey = voterKey,
            VoterDisplayName = voterKey,
            RecordedAt = VotedAt,
            Channel = SizingChannel.Web,
            YardstickSource = YardstickSource.CycleTimeFallback,
        };

        private void GivenTheTeam(Team team)
            => unitReaderMock.Setup(repository => repository.FindTeam(TeamId)).Returns(team);
    }
}
