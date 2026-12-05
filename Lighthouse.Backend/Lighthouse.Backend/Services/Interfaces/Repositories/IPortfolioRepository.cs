using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Services.Interfaces.Repositories
{
    public interface IPortfolioRepository
    {
        /// <summary>
        /// The ids of the portfolios the given team does work for, and nothing else about them. Reading a
        /// portfolio brings every feature, forecast and simulation result with it, which is far more reading
        /// than a refresh trigger needs to decide which portfolios its team just made stale.
        /// </summary>
        IReadOnlyCollection<int> GetPortfolioIdsForTeam(int teamId);

        /// <summary>
        /// Every portfolio with its connection and options, its Features and the Teams working on them, and no
        /// forecast. For callers that name or count portfolios and Teams. Nothing returned is tracked, so do not
        /// pass any of it to a write; read a portfolio to change with
        /// <see cref="Modules.OrganisationSetup.Contracts.IUnitReader.FindPortfolio"/>.
        /// </summary>
        IReadOnlyList<Portfolio> AllWithoutForecasts();

        /// <summary>
        /// One portfolio read as <see cref="AllWithoutForecasts"/> reads them, or null when there is none with
        /// this id.
        /// </summary>
        Portfolio? OneWithoutForecasts(int id);

        /// <summary>
        /// The id of every portfolio, and nothing else. For callers that only fan out over portfolios, which
        /// would otherwise read every Feature, forecast and simulation result just to look at the ids.
        /// </summary>
        IReadOnlyList<int> AllIds();

        /// <summary>
        /// The ids of the Teams working on any Feature of this portfolio, each once, and nothing else. Empty when
        /// the portfolio holds no Feature a Team works on, or there is no such portfolio.
        /// </summary>
        IReadOnlyCollection<int> TeamIdsOf(int portfolioId);

        /// <summary>
        /// How many Features this portfolio holds as its last update stored them, in one COUNT that reads none
        /// of them. Zero when it holds none or there is no such portfolio.
        /// </summary>
        int FeatureCountOf(int portfolioId);

        /// <summary>
        /// The ids of the portfolios any of the given teams does work for, each once, in one read.
        /// </summary>
        IReadOnlyCollection<int> GetPortfolioIdsForTeams(IReadOnlyCollection<int> teamIds);
    }
}
