using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>
    /// What is read about the Teams and Portfolios, the units of the two levels. A unit is named by its
    /// <see cref="UnitId"/>, which carries the level, so a Team and a Portfolio with the same number are never confused.
    /// Conditions are named members, so no caller can hand in a query.
    /// </summary>
    public interface IUnitReader
    {
        /// <summary>The Team with this number, tracked and without its connection, or null when there is none.</summary>
        Team? FindTeam(int teamId);

        /// <summary>The Portfolio with this number, tracked and without its Features or connection, or null when there is none.</summary>
        Portfolio? FindPortfolio(int portfolioId);

        IReadOnlyList<Team> AllTeams();

        IReadOnlyList<Portfolio> AllPortfolios();

        /// <summary>Whether a unit of this level and number is stored. A level that is neither Team nor Portfolio holds none.</summary>
        bool Exists(UnitId unit);

        /// <summary>The Teams stored on this connection as the database holds them: untracked.</summary>
        IReadOnlyList<Team> TeamsStoredOnConnection(int connectionId);

        /// <summary>The Portfolios stored on this connection as the database holds them: untracked.</summary>
        IReadOnlyList<Portfolio> PortfoliosStoredOnConnection(int connectionId);

        /// <summary>The name and own fields of each Team stored on this connection, in number order, read as a few columns.</summary>
        IReadOnlyList<UnitOwnedFields> TeamOwnershipOnConnection(int connectionId);

        /// <summary>The name and own fields of each Portfolio stored on this connection, in number order, read as a few columns.</summary>
        IReadOnlyList<UnitOwnedFields> PortfolioOwnershipOnConnection(int connectionId);

        /// <summary>Whether any Team or Portfolio is stored on this connection.</summary>
        bool AnyOnConnection(int connectionId);

        /// <summary>How many Teams are stored, on any connection, counted by the database.</summary>
        int TeamCount();

        /// <summary>How many Portfolios are stored, on any connection, counted by the database.</summary>
        int PortfolioCount();

        /// <summary>How many Teams are stored on each connection that has one.</summary>
        IReadOnlyDictionary<int, int> TeamCountsByConnection();

        /// <summary>How many Portfolios are stored on each connection that has one.</summary>
        IReadOnlyDictionary<int, int> PortfolioCountsByConnection();

        /// <summary>How many units of this level are stored on this connection, counted by the level each unit carries.</summary>
        int UnitCountOn(LevelId level, int connectionId);

        /// <summary>The name and done-items cutoff of every Team, then of every Portfolio, in number order, read as a few columns.</summary>
        IReadOnlyList<UnitNameAndCutoff> AllUnitNamesAndCutoffs();

        /// <summary>The names of the Teams with these ids, read in one query and untracked. An id no Team holds is left out.</summary>
        UnitNames NamesOf(IReadOnlyCollection<int> teamIds);

        /// <summary>The level on the next place up from this upper unit's level, asked of the structure by position.</summary>
        Task<LevelAboveUnit> LevelAboveUnit(int upperUnitId, CancellationToken cancellationToken);

        /// <summary>Every Team and every Portfolio as a bare row, tracked and without its graph.</summary>
        IReadOnlyList<Unit> AllUnits();
    }
}
