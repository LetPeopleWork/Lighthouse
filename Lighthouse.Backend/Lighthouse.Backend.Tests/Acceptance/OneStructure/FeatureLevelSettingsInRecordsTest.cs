using System.Globalization;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A Portfolio's default-size guess belongs to Work Items and its forecast input fingerprint to Forecasting, one record
    /// each per Portfolio. A save writes the record, the Features without children are sized from the record, and a
    /// forecast is skipped only on the fingerprint the record holds. The scenarios
    /// drive Organisation set-up, Work Items and Forecasting directly, with no web host, composed the way the Portfolio
    /// controllers and the forecast updater compose them.
    /// </summary>
    [TestFixture]
    public class FeatureLevelSettingsInRecordsTest
    {
        private const string Checkout = "Checkout";

        private const string Roadmap = "Roadmap";

        private const string Payments = "Payments";

        private const string Platform = "Platform";

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static readonly DefaultSizeGuessValues WhatEveryFixturePortfolioHoldsToday = new(25, false, 90, 85, []);

        private static readonly DefaultSizeGuessValues TwelvePerFeature = WhatEveryFixturePortfolioHoldsToday with { DefaultAmountOfWorkItemsPerFeature = 12 };

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => harness = NewInstallation();

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Saving_a_Portfolios_default_size_changes_it_and_the_size_of_its_Features_without_children()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(TwelvePerFeature);

            var outcome = await WhenRoadmapIsSavedWith(WhatEveryFixturePortfolioHoldsToday, concurrencyToken: null);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(PortfolioId(Roadmap))).ToString());
            await ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(25);
            await ThenTheDefaultSizeGuessOfIs(Roadmap, WhatEveryFixturePortfolioHoldsToday);
        }

        [Test]
        public async Task A_default_size_guess_changed_on_its_own_sizes_the_Features_without_children_and_reads_in_the_settings()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            var thirty = WhatEveryFixturePortfolioHoldsToday with { DefaultAmountOfWorkItemsPerFeature = 30 };

            await WhenOnlyTheDefaultSizeGuessOfRoadmapIsChangedTo(thirty);

            await ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(30);
            await ThenTheSettingsOfCarry(Roadmap, thirty);
        }

        [Test]
        public async Task Of_two_saves_from_the_same_settings_read_the_later_is_refused_and_leaves_the_default_size_guess()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            var readByBoth = TheConcurrencyTokenOf(Roadmap);
            var thirty = WhatEveryFixturePortfolioHoldsToday with { DefaultAmountOfWorkItemsPerFeature = 30 };
            await GivenRoadmapWasSavedFromTheSettingsReadWith(readByBoth, thirty);

            var outcome = await WhenRoadmapIsSavedWith(WhatEveryFixturePortfolioHoldsToday with { DefaultAmountOfWorkItemsPerFeature = 40 }, readByBoth);

            ThenTheSaveWasRefusedAsAConflict(outcome);
            await ThenTheDefaultSizeGuessOfIs(Roadmap, thirty);
        }

        [Test]
        public async Task A_Portfolio_created_after_the_upgrade_keeps_the_default_size_it_was_created_with_in_its_own_record()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            var created = new DefaultSizeGuessValues(40, false, 30, 50, ["Done"]);

            var outcome = await WhenAPortfolioIsCreatedOnJiraWith("Checkout Revamp", created);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(PortfolioId("Checkout Revamp"))).ToString());
            await ThenTheSettingsOfCarry("Checkout Revamp", created);
            await ThenTheDefaultSizeGuessOfIs("Checkout Revamp", created);
        }

        [Test]
        public async Task A_fingerprint_changed_between_a_forecast_reading_its_inputs_and_recording_them_stands_and_the_next_forecast_computes()
        {
            await GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures();
            await GivenACheckoutForecastWhoseInputsWereInvalidatedBeforeItRecordedThem();

            var next = await WhenCheckoutIsForecast();

            ThenTheForecastRunWas(next, "computed", "the inputs were invalidated while the forecast before it ran, so what it would have recorded is not trusted");
        }

        [Test]
        public async Task A_Team_refresh_makes_the_next_forecast_of_its_Portfolio_compute()
        {
            await GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures();
            await GivenCheckoutWasForecastAndItsInputsRecorded();
            await GivenTeamPaymentsWasAskedToRefresh();

            var next = await WhenCheckoutIsForecast();

            ThenTheForecastRunWas(next, "computed", "Team Payments, which works on Checkout, was asked to refresh, so its forecasts were confirmed against old data");
            ThenOnlyTeamPaymentsWasAskedToRefresh();
        }

        // --- Given ---

        private async Task GivenAnUpgradedInstallationWhereRoadmapHolds(DefaultSizeGuessValues roadmap)
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
                var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(portfolio => portfolio.Name == Roadmap);
                await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>().Stage(UnitId.ForPortfolio(stored.Id), roadmap, new GuessedSizeUpdate.Set(true), CancellationToken.None);
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
            }

            using var starting = harness.NewScope();
            foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenAnUpgradedInstallationWhereCheckoutHoldsItsFeatures()
        {
            await GivenAnUpgradedInstallationWhereRoadmapHolds(WhatEveryFixturePortfolioHoldsToday);
            await TheFeaturesAreFetched(Payments, Checkout);
        }

        private async Task<string> GivenCheckoutWasForecastAndItsInputsRecorded()
        {
            using var scope = harness.NewScope();
            var checkout = UnitId.ForPortfolio(PortfolioId(Checkout));
            var outcome = await TheForecastOf(scope.ServiceProvider, checkout.Number);
            var computed = outcome as ForecastRunOutcome.Computed;
            Assert.That(computed?.RunMark, Is.Not.Null,
                $"Checkout's first forecast answered {outcome}, expected a computed forecast that put down its mark. A Portfolio never forecast on this installation computes.");
            var recorded = await scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>().TrySet(checkout, computed!.RunMark, computed.FreshFingerprint!, CancellationToken.None);
            Assert.That(recorded, Is.True, "Checkout's first forecast could not record the inputs it computed from in place of its own mark, though nothing changed them meanwhile.");
            return computed.FreshFingerprint!;
        }

        private async Task GivenACheckoutForecastWhoseInputsWereInvalidatedBeforeItRecordedThem()
        {
            using var scope = harness.NewScope();
            var checkout = UnitId.ForPortfolio(PortfolioId(Checkout));
            var fingerprints = scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>();
            var outcome = (ForecastRunOutcome.Computed)await TheForecastOf(scope.ServiceProvider, checkout.Number);
            await fingerprints.Invalidate([checkout], CancellationToken.None);

            var recorded = await fingerprints.TrySet(checkout, outcome.RunMark, outcome.FreshFingerprint!, CancellationToken.None);

            Assert.That(recorded, Is.False,
                "A Checkout forecast whose inputs were invalidated while it ran recorded them anyway. The inputs a forecast computed from replace only the mark it put down, so an invalidation that landed in between wins and the next forecast computes.");
        }

        private async Task GivenTheFingerprintOfCheckoutWasInvalidated()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>().Invalidate([UnitId.ForPortfolio(PortfolioId(Checkout))], CancellationToken.None);
        }

        private void ThenOnlyTeamPaymentsWasAskedToRefresh()
        {
            using var scope = harness.NewScope();
            var payments = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(team => team.Name == Payments);
            var askedFor = (ForecastsAskedFor)scope.ServiceProvider.GetRequiredService<IUnitRefresh>();

            Assert.That(askedFor.Teams, Is.EqualTo(new[] { payments.Id }),
                $"The Teams [{string.Join(", ", askedFor.Teams)}] were asked to refresh, expected only Team Payments ({payments.Id}).");
        }

        private async Task GivenTeamPaymentsWasAskedToRefresh()
        {
            using var scope = harness.NewScope();
            var payments = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(team => team.Name == Payments);
            await scope.ServiceProvider.GetRequiredService<IUnitSettings>().RequestRefresh(UnitId.ForTeam(payments.Id), CancellationToken.None);
        }

        private Task<string> GivenRoadmapWasSavedFromTheSettingsReadWith(Guid read, DefaultSizeGuessValues size) => WhenRoadmapIsSavedWith(size, read);

        // --- When ---

        /// <summary>As the Portfolio controller saves: the default-size guess is staged first, then the Portfolio's save writes it.</summary>
        private async Task<string> WhenRoadmapIsSavedWith(DefaultSizeGuessValues size, Guid? concurrencyToken)
        {
            using var scope = harness.NewScope();
            var roadmap = PortfolioId(Roadmap);
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>().Stage(UnitId.ForPortfolio(roadmap), size, CancellationToken.None);
            try
            {
                var outcome = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SavePortfolio(roadmap, portfolio =>
                {
                    if (concurrencyToken is { } token)
                    {
                        portfolios.ApplyConcurrencyTokenForEdit(portfolio, token);
                    }
                }, CancellationToken.None);
                return outcome.ToString();
            }
            catch (DbUpdateConcurrencyException)
            {
                return "refused as a concurrency conflict";
            }
        }

        /// <summary>Work Items' record of Roadmap is changed and committed on its own; no column of the Portfolio changes.</summary>
        private async Task WhenOnlyTheDefaultSizeGuessOfRoadmapIsChangedTo(DefaultSizeGuessValues size)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>().Stage(UnitId.ForPortfolio(PortfolioId(Roadmap)), size, CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
        }

        /// <summary>As the Portfolios controller creates: the Portfolio is built, its default-size guess staged on it, then the Portfolio is created.</summary>
        private async Task<string> WhenAPortfolioIsCreatedOnJiraWith(string name, DefaultSizeGuessValues size)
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
            await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>().StageForNewPortfolio(portfolio, size, CancellationToken.None);
            return (await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None)).ToString();
        }

        /// <summary>As the forecast updater runs a Portfolio's forecast: the forecast, then the inputs it computed from recorded in place of its mark.</summary>
        private async Task<string> WhenCheckoutIsForecast()
        {
            using var scope = harness.NewScope();
            var checkout = UnitId.ForPortfolio(PortfolioId(Checkout));
            var outcome = await TheForecastOf(scope.ServiceProvider, checkout.Number);
            if (outcome is ForecastRunOutcome.ConfirmedUnchanged)
            {
                return "skipped";
            }

            var computed = (ForecastRunOutcome.Computed)outcome;
            var recorded = computed is { RunMark: { } mark, FreshFingerprint: { } fresh }
                && await scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>().TrySet(checkout, mark, fresh, CancellationToken.None);
            return recorded ? "computed" : "computed, inputs not recorded";
        }

        // --- Then ---

        private async Task ThenTheDefaultSizeGuessOfIs(string portfolio, DefaultSizeGuessValues expected)
        {
            var held = await TheDefaultSizeGuessOf(portfolio);
            Assert.That(held, Is.EqualTo(Holds(portfolio, expected)),
                $"{portfolio}'s default-size guess in Work Items reads {held}, expected {Holds(portfolio, expected)}. A save or a create writes the guess into the record of its own.");
        }

        private async Task ThenTheFeaturesWithoutChildrenOfRoadmapAreSized(int workItems)
        {
            var sized = await TheFeaturesWithoutChildrenOf(Platform, Roadmap);
            using var scope = Assert.EnterMultipleScope();
            Assert.That(sized, Is.Not.Empty,
                "Roadmap has no Feature sized by its default-size guess, so this scenario cannot tell which guess sized it. Its fixture holds an Epic with no Work Items.");
            Assert.That(sized.Select(feature => feature.WorkItems), Is.All.EqualTo(workItems),
                $"Roadmap's Features without children are sized [{string.Join("; ", sized)}], expected {workItems} Work Items each. A Feature with no Work Items yet is sized by the Portfolio's default-size guess in Work Items, not by the column kept for the previous release.");
        }

        private async Task ThenTheSettingsOfCarry(string portfolio, DefaultSizeGuessValues expected)
        {
            var read = Describe(AsDefaultSize(await TheSettingsPayloadOf(portfolio)));
            Assert.That(read, Is.EqualTo(Describe(expected)),
                $"The settings of {portfolio} read {read}, expected {Describe(expected)}. The settings screen and the clients read a Portfolio's default size from its default-size guess in Work Items.");
        }

        private static void ThenTheSaveAnswered(string outcome, string expected)
            => Assert.That(outcome, Is.EqualTo(expected),
                $"The write answered {outcome}, expected {expected}. Staging the default-size guess and saving the Portfolio answer as the Portfolio's save answers today.");

        private static void ThenTheSaveWasRefusedAsAConflict(string outcome)
            => Assert.That(outcome, Is.EqualTo("refused as a concurrency conflict"),
                $"The later of two saves from the same settings read answered {outcome}, expected a refusal for a concurrency conflict, which the settings page shows as 409. One save wins on the Portfolio's concurrency token, and the other writes neither the default-size guess nor the columns.");

        private static void ThenTheForecastRunWas(string run, string expected, string because)
            => Assert.That(run, Is.EqualTo(expected),
                $"Checkout's forecast run was {run}, expected {expected}, because {because}. A forecast is skipped only when the fingerprint Forecasting holds equals the inputs it would compute from, and a fingerprint is recorded only in place of the mark its own run put down.");

        // --- Reading ---

        private sealed record SizedFeature(string Id, int WorkItems)
        {
            public override string ToString() => $"{Id}: {WorkItems} Work Items";
        }

        private int PortfolioId(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(portfolio => portfolio.Name == name).Id;
        }

        private Guid TheConcurrencyTokenOf(string portfolio)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == portfolio).ConcurrencyToken;
        }

        private async Task<string> TheDefaultSizeGuessOf(string portfolio)
        {
            using var scope = harness.NewScope();
            return Holds(portfolio, await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>().For(UnitId.ForPortfolio(PortfolioId(portfolio)), CancellationToken.None));
        }

        /// <summary>As the Portfolio controller reads the settings: the Portfolio from Organisation set-up, its default-size guess from Work Items.</summary>
        private async Task<PortfolioSettingDto> TheSettingsPayloadOf(string portfolio)
        {
            using var scope = harness.NewScope();
            var id = PortfolioId(portfolio);
            var view = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().ReadPortfolioSettings(id, CancellationToken.None);
            var found = (PortfolioSettingsView.Found)view;
            var sizeGuess = await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>().For(UnitId.ForPortfolio(id), CancellationToken.None);
            return found.Portfolio.OnItsConnection().ToPortfolioSettingDto(sizeGuess, Feature.LeafUnitIdsOf(scope.ServiceProvider.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(id)), UnitNames.None, EveryTeam(scope.ServiceProvider));
        }

        private static HashSet<int> EveryTeam(IServiceProvider services)
            => services.GetRequiredService<IRepository<Team>>().GetAll().Select(team => team.Id).ToHashSet();

        private async Task TheFeaturesAreFetched(string team, string portfolio)
        {
            using (var scope = harness.NewScope())
            {
                var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(candidate => candidate.Name == team);
                await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(stored.OnItsConnection());
            }

            using var fetching = harness.NewScope();
            var portfolios = fetching.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            await fetching.ServiceProvider.GetRequiredService<IPortfolioFeatureRefresh>().UpdateFeaturesForPortfolio(portfolios.GetAll().Single(candidate => candidate.Name == portfolio).OnItsConnection());
            await portfolios.Save();
        }

        private async Task<IReadOnlyList<SizedFeature>> TheFeaturesWithoutChildrenOf(string team, string portfolio)
        {
            await TheFeaturesAreFetched(team, portfolio);
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(PortfolioId(portfolio))
                .Where(feature => feature.IsUsingDefaultFeatureSize)
                .OrderBy(feature => feature.ReferenceId, StringComparer.Ordinal)
                .Select(feature => new SizedFeature(feature.ReferenceId, feature.FeatureWork.Sum(work => work.TotalWorkItems)))
                .ToList();
        }

        private static async Task<ForecastRunOutcome> TheForecastOf(IServiceProvider services, int portfolioId)
        {
            var portfolio = services.GetRequiredService<IRepository<Portfolio>>().GetById(portfolioId)!;
            return await services.GetRequiredService<IForecastService>().UpdateForecastsForPortfolio(portfolio, Today, CancellationToken.None);
        }

        private static DefaultSizeGuessValues AsDefaultSize(PortfolioSettingDto settings)
            => new(settings.DefaultAmountOfWorkItemsPerFeature, settings.UsePercentileToCalculateDefaultAmountOfWorkItems, settings.PercentileHistoryInDays,
                settings.DefaultWorkItemPercentile, settings.OverrideRealChildCountStates);

        private static string Describe(DefaultSizeGuessValues size)
            => $"{size.DefaultAmountOfWorkItemsPerFeature} Work Items per Feature, percentile {(size.UsePercentileToCalculateDefaultAmountOfWorkItems ? "on" : "off")} at {size.DefaultWorkItemPercentile} over {size.PercentileHistoryInDays?.ToString(CultureInfo.InvariantCulture) ?? "no"} days, real child count overridden in [{string.Join(", ", size.OverrideRealChildCountStates)}]";

        private static string Holds(string portfolio, DefaultSizeGuessValues size) => $"{portfolio}: {Describe(size)}";

        // --- Building ---

        private static ServicePortHarness NewInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            var installation = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                services.AddScoped<IDomainEventHandler<UnitRefreshRequested>, UnitRefreshRequestedForecastInputsInvalidationHandler>();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
            });
            queue.RunIn(installation.NewScope);
            return installation;
        }
    }
}
