using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A Portfolio's default-size guess belongs to Work Items and its forecast input fingerprint to Forecasting, one record
    /// each per Portfolio. The upgrade copies what every Portfolio holds today, the Portfolio settings read the same as
    /// before, a save writes the record and the columns the previous release still reads, the Features without children
    /// are sized from the record, and a forecast on unchanged inputs is skipped on the fingerprint the record holds.
    /// The scenarios drive Organisation set-up, Work Items and Forecasting directly on an installation shaped like real
    /// upgrades, with no web host, composed the way the Portfolio controllers and the forecast updater compose them.
    /// </summary>
    [TestFixture]
    public class FeatureLevelSettingsInRecordsTest
    {
        private const string Checkout = "Checkout";

        private const string Roadmap = "Roadmap";

        private const string Payments = "Payments";

        private const string Platform = "Platform";

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static readonly DefaultSize WhatEveryFixturePortfolioHoldsToday = new(25, false, 90, 85, []);

        private static readonly DefaultSize WhatRoadmapHoldsToday = new(12, true, 60, 70, ["In Progress"]);

        private static readonly DefaultSize TwelvePerFeature = WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 12 };

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => harness = NewInstallation();

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_Portfolio_of_an_upgraded_installation_holds_its_default_size_guess_and_its_forecast_fingerprint_with_the_values_it_held_before()
        {
            await GivenAnInstallationOfThePreviousReleaseWhereRoadmapHolds(WhatRoadmapHoldsToday);

            await WhenThisReleaseStarts();

            await ThenTheDefaultSizeGuessesAre(Holds(Checkout, WhatEveryFixturePortfolioHoldsToday), Holds(Roadmap, WhatRoadmapHoldsToday));
            await ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(Checkout, "the upgrade");
            await ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(Roadmap, "the upgrade");
        }

        [Test]
        public async Task Every_Portfolios_settings_read_exactly_as_before_the_upgrade()
        {
            await GivenAnInstallationOfThePreviousReleaseWhereRoadmapHolds(WhatRoadmapHoldsToday);
            var before = EveryPortfoliosSettingsAsThePreviousReleaseReadThem();

            await WhenThisReleaseStarts();

            await ThenEveryPortfoliosSettingsReadAs(before);
        }

        [Test]
        public async Task Saving_a_Portfolios_default_size_changes_it_the_columns_the_previous_release_reads_and_the_size_of_its_Features_without_children_and_nothing_else_of_its_settings()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(TwelvePerFeature);
            var settingsBefore = TheSettingsOfAsTheyReadBeforeTheSave(Roadmap);

            var outcome = await WhenRoadmapIsSavedWith(WhatEveryFixturePortfolioHoldsToday);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(PortfolioId(Roadmap))).ToString());
            await ThenTheDefaultSizeGuessOfIs(Roadmap, WhatEveryFixturePortfolioHoldsToday);
            ThenTheColumnsThePreviousReleaseReadsOfAre(Roadmap, WhatEveryFixturePortfolioHoldsToday);
            await ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(25);
            await ThenOnlyTheDefaultSizeOfTheSettingsChanged(settingsBefore, WhatEveryFixturePortfolioHoldsToday);
        }

        [Test]
        public async Task A_default_size_guess_changed_on_its_own_sizes_the_Features_without_children_and_reads_in_the_settings_while_the_column_still_holds_the_old_value()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            await ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(25);

            await WhenOnlyTheDefaultSizeGuessOfRoadmapIsChangedTo(WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 30 });

            ThenTheColumnsThePreviousReleaseReadsOfAre(Roadmap, WhatEveryFixturePortfolioHoldsToday);
            await ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(30);
            await ThenTheSettingsOfCarry(Roadmap, WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 30 });
        }

        [Test]
        public async Task Of_two_saves_from_the_same_settings_read_the_later_is_refused_and_changes_neither_the_default_size_guess_nor_the_columns()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            var readByBoth = TheConcurrencyTokenOf(Roadmap);
            var thirty = WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 30 };
            await GivenRoadmapWasSavedFromTheSettingsReadWith(readByBoth, thirty);

            var outcome = await WhenRoadmapIsSavedFromTheSettingsReadWith(readByBoth, WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 40 });

            ThenTheSaveWasRefusedAsAConflict(outcome);
            await ThenTheDefaultSizeGuessOfIs(Roadmap, thirty);
            ThenTheColumnsThePreviousReleaseReadsOfAre(Roadmap, thirty);
        }

        [Test]
        public async Task A_Portfolio_created_after_the_upgrade_reads_back_the_default_size_it_was_created_with()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            var created = new DefaultSize(40, false, 30, 50, ["Done"]);

            var (outcome, portfolio) = await WhenAPortfolioIsCreatedOnJiraWith("Checkout Revamp", created);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(portfolio)).ToString());
            await ThenTheDefaultSizeGuessOfIs("Checkout Revamp", created);
            await ThenTheSettingsOfCarry("Checkout Revamp", created);
        }

        [Test]
        public async Task A_Portfolio_the_upgrade_has_not_reached_yet_answers_the_default_size_its_own_columns_hold()
        {
            await GivenAnInstallationOfThePreviousReleaseWhereRoadmapHolds(WhatRoadmapHoldsToday);

            var held = await TheDefaultSizeGuessOf(Roadmap);

            ThenTheDefaultSizeOfAPortfolioWithoutARecordIs(held, Holds(Roadmap, WhatRoadmapHoldsToday));
        }

        [Test]
        public async Task After_a_rollback_and_a_new_upgrade_the_default_size_guess_is_the_one_the_previous_release_saved()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            await WhenRoadmapIsSavedWith(WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 30 });
            var savedByThePreviousRelease = WhatEveryFixturePortfolioHoldsToday with { WorkItemsPerFeature = 45 };
            GivenTheRolledBackPreviousReleaseSavedTheColumnsOfRoadmapWith(savedByThePreviousRelease);

            await WhenThisReleaseStarts();

            await ThenTheDefaultSizeGuessOfIs(Roadmap, savedByThePreviousRelease);
            await ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(45);
        }

        [Test]
        public async Task A_second_forecast_on_unchanged_inputs_is_skipped_on_the_fingerprint_Forecasting_holds_and_the_column_holds_the_same()
        {
            await GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures();
            await GivenCheckoutWasForecastAndItsInputsRecorded();

            var second = await WhenCheckoutIsForecast();

            ThenTheForecastRunWas(second, "skipped", "nothing Checkout's forecast reads changed since its inputs were recorded");
            await ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(Checkout, "a forecast that was recorded and one that was skipped");
        }

        [Test]
        public async Task A_fingerprint_changed_between_a_forecast_reading_its_inputs_and_recording_them_stands_and_the_next_forecast_computes()
        {
            await GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures();
            await GivenACheckoutForecastWhoseInputsWereInvalidatedBeforeItRecordedThem();

            var next = await WhenCheckoutIsForecast();

            ThenTheForecastRunWas(next, "computed", "the inputs were invalidated while the forecast before it ran, so what it would have recorded is not trusted");
            await ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(Checkout, "a refused recording");
        }

        [Test]
        public async Task A_Team_refresh_makes_the_next_forecast_of_its_Portfolio_compute()
        {
            await GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures();
            await GivenCheckoutWasForecastAndItsInputsRecorded();
            await GivenTeamPaymentsWasAskedToRefresh();

            var next = await WhenCheckoutIsForecast();

            ThenTheForecastRunWas(next, "computed", "Team Payments, which works on Checkout, was asked to refresh, so its forecasts were confirmed against old data");
            await ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(Checkout, "a Team refresh and the forecast after it");
        }

        [Test]
        public async Task After_a_rollback_and_a_new_upgrade_the_fingerprint_is_the_one_the_previous_release_left_and_the_next_forecast_computes()
        {
            await GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures();
            await GivenCheckoutWasForecastAndItsInputsRecorded();
            GivenTheRolledBackPreviousReleaseInvalidatedTheColumnOfCheckout();
            await WhenThisReleaseStarts();

            var next = await WhenCheckoutIsForecast();

            ThenTheForecastRunWas(next, "computed", "the previous release invalidated Checkout's inputs while it ran, and the new upgrade took its column into Forecasting");
            await ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(Checkout, "the new upgrade and the forecast after it");
        }

        // --- Given ---

        private async Task GivenAnInstallationOfThePreviousReleaseWhereRoadmapHolds(DefaultSize roadmap)
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var stored = dbContext.Portfolios.Single(portfolio => portfolio.Name == Roadmap);
                TakeTheColumnsOf(stored, roadmap);
                stored.InfersDefaultFeatureSize = true;
                dbContext.SaveChanges();
            }

            using var starting = harness.NewScope();
            foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>().Where(seeder => !FeatureLevelRecords.CopiesTheColumnsIntoTheRecords(seeder)))
            {
                await seeder.Seed();
            }
        }

        private async Task GivenAnUpgradedInstallationWhereRoadmapHolds(DefaultSize roadmap)
        {
            await GivenAnInstallationOfThePreviousReleaseWhereRoadmapHolds(roadmap);
            await WhenThisReleaseStarts();
        }

        private async Task GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            await TheFeaturesAreFetched(Payments, Checkout);
        }

        private async Task GivenCheckoutWasForecastAndItsInputsRecorded()
        {
            var first = await WhenCheckoutIsForecast();
            ThenTheForecastRunWas(first, "computed", "Checkout had never been forecast on this installation");
        }

        private async Task GivenACheckoutForecastWhoseInputsWereInvalidatedBeforeItRecordedThem()
        {
            var recorded = await Attempt(async () =>
            {
                using var scope = harness.NewScope();
                var checkout = PortfolioId(Checkout);
                var outcome = await TheForecastOf(scope.ServiceProvider, checkout);
                await FeatureLevelRecords.InvalidateFingerprint(scope.ServiceProvider, checkout);
                return outcome is ForecastRunOutcome.Computed { FreshFingerprint: { } fresh } computed
                    ? $"recorded {await FeatureLevelRecords.TryRecordFingerprint(scope.ServiceProvider, checkout, computed.RunMark, fresh)}"
                    : $"answered {outcome}";
            });

            Assert.That(recorded, Is.EqualTo("recorded False"),
                $"A Checkout forecast whose inputs were invalidated while it ran {recorded} when it recorded them, expected recorded False. The inputs a forecast computed from replace only the mark it put down, so an invalidation that landed in between wins and the next forecast computes.");
        }

        private async Task GivenTeamPaymentsWasAskedToRefresh()
        {
            using var scope = harness.NewScope();
            var payments = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(team => team.Name == Payments);
            await scope.ServiceProvider.GetRequiredService<IUnitSettings>().RequestRefresh(UnitId.ForTeam(payments.Id), CancellationToken.None);
        }

        private Task<string> GivenRoadmapWasSavedFromTheSettingsReadWith(Guid read, DefaultSize size)
            => WhenRoadmapIsSavedFromTheSettingsReadWith(read, size);

        /// <summary>The previous release reads and writes only the Portfolio's own columns.</summary>
        private void GivenTheRolledBackPreviousReleaseSavedTheColumnsOfRoadmapWith(DefaultSize size)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            TakeTheColumnsOf(dbContext.Portfolios.Single(portfolio => portfolio.Name == Roadmap), size);
            dbContext.SaveChanges();
        }

        /// <summary>The previous release forgets a Portfolio's forecast inputs in its own column, with a fresh token.</summary>
        private void GivenTheRolledBackPreviousReleaseInvalidatedTheColumnOfCheckout()
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios
                .Where(portfolio => portfolio.Name == Checkout)
                .ExecuteUpdate(setters => setters.SetProperty(portfolio => portfolio.ForecastInputFingerprint, "forgotten:by-the-previous-release"));
        }

        // --- When ---

        private async Task WhenThisReleaseStarts()
        {
            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        /// <summary>As the Portfolio controller saves: the default-size guess is staged first, then the Portfolio's save writes it and the columns together.</summary>
        private Task<string> WhenRoadmapIsSavedWith(DefaultSize size) => Saved(size, concurrencyToken: null);

        private Task<string> WhenRoadmapIsSavedFromTheSettingsReadWith(Guid read, DefaultSize size) => Saved(size, read);

        private async Task<string> Saved(DefaultSize size, Guid? concurrencyToken)
        {
            using var scope = harness.NewScope();
            var roadmap = PortfolioId(Roadmap);
            return await Attempt(async () =>
            {
                await FeatureLevelRecords.Stage(scope.ServiceProvider, roadmap, size);
                var portfolios = scope.ServiceProvider.GetRequiredService<IPortfolioRepository>();
                var outcome = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SavePortfolio(roadmap, portfolio =>
                {
                    TakeTheColumnsOf(portfolio, size);
                    if (concurrencyToken is { } token)
                    {
                        portfolios.ApplyConcurrencyTokenForEdit(portfolio, token);
                    }
                }, CancellationToken.None);
                return outcome.ToString();
            });
        }

        /// <summary>Work Items' record of Roadmap is changed and committed on its own; no column of the Portfolio changes.</summary>
        private async Task WhenOnlyTheDefaultSizeGuessOfRoadmapIsChangedTo(DefaultSize size)
        {
            using var scope = harness.NewScope();
            var roadmap = PortfolioId(Roadmap);
            await Attempt(async () =>
            {
                await FeatureLevelRecords.Stage(scope.ServiceProvider, roadmap, size);
                return (await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync()).ToString();
            });
        }

        /// <summary>As the Portfolios controller creates: the Portfolio is built from the request, then created.</summary>
        private async Task<(string Outcome, int Portfolio)> WhenAPortfolioIsCreatedOnJiraWith(string name, DefaultSize size)
        {
            using var scope = harness.NewScope();
            var jira = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.WorkTrackingSystem == WorkTrackingSystems.Jira);
            var portfolio = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = jira.Id,
                DataRetrievalValue = TrackerRecords.CheckoutQuery,
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            TakeTheColumnsOf(portfolio, size);
            var outcome = await Attempt(async () => (await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None)).ToString());
            return (outcome, portfolio.Id);
        }

        /// <summary>As the forecast updater runs a Portfolio's forecast: the forecast, then the inputs it computed from recorded in place of its mark.</summary>
        private async Task<string> WhenCheckoutIsForecast()
            => await Attempt(async () =>
            {
                using var scope = harness.NewScope();
                var checkout = PortfolioId(Checkout);
                var outcome = await TheForecastOf(scope.ServiceProvider, checkout);
                switch (outcome)
                {
                    case ForecastRunOutcome.ConfirmedUnchanged:
                        return "skipped";
                    case ForecastRunOutcome.Computed { RunMark: { } mark, FreshFingerprint: { } fresh }:
                        var recorded = await FeatureLevelRecords.TryRecordFingerprint(scope.ServiceProvider, checkout, mark, fresh);
                        return recorded ? "computed" : "computed, inputs not recorded";
                    default:
                        return $"answered {outcome}";
                }
            });

        // --- Then ---

        private async Task ThenTheDefaultSizeGuessesAre(params string[] expected)
        {
            var held = new List<string>();
            foreach (var portfolio in expected.Select(line => line[..line.IndexOf(':', StringComparison.Ordinal)]))
            {
                held.Add(await TheDefaultSizeGuessOf(portfolio));
            }

            Assert.That(held, Is.EqualTo(expected),
                $"After the upgrade the default-size guesses are{Environment.NewLine}{string.Join(Environment.NewLine, held)}{Environment.NewLine}expected one per Portfolio{Environment.NewLine}{string.Join(Environment.NewLine, expected)}{Environment.NewLine}The upgrade gives every existing Portfolio a default-size guess of its own holding exactly what the Portfolio held, so no Feature changes size.");
        }

        private async Task ThenTheDefaultSizeGuessOfIs(string portfolio, DefaultSize expected)
        {
            var held = await TheDefaultSizeGuessOf(portfolio);
            Assert.That(held, Is.EqualTo(Holds(portfolio, expected)),
                $"{portfolio}'s default-size guess reads {held}, expected {Holds(portfolio, expected)}. A save or a create writes the staged guess with the Portfolio, a refused save writes nothing, and an upgrade takes the columns the previous release saved.");
        }

        private void ThenTheColumnsThePreviousReleaseReadsOfAre(string portfolio, DefaultSize expected)
        {
            var columns = TheColumnsOf(portfolio);
            Assert.That(columns, Is.EqualTo(Holds(portfolio, expected)),
                $"{portfolio}'s own columns read {columns}, expected {Holds(portfolio, expected)}. The previous release sizes Features from the Portfolio's columns, so a save writes them too, and nothing else writes them, or a rollback sizes Features on stale values.");
        }

        private async Task ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(int workItems)
        {
            var sized = await TheFeaturesWithoutChildrenOf(Platform, Roadmap);
            var expected = sized.Select(feature => $"{feature.Id}: {workItems} Work Items").ToList();
            using var scope = Assert.EnterMultipleScope();
            Assert.That(sized, Is.Not.Empty,
                "Roadmap has no Feature sized by its default-size guess, so this scenario cannot tell which guess sized it. Its fixture holds an Epic with no Work Items.");
            Assert.That(sized.Select(feature => $"{feature.Id}: {feature.WorkItems} Work Items"), Is.EqualTo(expected),
                $"Roadmap's Features without children are sized [{string.Join("; ", sized)}], expected {workItems} Work Items each. A Feature with no Work Items yet is sized by the Portfolio's default-size guess in Work Items, not by the column kept for the previous release.");
        }

        private async Task ThenTheSettingsOfCarry(string portfolio, DefaultSize expected)
        {
            var read = await Attempt(async () => AsDefaultSize(await TheSettingsPayloadOf(portfolio)).ToString());
            Assert.That(read, Is.EqualTo(expected.ToString()),
                $"The settings of {portfolio} read {read}, expected {expected}. The settings screen and the clients read a Portfolio's default size from its default-size guess in Work Items.");
        }

        private async Task ThenEveryPortfoliosSettingsReadAs(IReadOnlyDictionary<string, string> before)
        {
            foreach (var (portfolio, payload) in before)
            {
                var after = await Attempt(async () => JsonSerializer.Serialize(await TheSettingsPayloadOf(portfolio), JsonSerializerOptions.Web));
                Assert.That(after, Is.EqualTo(payload),
                    $"{portfolio}'s settings read{Environment.NewLine}{after}{Environment.NewLine}after the upgrade, expected the payload of before{Environment.NewLine}{payload}{Environment.NewLine}Moving the default-size guess to Work Items changes no byte of what the settings screen and the clients read, the Size Estimate, Feature Owner and Dependency fields and what they follow included.");
            }
        }

        private async Task ThenOnlyTheDefaultSizeOfTheSettingsChanged(PortfolioSettingDto before, DefaultSize saved)
        {
            var after = await Attempt(async () => WithoutTheDefaultSizeAndToken(await TheSettingsPayloadOf(Roadmap)));
            var expected = WithoutTheDefaultSizeAndToken(before);
            using var scope = Assert.EnterMultipleScope();
            Assert.That(after, Is.EqualTo(expected),
                $"Apart from its default size, Roadmap's settings read{Environment.NewLine}{after}{Environment.NewLine}after the save, expected{Environment.NewLine}{expected}{Environment.NewLine}A save of the default size leaves the Size Estimate, Feature Owner and Dependency fields, what they follow, the dependencies setting and the owning Team on the Portfolio as they were.");
            await ThenTheSettingsOfCarry(Roadmap, saved);
        }

        private static void ThenTheSaveAnswered(string outcome, string expected)
            => Assert.That(outcome, Is.EqualTo(expected),
                $"The write answered {outcome}, expected {expected}. Staging the default-size guess and saving the Portfolio answer as the Portfolio's save answers today.");

        private static void ThenTheSaveWasRefusedAsAConflict(string outcome)
            => Assert.That(outcome, Does.StartWith($"failed with {nameof(DbUpdateConcurrencyException)}"),
                $"The later of two saves from the same settings read answered {outcome}, expected a refusal for a concurrency conflict, which the settings page shows as 409. One save wins on the Portfolio's concurrency token, and the other writes neither the default-size guess nor the columns.");

        private static void ThenTheDefaultSizeOfAPortfolioWithoutARecordIs(string held, string expected)
            => Assert.That(held, Is.EqualTo(expected),
                $"A Portfolio the upgrade has not copied yet reads default-size guess {held}, expected its own columns {expected}. Demo data, an import and a host before the upgrade hold Portfolios without a record, and their settings and Features must still answer the Portfolio's values.");

        private static void ThenTheForecastRunWas(string run, string expected, string because)
            => Assert.That(run, Is.EqualTo(expected),
                $"Checkout's forecast run was {run}, expected {expected}, because {because}. A forecast is skipped only when the fingerprint Forecasting holds equals the inputs it would compute from, and a fingerprint is recorded only in place of the mark its own run put down.");

        private async Task ThenTheFingerprintInForecastingIsTheOneInTheColumnOf(string portfolio, string after)
        {
            var id = PortfolioId(portfolio);
            var record = await Attempt(async () =>
            {
                using var scope = harness.NewScope();
                return $"holds {await FeatureLevelRecords.FingerprintOf(scope.ServiceProvider, id) ?? "nothing"}";
            });
            var column = $"holds {TheFingerprintColumnOf(portfolio) ?? "nothing"}";
            Assert.That(record, Is.EqualTo(column),
                $"After {after}, {portfolio}'s forecast fingerprint in Forecasting {record}, while the column the previous release reads {column}. Every write of the fingerprint writes both in one go, so a rollback never skips a forecast on a stale fingerprint.");
        }

        // --- Reading ---

        private sealed record SizedFeature(string Id, int WorkItems)
        {
            public override string ToString() => $"{Id}: {WorkItems} Work Items";
        }

        private int PortfolioId(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll().Single(portfolio => portfolio.Name == name).Id;
        }

        private async Task<string> TheDefaultSizeGuessOf(string portfolio)
        {
            using var scope = harness.NewScope();
            var id = PortfolioId(portfolio);
            return await Attempt(async () => Holds(portfolio, await FeatureLevelRecords.DefaultSizeOf(scope.ServiceProvider, id)));
        }

        private string TheColumnsOf(string portfolio)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.AsNoTracking().Single(candidate => candidate.Name == portfolio);
            return Holds(portfolio, ColumnsOf(stored));
        }

        private string? TheFingerprintColumnOf(string portfolio)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.AsNoTracking().Single(candidate => candidate.Name == portfolio).ForecastInputFingerprint;
        }

        /// <summary>As the Portfolio controller reads the settings: the Portfolio from Organisation set-up, its default-size guess from Work Items.</summary>
        private async Task<PortfolioSettingDto> TheSettingsPayloadOf(string portfolio)
        {
            using var scope = harness.NewScope();
            return await FeatureLevelRecords.SettingsPayloadOf(scope.ServiceProvider, PortfolioId(portfolio), EveryTeam(scope.ServiceProvider), Today);
        }

        private Guid TheConcurrencyTokenOf(string portfolio)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll().Single(candidate => candidate.Name == portfolio).ConcurrencyToken;
        }

        /// <summary>The settings as they read before a save, which the upgrade leaves byte for byte as the previous release read them.</summary>
        private PortfolioSettingDto TheSettingsOfAsTheyReadBeforeTheSave(string portfolio)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll().Single(candidate => candidate.Name == portfolio);
            return new PortfolioSettingDto(stored, EveryTeam(scope.ServiceProvider));
        }

        private Dictionary<string, string> EveryPortfoliosSettingsAsThePreviousReleaseReadThem()
        {
            using var scope = harness.NewScope();
            var readable = EveryTeam(scope.ServiceProvider);
            return scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll()
                .ToDictionary(portfolio => portfolio.Name, portfolio => JsonSerializer.Serialize(new PortfolioSettingDto(portfolio, readable), JsonSerializerOptions.Web));
        }

        private static HashSet<int> EveryTeam(IServiceProvider services)
            => services.GetRequiredService<IRepository<Team>>().GetAll().Select(team => team.Id).ToHashSet();

        private async Task TheFeaturesAreFetched(string team, string portfolio)
        {
            using (var scope = harness.NewScope())
            {
                var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(candidate => candidate.Name == team);
                await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(stored);
            }

            using var fetching = harness.NewScope();
            var portfolios = fetching.ServiceProvider.GetRequiredService<IPortfolioRepository>();
            await fetching.ServiceProvider.GetRequiredService<IWorkItemService>().UpdateFeaturesForPortfolio(portfolios.GetAll().Single(candidate => candidate.Name == portfolio));
            await portfolios.Save();
        }

        private async Task<IReadOnlyList<SizedFeature>> TheFeaturesWithoutChildrenOf(string team, string portfolio)
        {
            await TheFeaturesAreFetched(team, portfolio);
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll().Single(candidate => candidate.Name == portfolio).Features
                .Where(feature => feature.IsUsingDefaultFeatureSize)
                .OrderBy(feature => feature.ReferenceId, StringComparer.Ordinal)
                .Select(feature => new SizedFeature(feature.ReferenceId, feature.FeatureWork.Sum(work => work.TotalWorkItems)))
                .ToList();
        }

        private static async Task<ForecastRunOutcome> TheForecastOf(IServiceProvider services, int portfolioId)
        {
            var portfolio = services.GetRequiredService<IPortfolioRepository>().GetById(portfolioId)!;
            return await services.GetRequiredService<IForecastService>().UpdateForecastsForPortfolio(portfolio, Today, CancellationToken.None);
        }

        private static string WithoutTheDefaultSizeAndToken(PortfolioSettingDto settings)
        {
            var payload = JsonSerializer.SerializeToNode(settings, JsonSerializerOptions.Web)!.AsObject();
            foreach (var field in new[] { "concurrencyToken", "defaultAmountOfWorkItemsPerFeature", "usePercentileToCalculateDefaultAmountOfWorkItems", "percentileHistoryInDays", "defaultWorkItemPercentile", "overrideRealChildCountStates" })
            {
                payload.Remove(field);
            }

            return payload.ToJsonString();
        }

        private static DefaultSize AsDefaultSize(PortfolioSettingDto settings)
            => new(settings.DefaultAmountOfWorkItemsPerFeature, settings.UsePercentileToCalculateDefaultAmountOfWorkItems, settings.PercentileHistoryInDays,
                settings.DefaultWorkItemPercentile, settings.OverrideRealChildCountStates);

        private static DefaultSize ColumnsOf(Portfolio portfolio)
            => new(portfolio.DefaultAmountOfWorkItemsPerFeature, portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems, portfolio.PercentileHistoryInDays,
                portfolio.DefaultWorkItemPercentile, portfolio.OverrideRealChildCountStates);

        private static string Holds(string portfolio, DefaultSize size) => $"{portfolio}: {size}";

        /// <summary>What a step that should succeed answered, or how it failed, so a missing step reads as a wrong answer.</summary>
        private static async Task<string> Attempt(Func<Task<string>> step)
        {
            try
            {
                return await step();
            }
            catch (Exception failure) when (failure is not AssertionException)
            {
                return $"failed with {failure.GetType().Name}: {failure.Message}";
            }
        }

        // --- Building ---

        private static void TakeTheColumnsOf(Portfolio portfolio, DefaultSize size)
        {
            portfolio.DefaultAmountOfWorkItemsPerFeature = size.WorkItemsPerFeature;
            portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems = size.UsePercentile;
            portfolio.PercentileHistoryInDays = size.PercentileHistoryInDays;
            portfolio.DefaultWorkItemPercentile = size.Percentile;
            portfolio.OverrideRealChildCountStates = [.. size.RealChildCountOverriddenIn];
        }

        private static ServicePortHarness NewInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            var installation = new ServicePortHarness(services => RegisterAsTheProductBuildsIt(services, queue));
            queue.RunIn(installation.NewScope);
            return installation;
        }

        private static void RegisterAsTheProductBuildsIt(IServiceCollection services, QueueThatRunsAtOnce queue)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddLeafCapacity();
            FeatureLevelRecords.RegisterAsTheProductDoes(services);

            var refreshSettings = new Mock<IAppSettingService>();
            refreshSettings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            refreshSettings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 15 });
            services.AddScoped(_ => refreshSettings.Object);
            services.AddSingleton(new Mock<ITeamUpdater>().Object);
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(Today.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero)));
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<UpdateCancellationContext>();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IRepository<BlackoutPeriod>, BlackoutPeriodRepository>();
            services.AddScoped<IRepository<RecurringBlackoutRule>, RecurringBlackoutRuleRepository>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();
            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddScoped<IDemoDataService, DemoDataService>();
            services.AddSingleton(_ => UpgradeFixture.Trackers(Today));
            services.AddScoped<CsvWorkTrackingConnector>();
            services.AddScoped<IWorkTrackingConnectorFactory, TrackersAsTheFixtureHoldsThem>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<IBlockedItemService, BlockedItemService>();
            services.AddScoped<IDependencyReconciler, DependencyReconciler>();
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IDependencyRefreshReporter, DependencyRefreshReporter>();
            services.AddScoped<IWhatTheForecastWaitsFor, WhatTheForecastWaitsFor>();
            services.AddScoped<ForecastFilterRuleService>();
            services.AddScoped<IForecastFilterRuleService>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<ForecastingAnswersToFlowMetrics>();
            services.AddScoped<IForecastDataSufficiency>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();
            services.AddScoped<IPortfolioMetricsService, PortfolioMetricsService>();
            services.AddScoped<IWorkItemService, WorkItemService>();
            services.AddScoped<ITeamDataService, TeamDataService>();
            services.AddSingleton<IRandomNumberService>(new SeededRandomNumberService(20_240_917));
            services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(7_310_492_118));
            services.AddSingleton(new ForecastSimulationLimits(200, ForecastSimulationLimits.Default.MostDaysOneSimulatedRunMayCover) { CoresSeen = 4 });
            services.AddSingleton<ForecastSimulation>();
            services.AddScoped<IForecastService, ForecastService>();
        }
    }
}
