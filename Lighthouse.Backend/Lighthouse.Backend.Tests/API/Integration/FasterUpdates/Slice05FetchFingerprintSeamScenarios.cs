using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.FasterUpdates
{
    /// <summary>
    /// The wire half of the fetch fingerprint: every setting that shapes what is fetched has to get from the
    /// Settings screen's save into the stored owner, or the fingerprint can never see the edit and no refresh
    /// downloads anything again. What the fingerprint digests, and what a refresh does with a changed one, are
    /// proven below the host; these two rows prove only that each field arrives. No refresh runs.
    /// </summary>
    public partial class Slice05FetchFingerprintTest
    {
        private const int FetchShapingFieldsOfATeam = 8;
        private const int FetchShapingFieldsOfAPortfolio = 11;

        /// <summary>What one saved setting did to the fingerprint of the owner it was saved on.</summary>
        private readonly record struct SavedSetting(string What, string FingerprintBefore, string FingerprintAfter);

        [Test]
        public void Every_fetch_shaping_team_setting_the_operator_saves_reaches_the_team()
        {
            var connectionId = SeedConnection();
            var fieldId = SeedAdditionalFieldDefinition(connectionId, "Story Points");

            var saved = WhenTheOperatorSavesEachFetchShapingTeamSettingOnATeamOfItsOwn(connectionId, fieldId);

            ThenEverySavedSettingReachedTheOwner(saved, "team", FetchShapingFieldsOfATeam);
        }

        [Test]
        public void Every_fetch_shaping_portfolio_setting_the_operator_saves_reaches_the_portfolio()
        {
            var connectionId = SeedConnection();
            var fieldId = SeedAdditionalFieldDefinition(connectionId, "Story Points");

            var saved = WhenTheOperatorSavesEachFetchShapingPortfolioSettingOnAPortfolioOfItsOwn(connectionId, fieldId);

            ThenEverySavedSettingReachedTheOwner(saved, "portfolio", FetchShapingFieldsOfAPortfolio);
        }

        // --- When: one save per setting, each on an owner nobody else has touched ---

        private List<SavedSetting> WhenTheOperatorSavesEachFetchShapingTeamSettingOnATeamOfItsOwn(int connectionId, int fieldId)
            => [.. EveryTeamSettingThatChangesWhatIsFetched().Select(edit =>
            {
                var team = new SeededTeam(SeedTeam(connectionId, $"Team {Guid.NewGuid():N}"), string.Empty, connectionId);
                var before = TheFingerprintOfTheStoredTeam(team);

                WhenTheOperatorEditsTheTeamsSettings(team, settings => edit.Apply(settings, fieldId));

                return new SavedSetting(edit.What, before, TheFingerprintOfTheStoredTeam(team));
            })];

        private List<SavedSetting> WhenTheOperatorSavesEachFetchShapingPortfolioSettingOnAPortfolioOfItsOwn(int connectionId, int fieldId)
            => [.. EveryPortfolioSettingThatChangesWhatIsFetched().Append(TheDependencyFieldEdit()).Select(edit =>
            {
                var portfolio = new SeededPortfolio(SeedPortfolio(connectionId, $"Portfolio {Guid.NewGuid():N}"), string.Empty, connectionId);
                var before = TheFingerprintOfTheStoredPortfolio(portfolio);

                WhenTheOperatorEditsThePortfoliosSettings(portfolio, settings => edit.Apply(settings, fieldId));

                return new SavedSetting(edit.What, before, TheFingerprintOfTheStoredPortfolio(portfolio));
            })];

        private static PortfolioEdit TheDependencyFieldEdit()
            => new("which field names a dependency", (settings, fieldId) =>
            {
                settings.DependencyFieldSource = SettingSource.Own;
                settings.DependencyOverrideAdditionalFieldDefinitionId = fieldId;
            });

        // --- Then: the stored owner now asks a different question ---

        private static void ThenEverySavedSettingReachedTheOwner(List<SavedSetting> saved, string owner, int expectedFieldCount)
        {
            var neverArrived = saved.Where(setting => setting.FingerprintBefore == setting.FingerprintAfter).Select(setting => setting.What).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved, Has.Count.EqualTo(expectedFieldCount),
                    $"Every fetch-shaping setting of a {owner} is saved once. A shorter list means a field is no longer checked, and "
                    + "its edit could stop reaching the model without a test seeing it.");
                Assert.That(neverArrived, Is.Empty,
                    $"These saved {owner} settings did not change the stored {owner}: {string.Join(", ", neverArrived)}. "
                    + "A setting that the save does not carry into the model can never move the fingerprint, so the next refresh "
                    + "serves records read under the old setting. Make the save copy that setting onto the stored owner.");
            }
        }

        // --- Reading the stored owner as the next refresh would ---

        private string TheFingerprintOfTheStoredTeam(SeededTeam team)
        {
            using var scope = Factory.Services.CreateScope();
            return FetchFingerprint.For(scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(team.Id)!.OnItsConnection());
        }

        private string TheFingerprintOfTheStoredPortfolio(SeededPortfolio portfolio)
        {
            using var scope = Factory.Services.CreateScope();
            return FetchFingerprint.For(scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetById(portfolio.Id)!.OnItsConnection());
        }
    }
}
