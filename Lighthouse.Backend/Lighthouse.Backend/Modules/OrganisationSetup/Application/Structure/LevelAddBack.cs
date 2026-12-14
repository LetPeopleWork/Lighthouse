using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// Adds the level above back with its seeded words, for a System Admin and for the start-up step that finds
    /// Portfolios without it. Its four Terminology rows are reset in the same save. Nobody reacts to a level added
    /// back, so nothing is published.
    /// </summary>
    public sealed class LevelAddBack(IOrganisationStructureStore structureStore, LevelTerminologyRows terminologyRows, ILicenseService? licenseService = null)
    {
        /// <summary>
        /// How many levels a named add may leave: any number with Premium, two without. Built without a licence it
        /// allows what the free tier allows; the product always hands it one. The add-back itself stays free.
        /// </summary>
        public LevelAllowance AllowanceForANewLevel()
            => licenseService?.CanUsePremiumFeatures() == true ? LevelAllowance.AnyNumber : LevelAllowance.TwoLevels;

        public async Task<LevelWriteOutcome> AddLevelAbove()
        {
            var read = await structureStore.LoadForChange(CancellationToken.None);
            if (read is null)
            {
                return new LevelWriteOutcome.NotFound();
            }

            var seeded = terminologyRows.SeededLevelAbove();
            return read.Structure.AddLevelAbove(seeded.UnitName, seeded.ItemName, DataFreshness.NewInstallDefault) switch
            {
                LevelAddOutcome.Added added => await Saved(read, added.Level),
                _ => new LevelWriteOutcome.AlreadyThere(),
            };
        }

        private async Task<LevelWriteOutcome> Saved(StructureForChange read, LevelId level)
        {
            terminologyRows.Follow(read.Structure, level);
            return await structureStore.SaveIfUnchanged(read, CancellationToken.None)
                ? new LevelWriteOutcome.Done()
                : new LevelWriteOutcome.ChangedMeanwhile();
        }
    }
}
