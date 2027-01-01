using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Team and portfolio repositories for tests that build the unit reader without a database. Each double answers
    /// the reads the unit reader names from a list the test holds, the way the repository answers them from its
    /// table, and answers nothing until the test gives it units.
    /// </summary>
    public static class UnitRepositoryDoubles
    {
        private static readonly LighthouseAppContext? NoDatabase = null;

        public static Mock<TeamRepository> Teams()
        {
            var teams = new Mock<TeamRepository>(MockBehavior.Default, NoDatabase, NullLogger<TeamRepository>.Instance);
            teams.AnswersUnitReadsFrom(() => []);
            return teams;
        }

        public static Mock<PortfolioRepository> Portfolios()
        {
            var portfolios = new Mock<PortfolioRepository>(MockBehavior.Default, NoDatabase, NullLogger<PortfolioRepository>.Instance);
            portfolios.AnswersUnitReadsFrom(() => []);
            return portfolios;
        }

        internal static TeamRepository TeamsReadFrom(IRepository<Team> stored)
        {
            if (stored is TeamRepository repository)
            {
                return repository;
            }

            var teams = Teams();
            teams.Setup(x => x.GetById(It.IsAny<int>())).Returns((int id) => stored.GetById(id));
            teams.Setup(x => x.GetAll()).Returns(() => stored.GetAll());
            teams.Setup(x => x.Exists(It.IsAny<int>())).Returns((int id) => stored.Exists(id));
            return teams.Object;
        }

        internal static PortfolioRepository PortfoliosReadFrom(IRepository<Portfolio> stored)
        {
            if (stored is PortfolioRepository repository)
            {
                return repository;
            }

            var portfolios = Portfolios();
            portfolios.Setup(x => x.GetById(It.IsAny<int>())).Returns((int id) => stored.GetById(id));
            portfolios.Setup(x => x.GetAll()).Returns(() => stored.GetAll());
            portfolios.Setup(x => x.Exists(It.IsAny<int>())).Returns((int id) => stored.Exists(id));
            return portfolios.Object;
        }

        public static void AnswersUnitReadsFrom(this Mock<TeamRepository> teams, Func<IEnumerable<Team>> stored)
        {
            teams.Setup(x => x.StoredOnConnection(It.IsAny<int>())).Returns((int connectionId) => OnConnection(stored(), connectionId).ToList());
            teams.Setup(x => x.OwnedFieldsOnConnection(It.IsAny<int>())).Returns((int connectionId) => OnConnection(stored(), connectionId)
                .OrderBy(team => team.Id)
                .Select(team => new UnitOwnedFields(team.Name, team.OwnFieldIds()))
                .ToList());
            teams.Setup(x => x.AnyOnConnection(It.IsAny<int>())).Returns((int connectionId) => OnConnection(stored(), connectionId).Any());
            teams.Setup(x => x.CountsByConnectionAndLevel()).Returns(() => CountsByConnectionAndLevel(stored()));
            teams.Setup(x => x.CountOn(It.IsAny<LevelId>(), It.IsAny<int>())).Returns((LevelId level, int connectionId) => CountOn(stored(), level, connectionId));
            teams.Setup(x => x.NamesAndCutoffs()).Returns(() => stored()
                .OrderBy(team => team.Id)
                .Select(team => new UnitNameAndCutoff(UnitId.ForTeam(team.Id), team.Name, team.DoneItemsCutoffDays))
                .ToList());
            teams.Setup(x => x.AllWithoutIncludes()).Returns(() => stored().ToList());
        }

        public static void AnswersUnitReadsFrom(this Mock<PortfolioRepository> portfolios, Func<IEnumerable<Portfolio>> stored)
        {
            portfolios.Setup(x => x.StoredOnConnection(It.IsAny<int>())).Returns((int connectionId) => OnConnection(stored(), connectionId).ToList());
            portfolios.Setup(x => x.OwnedFieldsOnConnection(It.IsAny<int>())).Returns((int connectionId) => OnConnection(stored(), connectionId)
                .OrderBy(portfolio => portfolio.Id)
                .Select(portfolio => new UnitOwnedFields(portfolio.Name, portfolio.OwnFieldIds()))
                .ToList());
            portfolios.Setup(x => x.AnyOnConnection(It.IsAny<int>())).Returns((int connectionId) => OnConnection(stored(), connectionId).Any());
            portfolios.Setup(x => x.CountsByConnectionAndLevel()).Returns(() => CountsByConnectionAndLevel(stored()));
            portfolios.Setup(x => x.CountOn(It.IsAny<LevelId>(), It.IsAny<int>())).Returns((LevelId level, int connectionId) => CountOn(stored(), level, connectionId));
            portfolios.Setup(x => x.NamesAndCutoffs()).Returns(() => stored()
                .OrderBy(portfolio => portfolio.Id)
                .Select(portfolio => new UnitNameAndCutoff(UnitId.ForPortfolio(portfolio.Id), portfolio.Name, portfolio.DoneItemsCutoffDays))
                .ToList());
            portfolios.Setup(x => x.AllWithoutIncludes()).Returns(() => stored().ToList());
        }

        private static IEnumerable<TOwner> OnConnection<TOwner>(IEnumerable<TOwner> owners, int connectionId) where TOwner : Unit
            => owners.Where(owner => owner.WorkTrackingSystemConnectionId == connectionId);

        private static int CountOn<TOwner>(IEnumerable<TOwner> owners, LevelId level, int connectionId) where TOwner : Unit
            => OnConnection(owners, connectionId).Count(owner => owner.LevelId == level.Id);

        private static List<ConnectionUnitCount> CountsByConnectionAndLevel<TOwner>(IEnumerable<TOwner> owners) where TOwner : Unit
            => [.. owners
                .GroupBy(owner => (owner.WorkTrackingSystemConnectionId, owner.LevelId))
                .Select(group => new ConnectionUnitCount(group.Key.WorkTrackingSystemConnectionId, group.Key.LevelId, group.Count()))];
    }
}
