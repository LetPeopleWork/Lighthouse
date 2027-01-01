using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using static Lighthouse.Backend.Tests.Modules.WorkItems.Application.CardsThatChange;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// What a unit on a level above the lowest holds after its card files changed. An item that leaves takes its history, its
    /// place in a Delivery and the link to the work below it along, so it leaves only when its card is known to be gone or in a
    /// state the unit does not list.
    /// </summary>
    [TestFixture]
    public class WhatALevelAboveKeepsTest
    {
        [Test]
        public void AnItemOfALevelAboveLeavesOnlyWhenItsCardIsKnownToBeGone_AndTheSameRefreshAgainChangesNothing()
        {
            AreKeptAsTheyShouldBy(AUnitAboveTheLowestLevel);
        }

        private static UnitReadingThem AUnitAboveTheLowestLevel(CardsThatChange cards)
        {
            var unit = ReadingThem(new Portfolio()).OnItsConnection();
            var stored = new List<Feature>();
            var refresh = new WorkItemRefreshTestBuilder()
                .WithConnector(new KanbanAsCodeConnector(cards.Files, Mock.Of<ICardFolderReader>(), new AllowedCardFolders(Mock.Of<IAllowedFolders>(), Mock.Of<ICardFolderReader>()), Mock.Of<ICryptoService>()))
                .WithFeatureRepository(ItemsInMemory(stored))
                .BuildPortfolioRefresh();

            return new UnitReadingThem(
                () => refresh.UpdateFeaturesForPortfolio(unit).GetAwaiter().GetResult(),
                () => stored.Where(item => item.UpperUnits.Contains(unit.Portfolio)));
        }

        private static IFeatureRepository ItemsInMemory(List<Feature> stored)
        {
            var items = new Mock<IFeatureRepository>();
            items.AnswersPortfolioReadsFrom(() => stored);
            items.Setup(repository => repository.GetAll()).Returns(() => stored);
            items.Setup(repository => repository.FeatureWithReferenceId(It.IsAny<string>())).Returns((string id) => stored.SingleOrDefault(item => item.ReferenceId == id));
            items.Setup(repository => repository.Add(It.IsAny<Feature>())).Callback((Feature item) =>
            {
                item.Id = stored.Count + 1;
                stored.Add(item);
            });
            return items.Object;
        }
    }
}
