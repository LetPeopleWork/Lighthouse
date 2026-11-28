using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    public class UnitLifecycleServiceTest
    {
        private static readonly string[] SavedThenAnnouncedTeam7 = ["saved", "published created Team 7"];

        private Mock<IRepository<Team>> teamRepositoryMock;
        private Mock<IPortfolioRepository> portfolioRepositoryMock;
        private Mock<IUpdateQueueService> updateQueueServiceMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private Mock<IServiceProvider> queuedWork;
        private CancellationToken queueTokenSeen;

        [SetUp]
        public void Setup()
        {
            teamRepositoryMock = new Mock<IRepository<Team>>();
            portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            portfolioRepositoryMock.Setup(x => x.GetPortfolioIdsForTeam(It.IsAny<int>())).Returns([]);
            portfolioRepositoryMock.Setup(x => x.GetAll()).Returns([]);
            updateQueueServiceMock = new Mock<IUpdateQueueService>();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            queueTokenSeen = CancellationToken.None;

            queuedWork = new Mock<IServiceProvider>();
            queuedWork.Setup(x => x.GetService(typeof(IRepository<Team>))).Returns(teamRepositoryMock.Object);
            queuedWork.Setup(x => x.GetService(typeof(IRepository<Portfolio>))).Returns(Mock.Of<IRepository<Portfolio>>());
            queuedWork.Setup(x => x.GetService(typeof(IDomainEventDispatcher))).Returns(domainEventDispatcherMock.Object);

            updateQueueServiceMock
                .Setup(x => x.EnqueueAndAwaitAsync(It.IsAny<UpdateType>(), It.IsAny<int>(), It.IsAny<Func<IServiceProvider, Task>>(), It.IsAny<CancellationToken>()))
                .Returns((UpdateType _, int _, Func<IServiceProvider, Task> queued, CancellationToken token) =>
                {
                    queueTokenSeen = token;
                    return queued(queuedWork.Object);
                });
        }

        [Test]
        public async Task CreateTeam_AddsAndSavesTheTeam_AndAnswersItsUnit()
        {
            var team = new Team { Name = "New Team" };
            teamRepositoryMock.Setup(x => x.Save()).Callback(() => team.Id = 7).Returns(Task.CompletedTask);

            var outcome = await CreateSubject().CreateTeam(team, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                teamRepositoryMock.Verify(x => x.Add(team), Times.Once);
                teamRepositoryMock.Verify(x => x.Save(), Times.Once);
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(new UnitId("Team", 7))));
            }
        }

        [Test]
        public async Task CreateTeam_AnnouncesTheUnitOnceItIsSaved()
        {
            using var aborted = new CancellationTokenSource();
            var team = new Team { Name = "New Team" };
            var whatHappened = new List<string>();
            teamRepositoryMock.Setup(x => x.Save()).Callback(() => { team.Id = 7; whatHappened.Add("saved"); }).Returns(Task.CompletedTask);

            await new UnitLifecycleService(teamRepositoryMock.Object, portfolioRepositoryMock.Object, updateQueueServiceMock.Object, new RecordingDispatcher(whatHappened))
                .CreateTeam(team, aborted.Token);

            Assert.That(whatHappened, Is.EqualTo(SavedThenAnnouncedTeam7),
                "Creating a Team did not save it and then announce its unit once, in that order. The new Team has its number only once it is saved, and a reaction to the announcement must find it stored.");
        }

        [Test]
        public async Task CreatePortfolio_AddsAndSavesThePortfolio_AndAnswersItsUnit()
        {
            var portfolio = new Portfolio { Name = "New Portfolio" };
            portfolioRepositoryMock.Setup(x => x.Save()).Callback(() => portfolio.Id = 9).Returns(Task.CompletedTask);

            var outcome = await CreateSubject().CreatePortfolio(portfolio, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                portfolioRepositoryMock.Verify(x => x.Add(portfolio), Times.Once);
                portfolioRepositoryMock.Verify(x => x.Save(), Times.Once);
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(new UnitId("Portfolio", 9))));
                domainEventDispatcherMock.Verify(x => x.PublishAsync(new UnitCreated(UnitId.ForPortfolio(9)), CancellationToken.None), Times.Once);
            }
        }

        [Test]
        public async Task Delete_ATeam_RemovesItAndSaves()
        {
            const int teamId = 12;

            await CreateSubject().Delete(UnitId.ForTeam(teamId), CancellationToken.None);

            teamRepositoryMock.Verify(x => x.Remove(teamId));
            teamRepositoryMock.Verify(x => x.Save());
        }

        [Test]
        public async Task Delete_ATeam_PublishesUnitDeletedUnderTheCallersToken()
        {
            const int teamId = 12;
            using var aborted = new CancellationTokenSource();

            await CreateSubject().Delete(UnitId.ForTeam(teamId), aborted.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(queueTokenSeen, Is.EqualTo(aborted.Token), "The queued delete must stop when the caller goes away.");
                domainEventDispatcherMock.Verify(
                    x => x.PublishAsync(It.Is<UnitDeleted>(e => e.Unit == UnitId.ForTeam(teamId)), aborted.Token),
                    Times.Once);
            }
        }

        [Test]
        public async Task Delete_ATeamThatWorksFeaturesOfAPortfolio_PublishesUnitDeletedReferredToByThatPortfolio()
        {
            const int teamId = 42;

            // The team reaches this portfolio only through the features it works on, and does not own it.
            // Deleting a team used to read the affected portfolios from a stored team-to-portfolio relation
            // that nothing deliberately maintained, so a portfolio like this one was left with stale numbers.
            var workedPortfolio = new Portfolio { Id = 1, Name = "Portfolio A" };
            var unrelatedPortfolio = new Portfolio { Id = 2, Name = "Portfolio B" };
            portfolioRepositoryMock.Setup(x => x.GetPortfolioIdsForTeam(teamId)).Returns([workedPortfolio.Id]);
            portfolioRepositoryMock.Setup(x => x.GetAll()).Returns([workedPortfolio, unrelatedPortfolio]);

            await CreateSubject().Delete(UnitId.ForTeam(teamId), CancellationToken.None);

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<UnitDeleted>(e => e.Unit == UnitId.ForTeam(teamId) && e.UnitsThatReferencedIt.SequenceEqual(new[] { UnitId.ForPortfolio(workedPortfolio.Id) })),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task Delete_ATeamThatOwnsAndWorksPortfolios_PublishesEveryAffectedPortfolioIdOnce()
        {
            const int teamId = 42;

            var ownedAndWorked = new Portfolio { Id = 1, Name = "Owned And Worked", OwningTeamId = teamId };
            var ownedOnly = new Portfolio { Id = 2, Name = "Owned Only", OwningTeamId = teamId };
            var workedOnly = new Portfolio { Id = 3, Name = "Worked Only" };
            var unrelated = new Portfolio { Id = 4, Name = "Unrelated" };
            portfolioRepositoryMock.Setup(x => x.GetPortfolioIdsForTeam(teamId)).Returns([ownedAndWorked.Id, workedOnly.Id]);
            portfolioRepositoryMock.Setup(x => x.GetAll()).Returns([ownedAndWorked, ownedOnly, workedOnly, unrelated]);

            await CreateSubject().Delete(UnitId.ForTeam(teamId), CancellationToken.None);

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<UnitDeleted>(e => e.UnitsThatReferencedIt.Select(unit => unit.Number).Order().SequenceEqual(new[] { ownedAndWorked.Id, ownedOnly.Id, workedOnly.Id })),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task Delete_APortfolio_RemovesItSavesAndThenPublishesUnitDeleted()
        {
            const int portfolioId = 12;
            var whatHappened = new List<string>();
            var portfolios = new Mock<IRepository<Portfolio>>();
            portfolios.Setup(x => x.Remove(It.IsAny<int>())).Callback((int id) => whatHappened.Add($"removed {id}"));
            portfolios.Setup(x => x.Save()).Callback(() => whatHappened.Add("saved")).Returns(Task.CompletedTask);
            queuedWork.Setup(x => x.GetService(typeof(IRepository<Portfolio>))).Returns(portfolios.Object);
            queuedWork.Setup(x => x.GetService(typeof(IDomainEventDispatcher))).Returns(new RecordingDispatcher(whatHappened));
            portfolioRepositoryMock.Setup(x => x.Exists(portfolioId)).Returns(true);

            await CreateSubject().Delete(UnitId.ForPortfolio(portfolioId), CancellationToken.None);

            Assert.That(whatHappened, Is.EqualTo(new[] { $"removed {portfolioId}", "saved", $"published deleted Portfolio {portfolioId}" }),
                "Deleting a Portfolio did not remove it, save, and then publish UnitDeleted for that Portfolio, in that order. " +
                "Work Items cleans up the Features the deletion leaves in no Portfolio only when it hears of the deletion, and only after the save does the store show the Portfolio gone; " +
                "without the event those Features stay on the Team's Features tab until the next refresh or start. " +
                "Publish UnitDeleted with the Portfolio's unit through the domain event dispatcher in the queued delete, after the save.");
        }

        [Test]
        public async Task Delete_APortfolio_QueuesTheDeleteAndPublishesUnitDeletedUnderTheCallersToken()
        {
            const int portfolioId = 12;
            using var aborted = new CancellationTokenSource();
            portfolioRepositoryMock.Setup(x => x.Exists(portfolioId)).Returns(true);

            await CreateSubject().Delete(UnitId.ForPortfolio(portfolioId), aborted.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(queueTokenSeen, Is.EqualTo(aborted.Token), "The queued delete must stop when the caller goes away.");
                domainEventDispatcherMock.Verify(x => x.PublishAsync(It.Is<UnitDeleted>(e => e.Unit == UnitId.ForPortfolio(portfolioId)), aborted.Token), Times.Once);
            }
        }

        private UnitLifecycleService CreateSubject()
            => new(teamRepositoryMock.Object, portfolioRepositoryMock.Object, updateQueueServiceMock.Object, domainEventDispatcherMock.Object);

        private sealed class RecordingDispatcher(List<string> whatHappened) : IDomainEventDispatcher
        {
            public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : IDomainEvent
            {
                whatHappened.Add(domainEvent switch
                {
                    UnitDeleted deleted => $"published deleted {deleted.Unit.Level} {deleted.Unit.Number}",
                    UnitCreated created => $"published created {created.Unit.Level} {created.Unit.Number}",
                    _ => $"published {typeof(TEvent).Name}",
                });
                return Task.CompletedTask;
            }
        }
    }
}
