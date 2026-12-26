using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    public class RefreshLogServiceTest
    {
        private Mock<IRefreshLogStore> storeMock;
        private Mock<IAppSettingService> appSettingServiceMock;
        private Mock<IUnitReader> unitReaderMock;
        private List<Team> storedTeams;
        private List<Portfolio> storedPortfolios;
        private Mock<ILogger<RefreshLogService>> loggerMock;

        [SetUp]
        public void Setup()
        {
            storeMock = new Mock<IRefreshLogStore>();
            appSettingServiceMock = new Mock<IAppSettingService>();
            appSettingServiceMock.Setup(x => x.GetRefreshLogRetentionRuns()).Returns(30);
            storedTeams = [];
            storedPortfolios = [];
            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(x => x.AllUnitNamesAndCutoffs()).Returns(() =>
            [
                .. storedTeams.Select(team => new UnitNameAndCutoff(UnitId.ForTeam(team.Id), team.Name, 0)),
                .. storedPortfolios.Select(portfolio => new UnitNameAndCutoff(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, 0)),
            ]);
            loggerMock = new Mock<ILogger<RefreshLogService>>();
        }

        [Test]
        public async Task LogRefreshAsync_AddsEntryAndSaves()
        {
            storeMock.Setup(r => r.HistoryOf(RefreshType.Team, 1))
                .Returns([]);

            var service = CreateSubject();
            var entry = CreateEntry(1, RefreshType.Team, 1);

            await service.LogRefreshAsync(entry);

            storeMock.Verify(r => r.Add(entry), Times.Once);
            storeMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task LogRefreshAsync_PrunesToRetentionLimit()
        {
            const int retention = 3;
            appSettingServiceMock.Setup(x => x.GetRefreshLogRetentionRuns()).Returns(retention);

            var existing = Enumerable.Range(1, retention + 2)
                .Select(i => CreateEntry(i, RefreshType.Team, 1, DateTime.UtcNow.AddMinutes(-i)))
                .ToList();

            storeMock.Setup(r => r.HistoryOf(RefreshType.Team, 1))
                .Returns(existing);

            var service = CreateSubject();
            var newEntry = CreateEntry(0, RefreshType.Team, 1);

            await service.LogRefreshAsync(newEntry);

            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Exactly(2));
            storeMock.Verify(r => r.Save(), Times.Exactly(2), "Once for the new entry and once for the pruned ones.");
        }

        [Test]
        public async Task LogRefreshAsync_NoExcess_DoesNotRemoveAnything()
        {
            storeMock.Setup(r => r.HistoryOf(RefreshType.Team, 1))
                .Returns([]);

            var service = CreateSubject();
            var entry = CreateEntry(1, RefreshType.Team, 1);

            await service.LogRefreshAsync(entry);

            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Never);
        }

        [Test]
        public async Task LogRefreshAsync_DoesNotPruneEntriesForDifferentEntity()
        {
            const int retention = 2;
            appSettingServiceMock.Setup(x => x.GetRefreshLogRetentionRuns()).Returns(retention);

            var existingForOtherEntity = Enumerable.Range(1, 5)
                .Select(i => CreateEntry(i, RefreshType.Team, entityId: 99, DateTime.UtcNow.AddMinutes(-i)))
                .ToList();

            storeMock.Setup(r => r.HistoryOf(RefreshType.Team, 1))
                .Returns([]);

            var service = CreateSubject();
            var entry = CreateEntry(0, RefreshType.Team, entityId: 1);

            await service.LogRefreshAsync(entry);

            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Never);
        }

        [Test]
        public async Task LogRefreshAsync_MoreCheapRunsThanKept_KeepsTheNewestRunThatRecordedFindings()
        {
            const int retention = 3;
            appSettingServiceMock.Setup(x => x.GetRefreshLogRetentionRuns()).Returns(retention);

            var fullRun = CreateEntry(1, RefreshType.Portfolio, 1, DateTime.UtcNow.AddMinutes(-60));
            fullRun.Findings = [ANamedLinkMatchedNothingFinding()];
            var cheapRuns = CheapRunsAfter(fullRun, retention + 2);
            var history = cheapRuns.Prepend(fullRun).ToList();

            storeMock.Setup(r => r.HistoryOf(RefreshType.Portfolio, 1))
                .Returns([.. history.AsEnumerable().Reverse()]);

            var service = CreateSubject();

            await service.LogRefreshAsync(cheapRuns[^1]);

            storeMock.Verify(r => r.Remove(fullRun), Times.Never);
            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Exactly(2));
        }

        [Test]
        public async Task LogRefreshAsync_NewerFullRunFoundNothing_PrunesTheOlderRunsFindings()
        {
            const int retention = 3;
            appSettingServiceMock.Setup(x => x.GetRefreshLogRetentionRuns()).Returns(retention);

            var olderFullRun = CreateEntry(1, RefreshType.Portfolio, 1, DateTime.UtcNow.AddMinutes(-90));
            olderFullRun.Findings = [ANamedLinkMatchedNothingFinding()];
            var newerFullRun = CreateEntry(2, RefreshType.Portfolio, 1, DateTime.UtcNow.AddMinutes(-60));
            newerFullRun.Findings = [];
            var cheapRuns = CheapRunsAfter(newerFullRun, retention + 1);
            var history = cheapRuns.Prepend(newerFullRun).Prepend(olderFullRun).ToList();

            storeMock.Setup(r => r.HistoryOf(RefreshType.Portfolio, 1))
                .Returns([.. history.AsEnumerable().Reverse()]);

            var service = CreateSubject();

            await service.LogRefreshAsync(cheapRuns[^1]);

            storeMock.Verify(r => r.Remove(newerFullRun), Times.Never);
            storeMock.Verify(r => r.Remove(olderFullRun), Times.Once);
            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Exactly(2));
        }

        [Test]
        public async Task LogRefreshAsync_RunsRecordedAtTheSameInstant_PrunesTheOneWrittenFirst()
        {
            const int retention = 2;
            appSettingServiceMock.Setup(x => x.GetRefreshLogRetentionRuns()).Returns(retention);

            var sameInstant = DateTime.UtcNow.AddMinutes(-10);
            var writtenFirst = CreateEntry(1, RefreshType.Portfolio, 1, sameInstant);
            var writtenSecond = CreateEntry(2, RefreshType.Portfolio, 1, sameInstant);
            var writtenLast = CreateEntry(3, RefreshType.Portfolio, 1, sameInstant);

            storeMock.Setup(r => r.HistoryOf(RefreshType.Portfolio, 1))
                .Returns([writtenLast, writtenSecond, writtenFirst]);

            var service = CreateSubject();

            await service.LogRefreshAsync(writtenLast);

            storeMock.Verify(r => r.Remove(writtenFirst), Times.Once);
            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Once);
        }

        [Test]
        public void GetRefreshLogs_ReturnsLogsOrderedByExecutedAtDescending()
        {
            var older = CreateEntry(1, RefreshType.Team, 1, DateTime.UtcNow.AddMinutes(-60));
            var newer = CreateEntry(2, RefreshType.Portfolio, 2, DateTime.UtcNow.AddMinutes(-5));
            storeMock.Setup(r => r.GetAll()).Returns(new List<RefreshLog> { older, newer });

            var service = CreateSubject();

            var result = service.GetRefreshLogs().ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result[0].Id, Is.EqualTo(2));
                Assert.That(result[1].Id, Is.EqualTo(1));
            }
        }

        private RefreshLogService CreateSubject()
        {
            return new RefreshLogService(storeMock.Object, appSettingServiceMock.Object, unitReaderMock.Object, loggerMock.Object);
        }

        [Test]
        public async Task RemoveRefreshLogsForEntity_RemovesMatchingTeamLogs()
        {
            var teamLog1 = CreateEntry(1, RefreshType.Team, 5);
            var teamLog2 = CreateEntry(2, RefreshType.Team, 5);
            var otherLog = CreateEntry(3, RefreshType.Portfolio, 5);

            storeMock.Setup(r => r.AllOf(It.IsAny<RefreshType>(), It.IsAny<int>()))
                .Returns((RefreshType type, int entityId) =>
                    new List<RefreshLog> { teamLog1, teamLog2, otherLog }.Where(entry => entry.Type == type && entry.EntityId == entityId).ToList());

            var service = CreateSubject();

            await service.RemoveRefreshLogsForEntity(RefreshType.Team, 5);

            storeMock.Verify(r => r.Remove(teamLog1), Times.Once);
            storeMock.Verify(r => r.Remove(teamLog2), Times.Once);
            storeMock.Verify(r => r.Remove(otherLog), Times.Never);
            storeMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task RemoveRefreshLogsForEntity_RemovesMatchingPortfolioLogs()
        {
            var portfolioLog = CreateEntry(1, RefreshType.Portfolio, 7);
            var teamLog = CreateEntry(2, RefreshType.Team, 7);

            storeMock.Setup(r => r.AllOf(It.IsAny<RefreshType>(), It.IsAny<int>()))
                .Returns((RefreshType type, int entityId) =>
                    new List<RefreshLog> { portfolioLog, teamLog }.Where(entry => entry.Type == type && entry.EntityId == entityId).ToList());

            var service = CreateSubject();

            await service.RemoveRefreshLogsForEntity(RefreshType.Portfolio, 7);

            storeMock.Verify(r => r.Remove(portfolioLog), Times.Once);
            storeMock.Verify(r => r.Remove(teamLog), Times.Never);
            storeMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task RemoveRefreshLogsForEntity_OverlappingIds_DoesNotCrossDelete()
        {
            var teamLog = CreateEntry(1, RefreshType.Team, 10);
            var portfolioLog = CreateEntry(2, RefreshType.Portfolio, 10);

            storeMock.Setup(r => r.AllOf(It.IsAny<RefreshType>(), It.IsAny<int>()))
                .Returns((RefreshType type, int entityId) =>
                    new List<RefreshLog> { teamLog, portfolioLog }.Where(entry => entry.Type == type && entry.EntityId == entityId).ToList());

            var service = CreateSubject();

            await service.RemoveRefreshLogsForEntity(RefreshType.Team, 10);

            storeMock.Verify(r => r.Remove(teamLog), Times.Once);
            storeMock.Verify(r => r.Remove(portfolioLog), Times.Never);
        }

        [Test]
        public async Task RemoveRefreshLogsForEntity_NoMatchingLogs_DoesNotSave()
        {
            storeMock.Setup(r => r.AllOf(RefreshType.Team, 99))
                .Returns([]);

            var service = CreateSubject();

            await service.RemoveRefreshLogsForEntity(RefreshType.Team, 99);

            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Never);
            storeMock.Verify(r => r.Save(), Times.Never);
        }

        [Test]
        public async Task RemoveOrphanedRefreshLogs_RemovesLogsForDeletedTeams()
        {
            var existingTeam = new Team { Id = 1, Name = "Existing" };
            storedTeams = [.. new[] { existingTeam }];
            storedPortfolios = [.. Array.Empty<Portfolio>()];

            var validLog = CreateEntry(1, RefreshType.Team, 1);
            var orphanLog = CreateEntry(2, RefreshType.Team, 99);

            storeMock.Setup(r => r.GetAll()).Returns(new List<RefreshLog> { validLog, orphanLog });

            var service = CreateSubject();

            await service.RemoveOrphanedRefreshLogs();

            storeMock.Verify(r => r.Remove(orphanLog), Times.Once);
            storeMock.Verify(r => r.Remove(validLog), Times.Never);
            storeMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task RemoveOrphanedRefreshLogs_RemovesLogsForDeletedPortfolios()
        {
            storedTeams = [.. Array.Empty<Team>()];
            var existingPortfolio = new Portfolio { Id = 2, Name = "Existing" };
            storedPortfolios = [.. new[] { existingPortfolio }];

            var validLog = CreateEntry(1, RefreshType.Portfolio, 2);
            var orphanLog = CreateEntry(2, RefreshType.Portfolio, 88);

            storeMock.Setup(r => r.GetAll()).Returns(new List<RefreshLog> { validLog, orphanLog });

            var service = CreateSubject();

            await service.RemoveOrphanedRefreshLogs();

            storeMock.Verify(r => r.Remove(orphanLog), Times.Once);
            storeMock.Verify(r => r.Remove(validLog), Times.Never);
            storeMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task RemoveOrphanedRefreshLogs_OverlappingIds_DoesNotCrossDelete()
        {
            var existingTeam = new Team { Id = 5, Name = "Team5" };
            storedTeams = [.. new[] { existingTeam }];
            storedPortfolios = [.. Array.Empty<Portfolio>()];

            var teamLog = CreateEntry(1, RefreshType.Team, 5);
            var portfolioLog = CreateEntry(2, RefreshType.Portfolio, 5);

            storeMock.Setup(r => r.GetAll()).Returns(new List<RefreshLog> { teamLog, portfolioLog });

            var service = CreateSubject();

            await service.RemoveOrphanedRefreshLogs();

            storeMock.Verify(r => r.Remove(teamLog), Times.Never);
            storeMock.Verify(r => r.Remove(portfolioLog), Times.Once);
            storeMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task RemoveOrphanedRefreshLogs_NoOrphans_DoesNotSave()
        {
            var existingTeam = new Team { Id = 1, Name = "Team1" };
            storedTeams = [.. new[] { existingTeam }];
            storedPortfolios = [.. Array.Empty<Portfolio>()];

            var validLog = CreateEntry(1, RefreshType.Team, 1);
            storeMock.Setup(r => r.GetAll()).Returns(new List<RefreshLog> { validLog });

            var service = CreateSubject();

            await service.RemoveOrphanedRefreshLogs();

            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Never);
            storeMock.Verify(r => r.Save(), Times.Never);
        }

        [Test]
        public async Task RemoveOrphanedRefreshLogs_IsIdempotent()
        {
            storedTeams = [.. Array.Empty<Team>()];
            storedPortfolios = [.. Array.Empty<Portfolio>()];

            var orphanLog = CreateEntry(1, RefreshType.Team, 1);
            storeMock.Setup(r => r.GetAll()).Returns(new List<RefreshLog> { orphanLog });

            var service = CreateSubject();

            await service.RemoveOrphanedRefreshLogs();

            storeMock.Verify(r => r.Remove(orphanLog), Times.Once);

            // Simulate second run where no logs remain
            storeMock.Setup(r => r.GetAll()).Returns([]);

            await service.RemoveOrphanedRefreshLogs();

            // Still only one removal total from the first run
            storeMock.Verify(r => r.Remove(It.IsAny<RefreshLog>()), Times.Once);
        }

        private static RefreshFinding ANamedLinkMatchedNothingFinding()
            => new(RefreshFindingKind.NamedLinkMatchedNothing, RefreshFindingSetting.DependencyField, "depends on", ["relates to"]);

        private static List<RefreshLog> CheapRunsAfter(RefreshLog fullRun, int count)
            => [.. Enumerable.Range(1, count)
                .Select(i => CreateEntry(fullRun.Id + i, fullRun.Type, fullRun.EntityId, fullRun.ExecutedAt.AddMinutes(i)))];

        private static RefreshLog CreateEntry(int id, RefreshType type, int entityId, DateTime? executedAt = null)
        {
            return new RefreshLog
            {
                Id = id,
                Type = type,
                EntityId = entityId,
                EntityName = $"Entity{entityId}",
                ItemCount = 5,
                DurationMs = 100,
                ExecutedAt = executedAt ?? DateTime.UtcNow,
                Success = true
            };
        }
    }
}
