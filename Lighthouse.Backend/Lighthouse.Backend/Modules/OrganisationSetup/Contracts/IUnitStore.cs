using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>
    /// What is written about the Teams and Portfolios. Changes stay in the scope's unit of work until
    /// <see cref="SaveChanges"/>, which saves everything the scope changed.
    /// </summary>
    public interface IUnitStore
    {
        void Add(Team team);

        void Add(Portfolio portfolio);

        void Update(Team team);

        void Update(Portfolio portfolio);

        /// <summary>Removes the unit of this level and number, a Team with the work it did on Features. Does nothing for a number nobody uses.</summary>
        void Remove(UnitId unit);

        Task SaveChanges();

        /// <summary>Makes the token the client edited against the condition of the next save, so a stale edit is refused.</summary>
        void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken);
    }
}
