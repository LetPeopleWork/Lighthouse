using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Startup;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A Team's forecasting inputs (Feature WIP, whether it adjusts itself, the throughput window in days or fixed dates,
    /// and the forecast filter rules) belong to Forecasting, one record per Team. The upgrade copies what every Team holds
    /// today, the Team settings read the same as before, a save writes the record and the columns the previous release
    /// still reads, and a manual forecast draws on the record. The scenarios drive Organisation set-up and Forecasting
    /// directly on an installation shaped like real upgrades, with no web host, composed the way the Team controllers
    /// compose the two.
    /// </summary>
    [TestFixture]
    public class LeafCapacityInForecastingTest
    {
        private const int Payments = 1;

        private const int Planning = 8;

        private const string Checkout = "Checkout";

        private const string OnlyBugs = """{"version":1,"mode":"and","conditions":[{"fieldKey":"workitem.type","operator":"equals","value":"Bug"}]}""";

        private const int RemainingItems = 5;

        private static readonly int[] TheFourPercentiles = [50, 70, 85, 95];

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static readonly LeafCapacityValues WhatEveryFixtureTeamHoldsToday = new(1, false, 30, null, null, null);

        private static readonly LeafCapacityValues WhatPlanningHoldsToday = new(3, true, 61,
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc), OnlyBugs);

        private ServicePortHarness harness = null!;

        private UnitEventsSeen seen = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            seen = new UnitEventsSeen();
            harness = NewInstallation(seen);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_Team_of_an_upgraded_installation_holds_forecasting_inputs_with_the_values_it_held_before()
        {
            await GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(harness);

            await WhenThisReleaseStarts(harness);

            await ThenTheForecastingInputsAre(
                Holds(1, WhatEveryFixtureTeamHoldsToday),
                Holds(2, WhatEveryFixtureTeamHoldsToday),
                Holds(3, WhatEveryFixtureTeamHoldsToday),
                Holds(4, WhatEveryFixtureTeamHoldsToday),
                Holds(5, WhatEveryFixtureTeamHoldsToday),
                Holds(Planning, WhatPlanningHoldsToday));
        }

        [Test]
        public async Task Every_Teams_settings_read_exactly_as_before_the_upgrade()
        {
            await GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(harness);
            var before = EveryTeamsSettingsAsThePreviousReleaseReadThem();

            await WhenThisReleaseStarts(harness);

            await ThenEveryTeamsSettingsReadAs(before);
        }

        [Test]
        public async Task Saving_a_Teams_forecasting_inputs_changes_them_and_the_columns_the_previous_release_reads()
        {
            await GivenAnUpgradedInstallation();
            var saved = new LeafCapacityValues(4, false, 45, null, null, OnlyBugs);

            var outcome = await WhenTeamPaymentsIsSavedWith(saved, typesItReads: ["User Story", "Bug", "Epic"]);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(Payments)).ToString());
            await ThenTheForecastingInputsOfTeamAre(Payments, saved);
            ThenTheColumnsThePreviousReleaseReadsOfTeamAre(Payments, saved);
        }

        [Test]
        public async Task A_refused_save_changes_neither_the_Teams_forecasting_inputs_nor_the_Team()
        {
            await GivenAnUpgradedInstallation();
            var teamBefore = TheSettingsOfTeamAsThePreviousReleaseReadsThem(Payments);

            var outcome = await WhenTeamPaymentsIsSavedWith(new LeafCapacityValues(9, true, 14, null, null, OnlyBugs), typesItReads: ["Spike"]);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.ItemTypeNotMapped("Spike", "Squad", "letpeoplework.atlassian.net").ToString());
            await ThenTheForecastingInputsOfTeamAre(Payments, WhatEveryFixtureTeamHoldsToday);
            ThenTheTeamReadsAsBefore(Payments, teamBefore);
        }

        [Test]
        public async Task A_Team_created_after_the_upgrade_reads_back_the_forecasting_inputs_it_was_created_with_and_is_announced_once()
        {
            await GivenAnUpgradedInstallation();
            var created = new LeafCapacityValues(2, false, 60, null, null, OnlyBugs);

            var (outcome, team) = await WhenATeamIsCreatedOnJiraWith("Onboarding", created);

            ThenTheSaveAnswered(outcome, new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(team)).ToString());
            await ThenTheSettingsOfTeamCarry(team, created);
            ThenOnlyThisWasAnnounced($"created {UnitId.ForTeam(team)}");
        }

        [Test]
        public async Task A_manual_forecast_draws_on_the_throughput_window_the_Teams_forecasting_inputs_hold()
        {
            var lookingBack90Days = await GivenTheManualForecastOfAnUpgradedTeamPaymentsThatLookedBack90DaysBeforeTheUpgrade();
            await GivenAnUpgradedInstallation();
            await GivenTeamPaymentsHoldsItsWorkItems(harness);
            var lookingBack30Days = await TheManualForecastOfTeamPayments(harness);

            await WhenOnlyTheForecastingInputsOfTeamPaymentsAreSavedToLookBack90Days();

            ThenTheTwoWindowsGiveDifferentForecasts(lookingBack30Days, lookingBack90Days);
            ThenTheManualForecastIs(await TheManualForecastOfTeamPayments(harness), lookingBack90Days);
        }

        [Test]
        public async Task A_Portfolio_forecast_takes_on_as_many_Features_at_once_as_the_Teams_forecasting_inputs_say_and_not_the_column_kept_for_the_previous_release()
        {
            var oneAtATime = await TheCheckoutForecastOfAnUpgradedInstallationWherePaymentsTakesOn(featuresAtOnce: 1);
            var fourAtOnce = await TheCheckoutForecastOfAnUpgradedInstallationWherePaymentsTakesOn(featuresAtOnce: 4);
            await GivenAnUpgradedInstallationWherePaymentsTakesOn(harness, featuresAtOnce: 4);

            await WhenOnlyTheForecastingInputsOfTeamPaymentsAreChangedTo(WhatEveryFixtureTeamHoldsToday with { FeatureWip = 1 });

            ThenTheColumnsThePreviousReleaseReadsOfTeamAre(Payments, WhatEveryFixtureTeamHoldsToday with { FeatureWip = 4 });
            ThenTheTwoGiveDifferentPortfolioForecasts(oneAtATime, fourAtOnce);
            ThenThePortfolioForecastIs(await TheCheckoutForecast(harness), oneAtATime, "Team Payments' forecasting inputs were changed to take on one Feature at a time while its column still says four");
        }

        [Test]
        public async Task A_manual_forecast_leaves_out_the_Work_Items_the_Teams_forecasting_inputs_filter_out_and_not_those_of_the_column_kept_for_the_previous_release()
        {
            var leavingBugsOut = await GivenTheManualForecastOfAnUpgradedTeamPaymentsThatLeftBugsOutBeforeTheUpgrade();
            await GivenAnUpgradedInstallation();
            await GivenTeamPaymentsHoldsItsWorkItems(harness);

            await WhenOnlyTheForecastingInputsOfTeamPaymentsAreChangedTo(WhatEveryFixtureTeamHoldsToday with { ForecastFilterRuleSetJson = OnlyBugs });

            ThenTheForecastLeavesWorkItemsOut(leavingBugsOut);
            ThenTheManualForecastWithWhatItLeftOutIs(await TheManualForecastOfTeamPaymentsWithWhatItLeftOut(harness), leavingBugsOut);
        }

        [Test]
        public async Task A_Portfolio_forecast_after_a_settings_save_takes_on_as_many_Features_at_once_as_were_saved()
        {
            var threeAtOnce = await TheCheckoutForecastOfAnUpgradedInstallationWherePaymentsTakesOn(featuresAtOnce: 3);
            await GivenAnUpgradedInstallationWherePaymentsTakesOn(harness, featuresAtOnce: 1);

            await WhenTeamPaymentsIsSavedWith(WhatEveryFixtureTeamHoldsToday with { FeatureWip = 3 }, typesItReads: ["User Story", "Bug", "Epic"]);

            ThenThePortfolioForecastIs(await TheCheckoutForecast(harness), threeAtOnce, "Team Payments' settings were saved to take on three Features at once");
        }

        [Test]
        public async Task A_Team_created_after_the_upgrade_holds_its_forecasting_inputs_in_Forecasting_and_in_the_columns_the_previous_release_reads()
        {
            await GivenAnUpgradedInstallation();
            var created = new LeafCapacityValues(2, false, 60, null, null, OnlyBugs);

            var (_, team) = await WhenATeamIsCreatedOnJiraWith("Onboarding", created);

            await ThenTheForecastingInputsOfTeamAre(team, created);
            ThenTheColumnsThePreviousReleaseReadsOfTeamAre(team, created);
        }

        [Test]
        public async Task A_Team_the_upgrade_has_not_reached_yet_answers_the_forecasting_inputs_its_own_columns_hold()
        {
            await GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(harness);

            var held = await TheForecastingInputsOfTeam(Planning);

            ThenTheForecastingInputsOfATeamWithoutARecordAre(held, Holds(Planning, WhatPlanningHoldsToday));
        }

        // --- Given ---

        private static async Task GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(ServicePortHarness installation)
        {
            using (var scope = installation.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);

                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = dbContext.WorkTrackingSystemConnections.Single(connection => connection.WorkTrackingSystem == WorkTrackingSystems.Jira);
                var planning = ATeamOnJira("Planning", jira.Id, WhatPlanningHoldsToday);
                dbContext.Teams.Add(planning);
                dbContext.SaveChanges();
            }

            await ThePreviousReleaseStarts(installation);
        }

        private async Task GivenAnUpgradedInstallation()
        {
            await GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(harness);
            await WhenThisReleaseStarts(harness);
            seen.Forget();
        }

        private static async Task<string> GivenTheManualForecastOfAnUpgradedTeamPaymentsThatLookedBack90DaysBeforeTheUpgrade()
        {
            using var reference = NewInstallation(new UnitEventsSeen());
            await GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(reference);
            using (var scope = reference.NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                dbContext.Teams.Single(team => team.Id == Payments).ThroughputHistory = 90;
                dbContext.SaveChanges();
            }

            await WhenThisReleaseStarts(reference);
            await GivenTeamPaymentsHoldsItsWorkItems(reference);
            return await TheManualForecastOfTeamPayments(reference);
        }

        private static async Task GivenTeamPaymentsHoldsItsWorkItems(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(Payments)!;
            await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
        }

        private static async Task GivenAnUpgradedInstallationWherePaymentsTakesOn(ServicePortHarness installation, int featuresAtOnce)
        {
            using (var scope = installation.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                dbContext.Teams.Single(team => team.Id == Payments).FeatureWIP = featuresAtOnce;
                dbContext.SaveChanges();
            }

            await ThePreviousReleaseStarts(installation);
            await WhenThisReleaseStarts(installation);
            await GivenTeamPaymentsHoldsItsWorkItems(installation);
            await GivenPortfolioCheckoutHoldsItsFeatures(installation);
        }

        private static async Task GivenPortfolioCheckoutHoldsItsFeatures(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            await scope.ServiceProvider.GetRequiredService<IWorkItemService>().UpdateFeaturesForPortfolio(portfolios.GetAll().Single(portfolio => portfolio.Name == Checkout).OnItsConnection());
            await portfolios.Save();
        }

        private static async Task<PortfolioForecast> TheCheckoutForecastOfAnUpgradedInstallationWherePaymentsTakesOn(int featuresAtOnce)
        {
            using var reference = NewInstallation(new UnitEventsSeen());
            await GivenAnUpgradedInstallationWherePaymentsTakesOn(reference, featuresAtOnce);
            return await TheCheckoutForecast(reference);
        }

        private static async Task<string> GivenTheManualForecastOfAnUpgradedTeamPaymentsThatLeftBugsOutBeforeTheUpgrade()
        {
            using var reference = NewInstallation(new UnitEventsSeen());
            await GivenAnInstallationOfThePreviousReleaseWithTeamPlanningPlanningOnFixedDates(reference);
            using (var scope = reference.NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                dbContext.Teams.Single(team => team.Id == Payments).ForecastFilterRuleSetJson = OnlyBugs;
                dbContext.SaveChanges();
            }

            await WhenThisReleaseStarts(reference);
            await GivenTeamPaymentsHoldsItsWorkItems(reference);
            return await TheManualForecastOfTeamPaymentsWithWhatItLeftOut(reference);
        }

        // --- When ---

        private static async Task ThePreviousReleaseStarts(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>().Where(seeder => seeder is not LeafCapacitySeeder))
            {
                await seeder.Seed();
            }
        }

        private static async Task WhenThisReleaseStarts(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        /// <summary>As the Team controller saves: the capacity is staged first, then the Team's save writes it and the columns together.</summary>
        private async Task<string> WhenTeamPaymentsIsSavedWith(LeafCapacityValues capacity, string[] typesItReads)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () =>
            {
                await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().Stage(UnitId.ForTeam(Payments), capacity, CancellationToken.None);
                var outcome = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(Payments, team =>
                {
                    team.WorkItemTypes = [.. typesItReads];
                    TakeTheColumnsOf(team, capacity);
                }, CancellationToken.None);
                return outcome.ToString();
            });
        }

        /// <summary>A save that stages new forecasting inputs and leaves every column of the Team as it was.</summary>
        private async Task WhenOnlyTheForecastingInputsOfTeamPaymentsAreSavedToLookBack90Days()
        {
            using var scope = harness.NewScope();
            await Attempt(async () =>
            {
                await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().Stage(UnitId.ForTeam(Payments), WhatEveryFixtureTeamHoldsToday with { ThroughputHistoryDays = 90 }, CancellationToken.None);
                var outcome = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(Payments, _ => { }, CancellationToken.None);
                return outcome.ToString();
            });
        }

        /// <summary>As the Teams controller creates: the Team is built, its capacity staged on it, then the Team is created.</summary>
        private async Task<(string Outcome, int Team)> WhenATeamIsCreatedOnJiraWith(string name, LeafCapacityValues capacity)
        {
            using var scope = harness.NewScope();
            var jira = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.WorkTrackingSystem == WorkTrackingSystems.Jira);
            var team = ATeamOnJira(name, jira.Id, capacity);
            var outcome = await Attempt(async () =>
            {
                await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().StageForNewTeam(team, capacity, CancellationToken.None);
                return (await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(team, CancellationToken.None)).ToString();
            });
            return (outcome, team.Id);
        }

        /// <summary>Forecasting's record of Team Payments is changed and committed on its own; no column of the Team changes.</summary>
        private async Task WhenOnlyTheForecastingInputsOfTeamPaymentsAreChangedTo(LeafCapacityValues capacity)
        {
            using var scope = harness.NewScope();
            await Attempt(async () =>
            {
                var staging = await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().Stage(UnitId.ForTeam(Payments), capacity, CancellationToken.None);
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
                return staging.ToString();
            });
        }

        // --- Then ---

        private async Task ThenTheForecastingInputsAre(params string[] expected)
        {
            var held = await Attempt(async () =>
            {
                using var scope = harness.NewScope();
                var all = await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().All(CancellationToken.None);
                return string.Join(Environment.NewLine, all.OrderBy(capacity => capacity.Team.Number).Select(Describe));
            });
            var expectedText = string.Join(Environment.NewLine, expected);

            Assert.That(held, Is.EqualTo(expectedText),
                $"After the upgrade the forecasting inputs are{Environment.NewLine}{held}{Environment.NewLine}expected one record per Team{Environment.NewLine}{expectedText}{Environment.NewLine}The upgrade gives every existing Team a record of its own holding exactly the Feature WIP, the throughput window and the filter rules the Team held, so no forecast changes.");
        }

        private async Task ThenEveryTeamsSettingsReadAs(IReadOnlyDictionary<int, string> before)
        {
            foreach (var (team, payload) in before)
            {
                var after = await TheSettingsPayloadOfTeam(team);
                Assert.That(after, Is.EqualTo(payload),
                    $"Team {team}'s settings read{Environment.NewLine}{after}{Environment.NewLine}after the upgrade, expected the payload of before{Environment.NewLine}{payload}{Environment.NewLine}Moving the forecasting inputs to Forecasting changes no byte of what the settings screen and the clients read.");
            }
        }

        private static void ThenTheSaveAnswered(string outcome, string expected)
            => Assert.That(outcome, Is.EqualTo(expected),
                $"The write answered {outcome}, expected {expected}. Staging the forecasting inputs and saving the Team answer as the Team's save answers today.");

        private async Task ThenTheForecastingInputsOfTeamAre(int team, LeafCapacityValues expected)
        {
            var held = await TheForecastingInputsOfTeam(team);
            Assert.That(held, Is.EqualTo(Holds(team, expected)),
                $"Team {team}'s forecasting inputs read {held}, expected {Holds(team, expected)}. A save writes the staged inputs with the Team; a refused save writes nothing.");
        }

        private void ThenTheColumnsThePreviousReleaseReadsOfTeamAre(int team, LeafCapacityValues expected)
        {
            var columns = TheColumnsOfTeam(team);
            Assert.That(columns, Is.EqualTo(Holds(team, expected)),
                $"Team {team}'s own columns read {columns} after the save, expected {Holds(team, expected)}. The previous release reads the Feature WIP and the throughput window from the Team, so a save writes them there too, or a rollback forecasts on stale values.");
        }

        private void ThenTheTeamReadsAsBefore(int team, string before)
        {
            var after = TheSettingsOfTeamAsThePreviousReleaseReadsThem(team);
            Assert.That(after, Is.EqualTo(before),
                $"Team {team} reads{Environment.NewLine}{after}{Environment.NewLine}after the refused save, expected{Environment.NewLine}{before}{Environment.NewLine}A refused save changes nothing of the Team.");
        }

        private async Task ThenTheSettingsOfTeamCarry(int team, LeafCapacityValues expected)
        {
            var payload = await TheSettingsPayloadOfTeam(team);
            var expectedValues = $"Feature WIP {expected.FeatureWip}, fixed dates {expected.UseFixedDatesForThroughput}, looks back {expected.ThroughputHistoryDays} days, filter {expected.ForecastFilterRuleSetJson}";
            var read = TheForecastingValuesIn(payload);
            Assert.That(read, Is.EqualTo(expectedValues),
                $"The settings of the new Team {team} read {read}{Environment.NewLine}({payload}){Environment.NewLine}expected {expectedValues}. A Team created after the upgrade gets its forecasting inputs in the same save that creates it, so its settings can be read at once.");
        }

        private void ThenOnlyThisWasAnnounced(string announcement)
            => Assert.That(seen.Announcements, Is.EqualTo(new[] { announcement }),
                $"The create announced [{string.Join("; ", seen.Announcements)}], expected [{announcement}] once. Creating a Team is announced once, whoever adds its forecasting inputs.");

        private static void ThenTheTwoWindowsGiveDifferentForecasts(string lookingBack30Days, string lookingBack90Days)
            => Assert.That(lookingBack30Days, Is.Not.EqualTo(lookingBack90Days),
                $"Team Payments forecasts {lookingBack30Days} looking back 30 days and the same looking back 90 days, so this scenario cannot tell which window a forecast read. Pick a window whose throughput differs.");

        private static void ThenTheManualForecastIs(string forecast, string expected)
            => Assert.That(forecast, Is.EqualTo(expected),
                $"After its forecasting inputs were saved to look back 90 days, Team Payments' manual When forecast of {RemainingItems} items reads {forecast}, expected {expected}, as a Team that looked back 90 days before the upgrade. A forecast draws on the Team's forecasting inputs, not on the columns kept for the previous release.");

        private static void ThenTheTwoGiveDifferentPortfolioForecasts(PortfolioForecast oneAtATime, PortfolioForecast fourAtOnce)
        {
            using var scope = Assert.EnterMultipleScope();
            Assert.That(oneAtATime.Forecasts, Is.Not.EqualTo(fourAtOnce.Forecasts),
                $"Portfolio Checkout forecasts {oneAtATime.Forecasts} with Team Payments taking on one Feature at a time and the same with four at once, so this scenario cannot tell which Feature WIP a forecast read. Pick Feature WIPs whose forecasts differ.");
            Assert.That(oneAtATime.Fingerprint, Is.Not.EqualTo(fourAtOnce.Fingerprint),
                $"Portfolio Checkout's forecast inputs read {oneAtATime.Fingerprint} for one Feature at a time and for four at once, so a changed Feature WIP would not make a skipped forecast compute again.");
        }

        private static void ThenThePortfolioForecastIs(PortfolioForecast forecast, PortfolioForecast expected, string after)
        {
            using var scope = Assert.EnterMultipleScope();
            Assert.That(forecast.Forecasts, Is.EqualTo(expected.Forecasts),
                $"After {after}, Portfolio Checkout's When forecasts read {forecast.Forecasts}, expected {expected.Forecasts}, as an installation whose Team held that Feature WIP before the upgrade. A forecast takes on as many Features at once as the Team's forecasting inputs say, not the column kept for the previous release.");
            Assert.That(forecast.Fingerprint, Is.EqualTo(expected.Fingerprint),
                $"After {after}, Portfolio Checkout's forecast inputs read {forecast.Fingerprint}, expected {expected.Fingerprint}. The inputs a forecast is recognised by carry the Feature WIP the forecast drew on, so a change to it computes the forecast again rather than keeping a stale one.");
        }

        private static void ThenTheForecastLeavesWorkItemsOut(string reference)
            => Assert.That(reference, Does.StartWith("filter applied True"),
                $"Team Payments' manual forecast with Bugs filtered out reads {reference}, so this scenario cannot tell whether a forecast read the filter. Pick filter rules that leave Work Items out of the throughput.");

        private static void ThenTheManualForecastWithWhatItLeftOutIs(string forecast, string expected)
            => Assert.That(forecast, Is.EqualTo(expected),
                $"After its forecasting inputs were changed to leave Bugs out, Team Payments' manual When forecast of {RemainingItems} items reads {forecast}, expected {expected}, as a Team that left Bugs out before the upgrade. A forecast filters its throughput by the Team's forecasting inputs, not by the column kept for the previous release.");

        private static void ThenTheForecastingInputsOfATeamWithoutARecordAre(string held, string expected)
            => Assert.That(held, Is.EqualTo(expected),
                $"A Team the upgrade has not copied yet reads forecasting inputs {held}, expected its own columns {expected}. Demo data, an import and a host before the upgrade hold Teams without a record, and their settings and forecasts must still answer the Team's values.");

        // --- Reading ---

        private sealed record PortfolioForecast(string Forecasts, string Fingerprint);

        /// <summary>Portfolio Checkout forecast on pinned draws: each Feature's When percentiles and the inputs the forecast is recognised by.</summary>
        private static async Task<PortfolioForecast> TheCheckoutForecast(ServicePortHarness installation)
        {
            var fingerprint = "none";
            var forecasts = await Attempt(async () =>
            {
                using (var scope = installation.NewScope())
                {
                    var portfolio = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == Checkout);
                    var outcome = await scope.ServiceProvider.GetRequiredService<IForecastService>().UpdateForecastsForPortfolio(portfolio, Today, CancellationToken.None);
                    fingerprint = outcome is ForecastRunOutcome.Computed computed ? computed.FreshFingerprint ?? "none" : outcome.ToString();
                }

                using var reading = installation.NewScope();
                var checkoutId = reading.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == Checkout).Id;
                var features = reading.ServiceProvider.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(checkoutId);
                var stored = await reading.ServiceProvider.GetRequiredService<IItemForecastReader>().ForecastsOf([.. features.Select(feature => feature.Id)], ForecastParts.Completion);
                return string.Join("; ", features.OrderBy(feature => feature.ReferenceId, StringComparer.Ordinal)
                    .Select(feature => $"{feature.ReferenceId} {string.Join(" ", TheFourPercentiles.Select(percentile => $"{percentile}%: {stored[feature.Id].Completion().GetProbability(percentile)} days"))}"));
            });
            return new PortfolioForecast(forecasts, fingerprint);
        }

        private static async Task<string> TheManualForecastOfTeamPaymentsWithWhatItLeftOut(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(Payments)!;
            return await Attempt(async () =>
            {
                var forecast = await scope.ServiceProvider.GetRequiredService<IForecastService>().When(team, RemainingItems);
                return $"filter applied {forecast.FilterApplied}, {forecast.ExcludedSummary ?? "nothing left out"}, "
                    + string.Join(" ", TheFourPercentiles.Select(percentile => $"{percentile}%: {forecast.GetProbability(percentile)} days"));
            });
        }

        /// <summary>As the Team controller reads the settings: the Team from Organisation set-up, its forecasting inputs from Forecasting.</summary>
        private async Task<string> TheSettingsPayloadOfTeam(int team)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () =>
            {
                var view = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().ReadTeamSettings(team, CancellationToken.None);
                var capacity = await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().ForTeam(UnitId.ForTeam(team), CancellationToken.None);
                var found = (TeamSettingsView.Found)view;
                return JsonSerializer.Serialize(found.Team.OnItsConnection().ToTeamSettingDto(capacity, Today, scope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore>().Of(team)), JsonSerializerOptions.Web);
            });
        }

        private Dictionary<int, string> EveryTeamsSettingsAsThePreviousReleaseReadThem()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Select(team => team.Id).Order()
                .ToDictionary(team => team, TheSettingsOfTeamAsThePreviousReleaseReadsThem);
        }

        private string TheSettingsOfTeamAsThePreviousReleaseReadsThem(int team)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(team)!;
            return JsonSerializer.Serialize(UnitSettingsForms.TeamSetting(stored.OnItsConnection(), Today), JsonSerializerOptions.Web);
        }

        private async Task<string> TheForecastingInputsOfTeam(int team)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () => Describe(await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().ForTeam(UnitId.ForTeam(team), CancellationToken.None)));
        }

        private string TheColumnsOfTeam(int team)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(team)!;
            return Holds(team, new LeafCapacityValues(stored.FeatureWIP, stored.UseFixedDatesForThroughput, stored.ThroughputHistory,
                stored.ThroughputHistoryStartDate, stored.ThroughputHistoryEndDate, stored.ForecastFilterRuleSetJson));
        }

        private static async Task<string> TheManualForecastOfTeamPayments(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(Payments)!;
            return await Attempt(async () =>
            {
                var forecast = await scope.ServiceProvider.GetRequiredService<IForecastService>().When(team, RemainingItems);
                return string.Join(" ", TheFourPercentiles.Select(percentile => $"{percentile}%: {forecast.GetProbability(percentile)} days"));
            });
        }

        private static string TheForecastingValuesIn(string payload)
        {
            try
            {
                var settings = JsonSerializer.Deserialize<TeamSettingDto>(payload, JsonSerializerOptions.Web)!;
                return $"Feature WIP {settings.FeatureWIP}, fixed dates {settings.UseFixedDatesForThroughput}, looks back {settings.ThroughputHistory} days, filter {settings.ForecastFilterRuleSetJson}";
            }
            catch (JsonException)
            {
                return payload;
            }
        }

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

        private static string Holds(int team, LeafCapacityValues capacity)
            => $"Team {team}: Feature WIP {capacity.FeatureWip}, fixed dates {capacity.UseFixedDatesForThroughput}, looks back {capacity.ThroughputHistoryDays} days, from {Day(capacity.ThroughputHistoryStartDate)} to {Day(capacity.ThroughputHistoryEndDate)}, filter {capacity.ForecastFilterRuleSetJson ?? "none"}";

        private static string Describe(LeafCapacityView capacity)
            => Holds(capacity.Team.Number, new LeafCapacityValues(capacity.FeatureWip, capacity.UseFixedDatesForThroughput,
                capacity.ThroughputHistoryDays, capacity.ThroughputHistoryStartDate, capacity.ThroughputHistoryEndDate, capacity.ForecastFilterRuleSetJson));

        private static string Day(DateTime? day) => day is { } value ? DateOnly.FromDateTime(value).ToString("yyyy-MM-dd") : "none";

        // --- Building ---

        private static void TakeTheColumnsOf(Team team, LeafCapacityValues capacity)
        {
            team.FeatureWIP = capacity.FeatureWip;
            team.UseFixedDatesForThroughput = capacity.UseFixedDatesForThroughput;
            team.ThroughputHistory = capacity.ThroughputHistoryDays;
            team.ThroughputHistoryStartDate = capacity.ThroughputHistoryStartDate;
            team.ThroughputHistoryEndDate = capacity.ThroughputHistoryEndDate;
            team.ForecastFilterRuleSetJson = capacity.ForecastFilterRuleSetJson;
        }

        private static Team ATeamOnJira(string name, int connectionId, LeafCapacityValues capacity)
        {
            var team = new Team
            {
                Name = name,
                WorkTrackingSystemConnectionId = connectionId,
                DataRetrievalValue = TrackerRecords.PaymentsQuery,
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            TakeTheColumnsOf(team, capacity);
            return team;
        }

        private static ServicePortHarness NewInstallation(UnitEventsSeen seen)
        {
            var queue = new QueueThatRunsAtOnce();
            var installation = new ServicePortHarness(services => RegisterAsTheProductBuildsIt(services, queue, seen));
            queue.RunIn(installation.NewScope);
            return installation;
        }

        private static void RegisterAsTheProductBuildsIt(IServiceCollection services, QueueThatRunsAtOnce queue, UnitEventsSeen seen)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, seen, new ForecastsAskedFor());
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();

            var refreshSettings = new Mock<IAppSettingService>();
            refreshSettings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            refreshSettings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 15 });
            services.AddScoped(_ => refreshSettings.Object);
            services.TryAddSingleton(new Mock<IUnitRefresh>().Object);
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(Today.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero)));
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<UpdateCancellationContext>();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<IFeatureRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();
            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddScoped<IDemoDataService, DemoDataService>();
            services.AddScoped<IUnitReader, UnitReader>();
            services.AddScoped<IUnitStore, UnitStore>();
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
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<IForecastThroughput, ForecastThroughput>();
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
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Application.IItemForecastStore>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Contracts.IItemForecastReader>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
        }
    }
}
