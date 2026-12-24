using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.Acceptance.DeliverySources;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.Acceptance.SystemWideAccess;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.RightsOnAnswers
{
    /// <summary>
    /// Every answer names only the Teams and the upper units its reader may read, and still says how many Teams hold an
    /// item back. The Teams Atlas and Comet both work on the items of the unit Storefront, which the unit Lending holds
    /// too, and neither Team has a throughput history. Comet owns Storefront. The Program Digital holds the item above
    /// them. The reader may read Atlas, Storefront and Digital, and neither Comet nor Lending. Each answer is read as the
    /// text that leaves the product, so a name that slips into any field of it is found.
    /// </summary>
    [TestFixture]
    public class NamesTheReaderMayReadTest
    {
        private const string Atlas = "Atlas";

        private const string Comet = "Comet";

        private const string Storefront = "Storefront";

        private const string Lending = "Lending";

        private const string Digital = "Digital";

        private const string ItemInProgress = "EP-1";

        private const string FinishedItem = "EP-2";

        private const string ItemAboveTheTeams = "CH-1";

        private const string TheReader = "oidc|noor-haddad";

        private const string TheSystemAdmin = "oidc|alex-chen";

        private const string ReleaseSource = "jira-release";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly DateTime Now = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly string[] BothTeams = [Atlas, Comet];

        private static readonly JsonSerializerOptions AsTheProductWritesIt = new(JsonSerializerDefaults.Web);

        private static readonly AnswerSeenByTheReader[] AnswersThatListItems =
        [
            new(Answer.ItemsInProgressOfTheUpperUnit, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.CycleTimesOfTheUpperUnit, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.SizeChartOfTheUpperUnit, [Atlas, Storefront], [Comet, Lending], TeamReasons: 2),
            new(Answer.ItemsInProgressOfTheTeam, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.SizeChartOfTheTeam, [Atlas, Storefront], [Comet, Lending], TeamReasons: 2),
            new(Answer.PreviewOfADeliveryRule, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.PreviewOfADeliverySource, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.ItemListOfTheUpperUnit, [Atlas, Storefront], [Comet, Lending], TeamReasons: 2),
            new(Answer.ItemListOfTheTeam, [Atlas, Storefront], [Comet, Lending], TeamReasons: 2),
            new(Answer.ItemListOfAUnitTwoLevelsAboveTheTeams, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.DetailsOfAnItem, [Atlas, Storefront], [Comet, Lending], TeamReasons: 1),
            new(Answer.DetailsOfAnItemAboveTheTeams, [Atlas, Storefront, Digital], [Comet, Lending], TeamReasons: 1),
            new(Answer.DetailsOfAnItemTogetherWithTheItemAboveIt, [Atlas, Storefront, Digital], [Comet, Lending], TeamReasons: 2),
            new(Answer.ActiveDelivery, [Atlas], [Comet], TeamReasons: 2),
            new(Answer.ArchivedDelivery, [Atlas], [Comet], TeamReasons: 1),
        ];

        private static readonly AnswerSeenByTheReader[] AnswersOfTheSettings =
        [
            new(Answer.SettingsAfterASave, [Atlas], [Comet], TeamReasons: 0),
            new(Answer.SettingsOfANewUnit, [], [Comet], TeamReasons: 0),
        ];

        private ServicePortHarness harness = null!;

        private Dictionary<string, int> teams = [];

        private Dictionary<string, int> units = [];

        private bool accessRulesAreOn;

        private bool theProductDecidesTheRights;

        private int timesTheReadersRightsWereAsked;

        private ClaimsPrincipal whoAsks = null!;

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            accessRulesAreOn = true;
            theProductDecidesTheRights = false;
            timesTheReadersRightsWereAsked = 0;
            whoAsks = SystemWideAccessScenario.SignedIn(TheReader);

            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services => RegisterTheProduct(services, queue));
            queue.RunIn(harness.NewScope);

            await GivenTheInstallationHasPrograms();
            GivenTheTeamsAndUnits();
            GivenTheItemsBothTeamsWorkOn();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCaseSource(nameof(AnswersThatListItems))]
        public async Task An_answer_that_lists_items_names_only_what_the_reader_may_read_and_counts_every_Team_without_history(AnswerSeenByTheReader seen)
        {
            var answer = await WhenTheAnswerIsRead(seen.Answer);

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerNames(answer, seen.Readable);
                ThenNothingInTheAnswerNames(answer, seen.Hidden);
                ThenEveryTeamReasonIs(answer, seen.TeamReasons, count: 2, Atlas);
            }
        }

        [TestCaseSource(nameof(AnswersOfTheSettings))]
        public async Task The_answer_to_saving_settings_does_not_name_a_Team_the_reader_may_not_read(AnswerSeenByTheReader seen)
        {
            var answer = await WhenTheAnswerIsRead(seen.Answer);

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerNames(answer, seen.Readable);
                ThenNothingInTheAnswerNames(answer, seen.Hidden);
            }
        }

        [Test]
        public async Task Every_answer_shows_every_name_when_access_rules_are_off()
        {
            accessRulesAreOn = false;

            using (Assert.EnterMultipleScope())
            {
                foreach (var seen in AnswersThatListItems.Concat(AnswersOfTheSettings))
                {
                    var answer = await WhenTheAnswerIsRead(seen.Answer);

                    ThenTheAnswerNames(answer, [.. seen.Readable, .. seen.Hidden]);
                    ThenEveryTeamReasonIs(answer, seen.TeamReasons, count: 2, BothTeams);
                }
            }
        }

        [Test]
        public async Task Saving_the_settings_keeps_an_owning_Team_the_reader_may_not_read()
        {
            await WhenTheAnswerIsRead(Answer.SettingsAfterASave);

            ThenTheOwningTeamStoredIs(Comet, "WHAT: the unit lost its owning Team when a reader who may not read that Team saved the settings. WHY: the reader is not shown the owner, so a save without one is not a wish to clear it. HOW: keep the stored owner when the caller may not read it.");
        }

        [Test]
        public async Task Saving_the_settings_without_an_owning_Team_clears_an_owner_the_reader_may_read()
        {
            GivenStorefrontIsOwnedBy(Atlas);

            await WhenTheSettingsAreSaved(settings => settings["owningTeam"] = null);

            ThenTheOwningTeamStoredIs(null, "WHAT: the unit still has an owning Team after a reader who was shown the owner saved the settings without one. WHY: leaving out an owner you were shown is a wish to clear it. HOW: keep the stored owner only when the caller may not read it.");
        }

        [Test]
        public async Task Saving_the_settings_with_another_owning_Team_stores_it_also_over_an_owner_the_reader_may_not_read()
        {
            await WhenTheSettingsAreSaved(settings => settings["owningTeam"] = new JsonObject { ["id"] = teams[Atlas], ["name"] = Atlas });

            ThenTheOwningTeamStoredIs(Atlas, "WHAT: the owning Team the reader chose was not stored. WHY: a named owner is a choice, whether or not the reader was shown the one before. HOW: put the stored owner back only when the save names none.");
        }

        [TestCase(Atlas, Atlas, TestName = "Saving_the_settings_answers_with_the_Teams_and_the_owner_the_reader_was_shown")]
        [TestCase(Comet, null, TestName = "Saving_the_settings_answers_without_the_owner_the_reader_was_not_shown")]
        public async Task The_answer_to_a_save_shows_the_same_Teams_as_the_settings_that_were_read(string owner, string? shownAsOwner)
        {
            GivenStorefrontIsOwnedBy(owner);

            var before = await WhenTheSettingsAreRead();
            var saved = await WhenTheSettingsAreSaved(_ => { });

            using (Assert.EnterMultipleScope())
            {
                foreach (var (moment, answer) in new[] { ("read", before), ("saved", saved) })
                {
                    Assert.That(
                        TeamsInTheSettings(answer),
                        Is.EqualTo((Atlas, shownAsOwner)),
                        $"WHAT: the settings as {moment} do not show Atlas as the only Team at work and [{shownAsOwner}] as the owner. WHY: the form is filled from either answer, so a save must not add or lose a Team. HOW: name the readable Teams of the settings the same way for a read and for a save. The answer was {answer.Text}");
                }
            }
        }

        [Test]
        public async Task An_item_of_a_Delivery_held_back_only_by_a_Team_the_reader_may_not_read_still_says_that_one_Team_does()
        {
            GivenAtlasHasAForecastFor(ItemInProgress);

            var answer = await WhenTheAnswerIsRead(Answer.ActiveDelivery);

            using (Assert.EnterMultipleScope())
            {
                ThenNothingInTheAnswerNames(answer, Comet);
                ThenEveryTeamReasonIs(answer, expected: 2, count: 1);
            }
        }

        [TestCase(new[] { Comet }, true, 1, new string[0], TestName = "An_archived_Delivery_counts_a_stored_Team_the_reader_may_not_read_without_naming_it")]
        [TestCase(new[] { Atlas, "Nova" }, true, 2, new[] { Atlas }, TestName = "An_archived_Delivery_counts_a_stored_Team_that_no_longer_exists_without_naming_it")]
        [TestCase(new[] { Atlas, "Nova" }, false, 2, new[] { Atlas, "Nova" }, TestName = "An_archived_Delivery_names_a_stored_Team_that_no_longer_exists_to_a_reader_of_every_Team")]
        public async Task An_archived_Delivery_shows_the_stored_names(string[] stored, bool rulesAreOn, int count, string[] named)
        {
            accessRulesAreOn = rulesAreOn;
            await GivenAnArchivedDeliveryThatStored(stored);

            var answer = await WhenTheDeliveriesAreRead();

            using (Assert.EnterMultipleScope())
            {
                ThenNothingInTheAnswerNames(answer, [.. stored.Except(named)]);
                ThenEveryTeamReasonIs(answer, expected: 1, count, named);
            }
        }

        [Test]
        public async Task An_archived_Delivery_that_stored_no_Team_gives_no_reason()
        {
            await GivenAnArchivedDeliveryThatStored([]);

            var answer = await WhenTheDeliveriesAreRead();

            using var document = JsonDocument.Parse(answer.Text);
            Assert.That(
                document.RootElement.GetProperty("archived")[0].TryGetProperty("outlookReasons", out var reasons) ? reasons.GetArrayLength() : -1,
                Is.Zero,
                $"WHAT: the archived Delivery does not answer with an empty list of reasons. WHY: a Delivery that closed with a forecast must not read as one that could not be forecast. HOW: add the Team reason only when Team names were stored. The answer was {answer.Text}");
        }

        [Test]
        public async Task Archiving_a_Delivery_stores_every_Team_without_history_also_those_the_reader_may_not_read()
        {
            await GivenADeliveryIsArchived();

            using var scope = harness.NewScope();
            var record = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<DeliveryClosureRecord>().Single();
            Assert.That(
                JsonSerializer.Deserialize<string[]>(record.TeamsWithoutForecastJson ?? "[]"),
                Is.EquivalentTo(BothTeams),
                "WHAT: the record of the archived Delivery does not hold both Teams. WHY: it is written once for every later reader, so what the person who archived may read must not shape it. HOW: filter the names when the record is read, never when it is written.");
        }

        [Test]
        public async Task A_key_limited_to_Atlas_and_Storefront_is_shown_no_other_name_although_its_owner_may_read_everything()
        {
            var key = GivenAKeyOfTheSystemAdminLimitedToAtlasAndStorefront();

            whoAsks = SystemWideAccessScenario.SignedIn(TheSystemAdmin);
            var shownToTheOwner = await WhenTheAnswerIsRead(Answer.ItemsInProgressOfTheUpperUnit);
            whoAsks = key;
            var shownToTheKey = await WhenTheAnswerIsRead(Answer.ItemsInProgressOfTheUpperUnit);

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerNames(shownToTheOwner, Atlas, Storefront, Comet, Lending);
                ThenTheAnswerNames(shownToTheKey, Atlas, Storefront);
                ThenNothingInTheAnswerNames(shownToTheKey, Comet, Lending);
            }
        }

        [Test]
        public async Task The_readers_rights_are_asked_at_most_twice_however_many_items_are_listed()
        {
            var answer = await WhenTheAnswerIsRead(Answer.SizeChartOfTheUpperUnit);

            using (Assert.EnterMultipleScope())
            {
                ThenEveryTeamReasonIs(answer, expected: 2, count: 2, Atlas);
                Assert.That(
                    timesTheReadersRightsWereAsked,
                    Is.InRange(1, 2),
                    $"WHAT: listing two items asked for the reader's rights {timesTheReadersRightsWereAsked} times. WHY: a question per item makes a long list slow to open. HOW: ask once for all Teams and once for all upper units of the listed items.");
            }
        }

        // --- Given ---

        private void RegisterTheProduct(IServiceCollection services, QueueThatRunsAtOnce queue)
        {
            services.AddForecasting();
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
            services.AddPromises();
            services.AddScoped<IUnitDirectory, UnitDirectory>();
            services.AddScoped(_ => DeliveryRoutesAtThePort.ConnectorsOffering(ReleaseSource, "Release", _ => new DeliverySourceSnapshot("Release 3.0", Now.AddDays(25), [ItemInProgress])));
            services.AddScoped(_ => NoItemHasAPlace());
            services.AddScoped(_ => EveryMoveIsAllowed());
            services.AddScoped<IFeatureListService, FeatureListService>();
            services.AddScoped<FeatureDependencyRendering>();
            services.AddScoped<FeatureListActiveWork>();
            services.AddScoped<FeatureListOwners>();
            services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, GroupClaimName = SystemWideAccessScenario.GroupClaim }));
            services.AddScoped(provider => PeopleWhoSignedInBefore(provider.GetRequiredService<LighthouseAppContext>()));
            services.AddScoped(provider => theProductDecidesTheRights
                ? ActivatorUtilities.CreateInstance<RbacAdministrationService>(provider)
                : TheReadersRights());
        }

        private async Task GivenTheInstallationHasPrograms()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using (var levels = harness.NewScope())
            {
                await levels.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Change", "Changes"));
            }

            using var mapping = harness.NewScope();
            await mapping.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(JiraId(mapping.ServiceProvider), new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = ["User Story", "Bug"],
                    [LevelId.Portfolio] = ["Epic"],
                    [Programs] = ["Change"],
                }),
                CancellationToken.None);
        }

        private void GivenTheTeamsAndUnits()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            var atlas = ATeam(Atlas, jira);
            var comet = ATeam(Comet, jira);
            context.Teams.AddRange(atlas, comet);
            context.SaveChanges();

            var storefront = AnUpperUnit(Storefront, jira, "Epic");
            storefront.OwningTeam = comet;
            var lending = AnUpperUnit(Lending, jira, "Epic");
            var digital = AnUpperUnit(Digital, jira, "Change");
            digital.PlaceOnUpperLevel(Programs);
            context.Portfolios.AddRange(storefront, lending, digital);
            context.SaveChanges();

            teams = new() { [Atlas] = atlas.Id, [Comet] = comet.Id };
            units = new() { [Storefront] = storefront.Id, [Lending] = lending.Id, [Digital] = digital.Id };
        }

        // The finished item was closed in the tracker while both Teams still had work open below it.
        private void GivenTheItemsBothTeamsWorkOn()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var held = context.Portfolios.Where(unit => unit.Name == Storefront || unit.Name == Lending).ToList();
            var both = context.Teams.Where(team => BothTeams.Contains(team.Name)).ToList();

            var change = AnItem(ItemAboveTheTeams, "Portal relaunch", "Change", string.Empty, closed: null);
            change.UpperUnits.Add(context.Portfolios.Single(unit => unit.Name == Digital));
            var inProgress = AnItem(ItemInProgress, "Pay by invoice", "Epic", ItemAboveTheTeams, closed: null);
            var finished = AnItem(FinishedItem, "Address search", "Epic", string.Empty, closed: Now.AddDays(-3));
            foreach (var item in new[] { inProgress, finished })
            {
                item.UpperUnits.AddRange(held);
                both.ForEach(team => item.AddOrUpdateWorkForTeam(team, 2, 3));
            }

            context.Features.AddRange(change, inProgress, finished);
            context.WorkItems.Add(new WorkItem
            {
                ReferenceId = "WI-1",
                Name = "Print the invoice",
                Type = "User Story",
                ParentReferenceId = ItemInProgress,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                StartedDate = Now.AddDays(-4),
                Order = "WI-1",
                Team = both.Single(team => team.Name == Atlas),
            });
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private void GivenStorefrontIsOwnedBy(string team)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Portfolios.Single(unit => unit.Name == Storefront).OwningTeamId = teams[team];
            context.SaveChanges();
        }

        private void GivenAtlasHasAForecastFor(string reference)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Set<WhenForecast>().Add(new WhenForecast(new Dictionary<int, int> { [10] = 100 })
            {
                FeatureId = context.Features.Single(item => item.ReferenceId == reference).Id,
                TeamId = teams[Atlas],
                NumberOfItems = 2,
                HasSufficientData = true,
                CreationTime = Now,
            });
            context.SaveChanges();
        }

        private int GivenADelivery()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var delivery = new Delivery("Winter release", Now.AddDays(25), units[Storefront]);
            delivery.ReplaceFeatures([context.Features.Single(item => item.ReferenceId == ItemInProgress).Id]);
            context.Deliveries.Add(delivery);
            context.SaveChanges();
            return delivery.Id;
        }

        private async Task GivenADeliveryIsArchived()
        {
            var deliveryId = GivenADelivery();
            using var scope = harness.NewScope();
            var archived = await AsTheHostBuildsIt<DeliveriesController>(scope.ServiceProvider).ArchiveDelivery(deliveryId, null);
            Assert.That(archived, Is.InstanceOf<OkResult>(), "the Delivery must be archived before the scenario's step");
        }

        private async Task GivenAnArchivedDeliveryThatStored(string[] teamNames)
        {
            await GivenADeliveryIsArchived();
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Set<DeliveryClosureRecord>().Single().TeamsWithoutForecastJson = teamNames.Length == 0 ? null : JsonSerializer.Serialize(teamNames);
            await context.SaveChangesAsync();
        }

        private ClaimsPrincipal GivenAKeyOfTheSystemAdminLimitedToAtlasAndStorefront()
        {
            theProductDecidesTheRights = true;
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var owner = new UserProfile { Subject = TheSystemAdmin, SubjectClaimType = "sub", DisplayName = "Alex Chen" };
            context.UserProfiles.Add(owner);
            context.SaveChanges();
            context.UserPermissions.Add(new UserPermission { UserProfileId = owner.Id, Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System, ScopeId = null });
            var key = new ApiKey { Name = "Report of the week", KeyHash = "hash", Salt = "salt", CreatedByUser = "Alex Chen", OwnerUserProfileId = owner.Id, OwnerSubject = TheSystemAdmin, CreatedAt = Now };
            context.ApiKeys.Add(key);
            context.SaveChanges();
            context.ApiKeyPermissions.AddRange(
                new ApiKeyPermission { ApiKeyId = key.Id, Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = teams[Atlas], GrantedAt = Now },
                new ApiKeyPermission { ApiKeyId = key.Id, Role = UserRole.Viewer, ScopeType = PermissionScopeType.Portfolio, ScopeId = units[Storefront], GrantedAt = Now });
            context.SaveChanges();
            return SystemWideAccessScenario.TheKey(TheSystemAdmin, key.Id);
        }

        // --- When ---

        private async Task<AnswerText> WhenTheAnswerIsRead(Answer answer)
        {
            switch (answer)
            {
                case Answer.ActiveDelivery:
                    GivenADelivery();
                    return await WhenTheDeliveriesAreRead("active");
                case Answer.ArchivedDelivery:
                    await GivenADeliveryIsArchived();
                    return await WhenTheDeliveriesAreRead("archived");
                case Answer.SettingsAfterASave:
                    return await WhenTheSettingsAreSaved(_ => { });
                case Answer.SettingsOfANewUnit:
                    return await WhenAUnitOwnedByCometIsCreated();
            }

            var (monthAgo, today) = (Now.AddDays(-30), Now);

            return answer switch
            {
                Answer.ItemsInProgressOfTheUpperUnit => await Read<PortfolioMetricsController>(async metrics => Of(await metrics.GetInProgressFeatures(units[Storefront], today))),
                Answer.CycleTimesOfTheUpperUnit => await Read<PortfolioMetricsController>(async metrics => Of(await metrics.GetCycleTimeData(units[Storefront], monthAgo, today))),
                Answer.SizeChartOfTheUpperUnit => await Read<PortfolioMetricsController>(async metrics => Of(await metrics.GetAllFeaturesForSizeChart(units[Storefront], monthAgo, today))),
                Answer.ItemsInProgressOfTheTeam => await Read<TeamMetricsController>(async metrics => Of(await metrics.GetFeaturesInProgress(teams[Atlas], today))),
                Answer.SizeChartOfTheTeam => await Read<TeamFeatureSizeMetricsController>(async metrics => Of(await metrics.GetAllFeaturesForSizeChart(teams[Atlas], monthAgo, today))),
                Answer.PreviewOfADeliveryRule => await Read<DeliveryRulesController>(rules => rules.Validate(units[Storefront], new ValidateDeliveryRulesRequest
                {
                    Rules = [new WorkItemRuleCondition { FieldKey = "feature.referenceid", Operator = "equals", Value = ItemInProgress }],
                })),
                Answer.PreviewOfADeliverySource => await Read<DeliverySourcesController>(sources => sources.Preview(units[Storefront], ReleaseSource, new PreviewDeliverySourceRequest { SourceReference = "10007" })),
                Answer.ItemListOfTheUpperUnit => await Read<UnitController>(async unit => Of(await unit.Items(LevelId.Portfolio.ToNumber(), units[Storefront]))),
                Answer.ItemListOfTheTeam => await Read<UnitController>(async unit => Of(await unit.Items(LevelId.Team.ToNumber(), teams[Atlas]))),
                Answer.ItemListOfAUnitTwoLevelsAboveTheTeams => await Read<UnitController>(async unit => Of(await unit.Items(Programs.ToNumber(), units[Digital]))),
                Answer.DetailsOfAnItem => await Read<FeaturesController>(async items => Of(await items.GetFeatureDetailsById([ItemId(ItemInProgress)]))),
                Answer.DetailsOfAnItemAboveTheTeams => await Read<FeaturesController>(async items => Of(await items.GetFeatureDetailsById([ItemId(ItemAboveTheTeams)]))),
                Answer.DetailsOfAnItemTogetherWithTheItemAboveIt => await Read<FeaturesController>(async items => Of(await items.GetFeatureDetailsById([ItemId(ItemInProgress), ItemId(ItemAboveTheTeams)]))),
                _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "the scenario does not know how to read this answer"),
            };
        }

        private Task<AnswerText> WhenTheDeliveriesAreRead() => Read<DeliveriesController>(deliveries => deliveries.GetByUpperUnit(units[Storefront]));

        private async Task<AnswerText> WhenTheDeliveriesAreRead(string part)
        {
            var deliveries = await WhenTheDeliveriesAreRead();
            using var document = JsonDocument.Parse(deliveries.Text);
            return new AnswerText(document.RootElement.GetProperty(part).GetRawText());
        }

        private Task<AnswerText> WhenTheSettingsAreRead() => Read<UnitController>(unit => unit.Settings(LevelId.Portfolio.ToNumber(), units[Storefront]));

        private async Task<AnswerText> WhenTheSettingsAreSaved(Action<JsonObject> change)
        {
            var settings = JsonNode.Parse((await WhenTheSettingsAreRead()).Text)!.AsObject();
            change(settings);
            return await Read<UnitController>(unit => unit.Save(LevelId.Portfolio.ToNumber(), units[Storefront], JsonSerializer.SerializeToElement(settings)));
        }

        private async Task<AnswerText> WhenAUnitOwnedByCometIsCreated()
        {
            using var reading = harness.NewScope();
            var form = new PortfolioSettingDto
            {
                Name = "Returns",
                DataRetrievalValue = "project = PAY AND unit = Returns",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                WorkTrackingSystemConnectionId = JiraId(reading.ServiceProvider),
                OwningTeam = new EntityReferenceDto(teams[Comet], Comet),
            };
            return await Read<UnitsController>(collection => collection.Create(LevelId.Portfolio.ToNumber(), JsonSerializer.SerializeToElement(form, AsTheProductWritesIt), CancellationToken.None));
        }

        private async Task<AnswerText> Read<TController>(Func<TController, Task<IActionResult>> ask)
            where TController : ControllerBase
        {
            using var scope = harness.NewScope();
            var answer = await ask(AsTheHostBuildsIt<TController>(scope.ServiceProvider));
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), $"the scenario's step must be answered with success; it was answered with {JsonSerializer.Serialize((answer as ObjectResult)?.Value, AsTheProductWritesIt)}");
            return new AnswerText(JsonSerializer.Serialize(((OkObjectResult)answer).Value, AsTheProductWritesIt));
        }

        private static IActionResult Of<T>(ActionResult<T> answer) => answer.Result ?? new OkObjectResult(answer.Value);

        // --- Then ---

        private static void ThenTheAnswerNames(AnswerText answer, params string[] names)
            => Assert.That(
                names.Where(name => !answer.Text.Contains(name, StringComparison.Ordinal)),
                Is.Empty,
                $"WHAT: the answer leaves out a name its reader may read. WHY: only what a reader may not read is left out, and with access rules off nothing is. HOW: ask for the reader's rights on every Team and upper unit the answer holds, and keep the names of the readable ones. The answer was {answer.Text}");

        private static void ThenNothingInTheAnswerNames(AnswerText answer, params string[] hidden)
            => Assert.That(
                hidden.Where(name => answer.Text.Contains(name, StringComparison.Ordinal)),
                Is.Empty,
                $"WHAT: the answer names a Team or an upper unit its reader may not read. WHY: a reader never learns the name of a unit they may not read. HOW: name only the units the reader's rights allow, wherever the answer carries a name. The answer was {answer.Text}");

        private static void ThenEveryTeamReasonIs(AnswerText answer, int expected, int count, params string[] named)
            => Assert.That(
                answer.TeamReasons(),
                Is.EqualTo(Enumerable.Repeat($"{count} without history, named: {string.Join(", ", named)}", expected)),
                $"WHAT: the answer does not hold {expected} Team reasons that each count {count} and name [{string.Join(", ", named)}]. WHY: whether an item can be forecast does not depend on who reads it, so the count holds every Team without history and only the names follow the reader's rights. HOW: count the Teams before the names are filtered, and answer with outlookReasons wherever an answer says what holds an item back. The answer was {answer.Text}");

        private void ThenTheOwningTeamStoredIs(string? team, string message)
        {
            using var scope = harness.NewScope();
            Assert.That(
                scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(unit => unit.Name == Storefront).OwningTeamId,
                Is.EqualTo(team is null ? (int?)null : teams[team]),
                message);
        }

        private static (string AtWork, string? Owner) TeamsInTheSettings(AnswerText answer)
        {
            var settings = JsonNode.Parse(answer.Text)!;
            var atWork = settings["involvedTeams"]!.AsArray().Select(team => team!["name"]!.GetValue<string>());
            return (string.Join(", ", atWork), settings["owningTeam"]?["name"]?.GetValue<string>());
        }

        // --- The services of the product and the reader's rights ---

        private T AsTheHostBuildsIt<T>(IServiceProvider services)
            where T : ControllerBase
        {
            var controller = (T)Built(typeof(T), services)!;
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = whoAsks } };
            return controller;
        }

        // What the container does not hold is made from what it holds, and an interface nobody registered is one these
        // answers do not use.
        private static object? Built(Type type, IServiceProvider services)
        {
            if (type == typeof(SettingBodies))
            {
                return new SettingBodies(Options.Create(new JsonOptions()));
            }

            var constructor = type.GetConstructors().Single();
            var arguments = constructor.GetParameters().Select(parameter => WhatTheContainerBuilds(services, parameter.ParameterType)
                ?? (parameter.ParameterType.IsInterface || parameter.ParameterType.IsAbstract
                    ? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(parameter.ParameterType))!).Object
                    : Built(parameter.ParameterType, services)));
            return constructor.Invoke([.. arguments]);
        }

        private static object? WhatTheContainerBuilds(IServiceProvider services, Type type)
        {
            try
            {
                return services.GetService(type);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        // As the product answers: of the units asked about, those the person who asks may read, or all of them while access
        // rules are off. Anyone but the reader may read nothing.
        private IRbacAdministrationService TheReadersRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights
                .Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal who, IEnumerable<int> asked, CancellationToken _) => Readable(who, asked, teams[Comet]));
            rights
                .Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal who, IEnumerable<int> asked, CancellationToken _) => Readable(who, asked, units[Lending]));
            rights
                .Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            return rights.Object;
        }

        private IReadOnlyList<int> Readable(ClaimsPrincipal who, IEnumerable<int> asked, int hidden)
        {
            timesTheReadersRightsWereAsked++;
            if (!accessRulesAreOn)
            {
                return [.. asked.Distinct()];
            }

            return who.FindFirst("sub")?.Value == TheReader ? [.. asked.Distinct().Where(id => id != hidden)] : [];
        }

        private static ICurrentUserProfileService PeopleWhoSignedInBefore(LighthouseAppContext context)
        {
            var people = new Mock<ICurrentUserProfileService>();
            people
                .Setup(service => service.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
                .Returns((ClaimsPrincipal who, CancellationToken cancellationToken) =>
                {
                    var subject = who.FindFirst("sub")?.Value;
                    return context.UserProfiles.SingleOrDefaultAsync(profile => profile.Subject == subject, cancellationToken);
                });
            return people.Object;
        }

        private static IFeaturePositionMap NoItemHasAPlace()
        {
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            return positions.Object;
        }

        private static IFeatureMoveAuthorization EveryMoveIsAllowed()
        {
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves
                .Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        // --- Fixture builders ---

        private static int JiraId(IServiceProvider services)
            => services.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == "letpeoplework.atlassian.net").Id;

        private int ItemId(string reference)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Single(item => item.ReferenceId == reference).Id;
        }

        private static Team ATeam(string name, int connection)
            => new()
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = "project = PAY",
                WorkItemTypes = ["User Story"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };

        private static Portfolio AnUpperUnit(string name, int connection, string type)
            => new()
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = "project = PAY",
                WorkItemTypes = [type],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };

        private static Feature AnItem(string reference, string name, string type, string parent, DateTime? closed)
            => new(new WorkItemBase
            {
                ReferenceId = reference,
                Name = name,
                Type = type,
                ParentReferenceId = parent,
                State = closed is null ? "In Progress" : "Done",
                StateCategory = closed is null ? StateCategories.Doing : StateCategories.Done,
                StartedDate = Now.AddDays(-12),
                ClosedDate = closed,
                Order = reference,
            }, []);

        public enum Answer
        {
            ItemsInProgressOfTheUpperUnit,
            CycleTimesOfTheUpperUnit,
            SizeChartOfTheUpperUnit,
            ItemsInProgressOfTheTeam,
            SizeChartOfTheTeam,
            PreviewOfADeliveryRule,
            PreviewOfADeliverySource,
            ItemListOfTheUpperUnit,
            ItemListOfTheTeam,
            ItemListOfAUnitTwoLevelsAboveTheTeams,
            DetailsOfAnItem,
            DetailsOfAnItemAboveTheTeams,
            DetailsOfAnItemTogetherWithTheItemAboveIt,
            ActiveDelivery,
            ArchivedDelivery,
            SettingsAfterASave,
            SettingsOfANewUnit,
        }

        /// <summary>One answer of the product, the names its reader may read in it, those they may not, and how many reasons in it speak of Teams.</summary>
        public sealed record AnswerSeenByTheReader(Answer Answer, string[] Readable, string[] Hidden, int TeamReasons)
        {
            public override string ToString() => Answer.ToString();
        }

        private sealed record AnswerText(string Text)
        {
            /// <summary>Every reason in the answer that speaks of Teams without a throughput history, wherever it stands.</summary>
            public List<string> TeamReasons()
            {
                using var document = JsonDocument.Parse(Text);
                return [.. Below(document.RootElement)
                    .Where(element => element.ValueKind == JsonValueKind.Object && element.TryGetProperty("kind", out var kind) && kind.ValueKind == JsonValueKind.String && kind.GetString() == "TeamHasNoForecast")
                    .Select(reason => $"{reason.GetProperty("count").GetInt32()} without history, named: {string.Join(", ", reason.GetProperty("names").EnumerateArray().Select(name => name.GetString()))}")];
            }

            private static IEnumerable<JsonElement> Below(JsonElement element)
            {
                yield return element;
                var children = element.ValueKind switch
                {
                    JsonValueKind.Object => element.EnumerateObject().Select(property => property.Value),
                    JsonValueKind.Array => element.EnumerateArray(),
                    _ => Enumerable.Empty<JsonElement>(),
                };
                foreach (var below in children.SelectMany(Below))
                {
                    yield return below;
                }
            }
        }
    }
}
