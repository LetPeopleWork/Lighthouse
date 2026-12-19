using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.API;

namespace Lighthouse.Backend.Tests.API.Integration.Reports
{
    /// <summary>
    /// Reads and makes a Team's reports by calling the Reports services, with no web host: each scenario gets a
    /// database of its own and the real report services over the real repositories. The instance has no premium
    /// licence and believes it is nine in the morning of Friday 2 Oct 2026 in Europe/Zurich, as the hosted
    /// Reports scenarios do. Who may make a report is the route's rule, not the service's, so no sign-in is involved.
    /// </summary>
    public abstract class ReportsAtThePortTest
    {
        private static readonly TimeZoneInfo InstanceZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        private static readonly DateTimeOffset NineInTheMorningOnFriday2Oct2026
            = new(2026, 10, 2, 9, 0, 0, InstanceZone.GetUtcOffset(new DateTime(2026, 10, 2, 9, 0, 0)));

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            harness = new ServicePortHarness(Register);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            harness.Dispose();
        }

        /// <summary>A Team is stored that keeps its finished Work Items for this many days, or for ever when it is 0.</summary>
        protected ReportOwner ATeam(string name, int keepsFinishedItemsForDays = 365)
        {
            using var scope = harness.NewScope();

            var team = new Team
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection
                {
                    Name = $"Connection {Guid.NewGuid():N}",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
                DataRetrievalValue = "project = LIGHTSPEED",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                DoneItemsCutoffDays = keepsFinishedItemsForDays,
            };

            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            teams.Add(team);
            teams.Save().GetAwaiter().GetResult();

            return new ReportOwner(UnitId.ForTeam(team.Id));
        }

        /// <summary>A Portfolio is stored that keeps its finished Features for a year.</summary>
        protected ReportOwner APortfolio(string name)
        {
            using var scope = harness.NewScope();

            var portfolio = new Portfolio
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection
                {
                    Name = $"Connection {Guid.NewGuid():N}",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
                DataRetrievalValue = "project = APOLLO",
                DoneItemsCutoffDays = 365,
            };

            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            portfolios.Add(portfolio);
            portfolios.Save().GetAwaiter().GetResult();

            return new ReportOwner(UnitId.ForPortfolio(portfolio.Id));
        }

        /// <summary>An upper unit is stored on the given level above the Teams, and is named by that level and its number.</summary>
        protected ReportOwner AnUpperUnitOn(LevelId level, string name)
        {
            using var scope = harness.NewScope();

            var unit = new Portfolio
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection
                {
                    Name = $"Connection {Guid.NewGuid():N}",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
                DataRetrievalValue = $"project = {name.ToUpperInvariant().Replace(' ', '_')}",
                DoneItemsCutoffDays = 365,
            };
            unit.PlaceOnUpperLevel(level);

            var units = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            units.Add(unit);
            units.Save().GetAwaiter().GetResult();

            return new ReportOwner(new UnitId(level, unit.Id));
        }

        /// <summary>
        /// The owner of the reports of the unit with this number on this level, as a route that names a level and a unit
        /// asks for it, or null when no unit with that number sits on that level.
        /// </summary>
        protected ReportOwner? TheReportOwnerOn(LevelId level, int number)
        {
            using var scope = harness.NewScope();
            var lookup = scope.ServiceProvider.GetRequiredService<IReportOwnerLookup>();
            var onLevel = typeof(IReportOwnerLookup).GetMethod("OnLevel", [typeof(LevelId), typeof(int)]);
            Assert.That(onLevel, Is.Not.Null, "WHAT: the report owners cannot be asked for the unit with a number on a given level. WHY: a report route names its owner by level and number, and a unit on a level above the Teams must be found on its own level and nowhere else. HOW: let the report owner lookup resolve a level and a number to the owner on that level, or to none.");
            return (ReportOwner?)onLevel!.Invoke(lookup, [level, number]);
        }

        /// <summary>Every report the caller may read, listed across their owners as the all-reports page lists them.</summary>
        protected IReadOnlyList<ReportSummary> TheReportsListedAcross(params ReportOwner[] readable)
        {
            using var scope = harness.NewScope();
            var listed = scope.ServiceProvider.GetRequiredService<IReportQueries>().ListAcross(readable);
            Assert.That(listed.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the reports could not be listed: {listed.Status} {listed.Code}");
            return listed.Value!.Reports;
        }

        /// <summary>
        /// The forecasts of an upper unit are refreshed as its page asks, by its number, and the answer is returned with
        /// what was queued: the units whose forecast inputs were marked stale and the numbers whose forecast was started.
        /// </summary>
        protected async Task<ForecastRefresh> RefreshTheForecastsOf(int number)
        {
            using var scope = harness.NewScope();
            var invalidated = new List<UnitId>();
            var started = new List<int>();

            var fingerprints = new Mock<IForecastInputFingerprintStore>();
            fingerprints.Setup(store => store.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => invalidated.AddRange(units))
                .Returns(Task.CompletedTask);
            var updater = new Mock<IForecastUpdater>();
            updater.Setup(forecasts => forecasts.TriggerImmediateUpdate(It.IsAny<int>())).Callback<int>(started.Add);

            var controller = new ForecastController(
                updater.Object,
                Mock.Of<IForecastService>(),
                scope.ServiceProvider.GetRequiredService<IUnitReader>(),
                Mock.Of<IFeatureWorkReader>(),
                Mock.Of<ITeamMetricsService>(),
                Mock.Of<IBlackoutPeriodService>(),
                scope.ServiceProvider.GetRequiredService<ILighthouseClock>(),
                fingerprints.Object,
                Mock.Of<IForecastThroughput>());

            var answer = await controller.UpdateForecastForProject(number, CancellationToken.None);
            return new ForecastRefresh(answer, invalidated, started);
        }

        /// <summary>What refreshing a unit's forecasts answered, and what it queued.</summary>
        protected sealed record ForecastRefresh(Microsoft.AspNetCore.Mvc.ActionResult Answer, IReadOnlyList<UnitId> MarkedStale, IReadOnlyList<int> Started);

        /// <summary>
        /// The owner starts this many Work Items (a Portfolio, Features) on one day; they finish on <paramref name="finishedOn"/>,
        /// or are still in progress when it is not given.
        /// </summary>
        protected void TheOwnerStarted(ReportOwner owner, int count, DateOnly startedOn, DateOnly? finishedOn = null)
        {
            using var scope = harness.NewScope();
            var done = finishedOn is not null;
            var stateCategory = done ? StateCategories.Done : StateCategories.Doing;
            static DateTime During(DateOnly day) => day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);

            if (!owner.Unit.IsUpper)
            {
                var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(owner.Id)!;
                var workItems = scope.ServiceProvider.GetRequiredService<IWorkItemRepository>();
                for (var i = 0; i < count; i++)
                {
                    workItems.Add(new WorkItem
                    {
                        Team = team,
                        TeamId = team.Id,
                        ReferenceId = $"WI-{Guid.NewGuid():N}",
                        Name = "Work Item",
                        Type = "User Story",
                        State = done ? "Done" : "In Progress",
                        StateCategory = stateCategory,
                        CreatedDate = During(startedOn.AddDays(-1)),
                        StartedDate = During(startedOn),
                        ClosedDate = done ? During(finishedOn!.Value) : null,
                        Order = "1",
                    });
                }

                workItems.Save().GetAwaiter().GetResult();
                return;
            }

            var portfolio = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetById(owner.Id)!;
            var features = scope.ServiceProvider.GetRequiredService<IFeatureRepository>();
            for (var i = 0; i < count; i++)
            {
                var feature = new Feature
                {
                    ReferenceId = $"FT-{Guid.NewGuid():N}",
                    Name = "Feature",
                    Type = "Epic",
                    State = done ? "Done" : "In Progress",
                    StateCategory = stateCategory,
                    CreatedDate = During(startedOn.AddDays(-1)),
                    StartedDate = During(startedOn),
                    ClosedDate = done ? During(finishedOn!.Value) : null,
                    Order = "1",
                };
                feature.UpperUnits.Add(portfolio);
                features.Add(feature);
            }

            features.Save().GetAwaiter().GetResult();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        /// <summary>A made report is read back as the route that opens one reads it.</summary>
        protected ReportOutcome<ReportRead> ReadAReport(ReportOwner owner, int reportId)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportQueries>().Get(owner, reportId);
        }

        /// <summary>The types of report the owner may make, as the route that lists them reads them.</summary>
        protected ReportOutcome<ReportTemplatesRead> TheTypesOfReportFor(ReportOwner owner)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportQueries>().Templates(owner);
        }

        /// <summary>The report is asked for as the route that creates one asks, and the outcome is returned as it is, created or refused.</summary>
        protected async Task<ReportOutcome<ReportRead>> CreateAReport(ReportOwner owner, NewReport request)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportCommands>().Create(owner, request);
        }

        /// <summary>A person who has signed in is stored, as the sign-in stores one, and their profile id is returned.</summary>
        protected int ASignedInProfile(string displayName)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var profile = new UserProfile
            {
                Subject = displayName.ToLowerInvariant(),
                SubjectClaimType = "sub",
                DisplayName = displayName,
                CreatedAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow,
            };
            context.UserProfiles.Add(profile);
            context.SaveChanges();
            return profile.Id;
        }

        /// <summary>A report is made for the owner, as the route that creates one asks, and its id is returned.</summary>
        protected async Task<int> AReportOf(ReportOwner owner)
        {
            var created = await CreateAReport(owner, new NewReport(
                "then-and-now", "Started against finished", ["arrivals"], new NewThenAndNow(new DateOnly(2026, 7, 31), 30, 30)));
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report was not created: {created.Code}");
            return created.Value!.Id;
        }

        /// <summary>A note is added as the route that adds one asks, and the outcome is returned as it is: the note, no such report, or a refusal.</summary>
        protected async Task<ReportOutcome<ReportNoteRead>> AddANote(ReportOwner owner, int reportId, ReportNoteCaller caller, string? text, DateTime writtenAt)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportNoteCommands>().Add(owner, reportId, caller, text, writtenAt);
        }

        /// <summary>The notes of a report as the live report lists them, or the outcome that says why it cannot.</summary>
        protected ReportOutcome<IReadOnlyList<ReportNoteRead>> ReadTheNotes(ReportOwner owner, int reportId)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportNoteQueries>().List(owner, reportId);
        }

        /// <summary>The text of a note is changed as the route that changes one asks, and the outcome is returned as it is: the changed note, no such note, or a refusal.</summary>
        protected async Task<ReportOutcome<ReportNoteRead>> ChangeANote(ReportOwner owner, int reportId, int noteId, ReportNoteCaller caller, string? text, DateTime changedAt)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportNoteCommands>().Edit(owner, reportId, noteId, caller, text, changedAt);
        }

        /// <summary>A note is deleted as the route that deletes one asks, and the outcome is returned as it is: the removed note, no such note, or a refusal.</summary>
        protected async Task<ReportOutcome<ReportNoteRead>> DeleteANote(ReportOwner owner, int reportId, int noteId, ReportNoteCaller caller)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportNoteCommands>().Delete(owner, reportId, noteId, caller);
        }

        /// <summary>A note is read for a change, somebody else may delete it before the change is saved, and whether the change was saved is returned.</summary>
        protected async Task<bool> SavedAChangeWhile(ReportOwner owner, int reportId, int noteId, bool theNoteIsDeletedMeanwhile)
        {
            using var scope = harness.NewScope();
            var store = scope.ServiceProvider.GetRequiredService<IReportNoteStore>();
            var note = store.FindForEdit(owner, reportId, noteId);
            Assert.That(note, Is.Not.Null, "the note must be there to be read for a change");
            if (theNoteIsDeletedMeanwhile)
            {
                await DeleteANote(owner, reportId, noteId, new ReportNoteCaller.Anonymous());
            }

            note!.Revise("Changed meanwhile", DateTime.UtcNow);
            return await store.TrySave();
        }

        /// <summary>The notes of a report as the live report lists them for this caller, each saying whether the caller may change it.</summary>
        protected ReportOutcome<IReadOnlyList<ReportNoteRead>> ReadTheNotesAs(ReportOwner owner, int reportId, ReportNoteCaller caller)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportNoteQueries>().List(owner, reportId, caller);
        }

        /// <summary>Which notes of a report the caller is offered a change or a delete on, by text, newest first.</summary>
        protected IReadOnlyList<(string Text, bool CanModify)> TheNotesAsOfferedTo(ReportOwner owner, int reportId, ReportNoteCaller caller)
        {
            var read = ReadTheNotesAs(owner, reportId, caller);
            Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the notes could not be read: {read.Status} {read.Code}");
            return [.. read.Value!.Select(note => (note.Text, note.CanModify))];
        }

        /// <summary>One note as a reader sees it: the text, the instance's day it was written and edited, and who wrote it.</summary>
        protected sealed record ShownNote(string Text, DateOnly WrittenOn, DateOnly? EditedOn, string? Author);

        /// <summary>The notes a report lists, as a reader sees them, newest first; the days are worked out as the notes route works them out.</summary>
        protected IReadOnlyList<ShownNote> TheNotesListed(ReportOwner owner, int reportId)
        {
            var read = ReadTheNotes(owner, reportId);
            Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the notes could not be read: {read.Status} {read.Code}");
            using var scope = harness.NewScope();
            var clock = scope.ServiceProvider.GetRequiredService<ILighthouseClock>();
            return [.. read.Value!.Select(note =>
            {
                var shown = ReportNoteDto.From(note, clock);
                return new ShownNote(note.Text, shown.CreatedOn, shown.LastEditedOn, note.AuthorDisplayName);
            })];
        }

        /// <summary>The report is deleted as the route that deletes one asks.</summary>
        protected async Task<ReportOutcomeStatus> DeleteTheReport(ReportOwner owner, int reportId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportCommands>().Delete(owner, reportId);
        }

        /// <summary>The reports are deleted together, as the bulk removal asks, by somebody who may change every owner's reports.</summary>
        protected async Task<IReadOnlyList<ReportRemovalOutcome>> RemoveTheReportsTogether(params int[] reportIds)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportBulkRemover>().RemoveEach(reportIds, new EveryOwnerMayBeChanged());
        }

        /// <summary>The Team is deleted, as the Teams page deletes one.</summary>
        protected void DeleteTheTeam(ReportOwner team)
        {
            using var scope = harness.NewScope();
            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            teams.Remove(team.Id);
            teams.Save().GetAwaiter().GetResult();
        }

        private sealed class EveryOwnerMayBeChanged : IReportOwnerWriteAccess
        {
            public Task<bool> MayWriteAsync(ReportOwner owner) => Task.FromResult(true);
        }

        /// <summary>What every scenario of this base adds to the harness, read without building or resolving any of it.</summary>
        internal static IServiceCollection WhatItRegisters
        {
            get
            {
                var services = new ServiceCollection();
                Register(services);
                return services;
            }
        }

        private static void Register(IServiceCollection services)
        {
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(NineInTheMorningOnFriday2Oct2026, InstanceZone));
            services.AddSingleton(TimeProvider.System);
            services.AddScoped(_ => NoPremiumLicence());
            services.AddScoped(_ => RefreshSettingsOfTeamsAndPortfolios());
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IUpperUnitMetricsService, UpperUnitMetricsService>();
            services.AddScoped<ItemSizes>();
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            services.AddScoped<TeamRepository>();

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<FeatureRepository>();
            services.AddScoped<IFeatureRepository>(provider => provider.GetRequiredService<FeatureRepository>());
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<IRecurringBlackoutRuleService, RecurringBlackoutRuleService>();
            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<ForecastFilterRuleService>();
            services.AddScoped<IForecastFilterRuleService>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<ForecastingAnswersToFlowMetrics>();
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddLeafCapacity();
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();

            services.AddScoped<ReportRepository>();
            services.AddScoped<IReportReader>(provider => provider.GetRequiredService<ReportRepository>());
            services.AddScoped<IReportWriter>(provider => provider.GetRequiredService<ReportRepository>());
            services.AddScoped<IReportOwnerLookup, ReportOwnerLookup>();
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery, Lighthouse.Backend.Tests.TestDoubles.StructureNotBuilt>(services);
            services.AddScoped<IUnitReader, UnitReader>();
            services.AddScoped<LeafUnitReportMetricSeries>();
            services.AddScoped<UpperUnitReportMetricSeries>();
            services.AddScoped<IReportMetricSeries, ReportMetricSeriesByOwner>();
            services.AddScoped<IReportMetric, CycleTimeReportMetric>();
            services.AddScoped<IReportMetric, ThroughputReportMetric>();
            services.AddScoped<IReportMetric, WipReportMetric>();
            services.AddScoped<IReportMetric, WorkItemAgeReportMetric>();
            services.AddScoped<IReportMetric, ArrivalsReportMetric>();
            services.AddScoped<ReportMetricCatalog>();
            services.AddScoped<IReportTemplate, ThenAndNowTemplate>();
            services.AddScoped<IReportQueries, ReportQueries>();
            services.AddScoped<IReportCommands, ReportCommands>();
            services.AddScoped<IReportBulkCommands, ReportBulkCommands>();
            services.AddScoped<IReportBulkRemover, ReportBulkRemover>();
            services.AddScoped<IReportNoteStore>(provider => provider.GetRequiredService<ReportRepository>());
            services.AddScoped<IReportNoteQueries, ReportNoteQueries>();
            services.AddScoped<IReportNoteCommands, ReportNoteCommands>();
        }

        /// <summary>The metrics of a Team and of a Portfolio both read how often their numbers refresh when they are built.</summary>
        private static IAppSettingService RefreshSettingsOfTeamsAndPortfolios()
        {
            var refresh = new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 };
            var settings = new Mock<IAppSettingService>(MockBehavior.Strict);
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(refresh);
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(refresh);
            return settings.Object;
        }

        private static ILicenseService NoPremiumLicence()
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
            return licence.Object;
        }
    }
    /// <summary>
    /// A Team and a Portfolio each make a report that shows Arrivals and read it back: the type offers Arrivals last,
    /// the report carries what the owner really started and finished, and an empty window is a real zero, never a dash.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class ArrivalsInReportsScenarios : ReportsAtThePortTest
    {
        private static readonly string[] Members = ["total", "perDay", "throughputPerDay", "gapPerDay"];

        private const double Tolerance = 1e-9;

        private static readonly NewReport ArrivalsOverThirtyDays = new(
            "then-and-now", "Started against finished", ["arrivals"], new NewThenAndNow(new DateOnly(2026, 7, 31), 30, 30));

        [TestCase("team")]
        [TestCase("portfolio")]
        public async Task A_report_shows_how_many_Work_Items_the_owner_started_and_finished_in_Then(string ownerKind)
        {
            var owner = AnOwner(ownerKind);
            TheOwnerStarted(owner, 2, new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 12));
            TheOwnerStarted(owner, 1, new DateOnly(2026, 7, 10));

            var created = await CreateAReport(owner, ArrivalsOverThirtyDays);
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report was not created: {created.Code}");
            var read = ReadAReport(owner, created.Value!.Id);
            Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report could not be read: {read.Code}");
            var then = read.Value!.ThenAndNow!.Metrics["arrivals"].AtThen;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(then.Keys, Is.EquivalentTo(Members), "Then must be frozen with all four values");
                Assert.That(then["total"], Is.EqualTo(CapturedValue.Shown(3, 30)), "three started in the window, over its thirty days");
                Assert.That(then["perDay"].Value, Is.EqualTo(3.0 / 30).Within(Tolerance), "started per day must be three over thirty days");
                Assert.That(then["throughputPerDay"].Value, Is.EqualTo(2.0 / 30).Within(Tolerance), "only two finished, so finished per day is two over thirty days");
                Assert.That(then["gapPerDay"].Value, Is.EqualTo(1.0 / 30).Within(Tolerance), "one more started than finished, so the gap is one over thirty days");
            }
        }

        [TestCase("team")]
        [TestCase("portfolio")]
        public async Task A_window_where_nothing_was_started_or_finished_reads_a_real_zero_and_Arrivals_is_offered_last(string ownerKind)
        {
            var owner = AnOwner(ownerKind);

            var offered = TheTypesOfReportFor(owner).Value!.Templates.Single().Metrics.Select(metric => metric.Key).ToList();
            var created = await CreateAReport(owner, ArrivalsOverThirtyDays);
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report was not created: {created.Code}");
            var read = ReadAReport(owner, created.Value!.Id);
            Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report could not be read: {read.Code}");
            var arrivals = read.Value!.ThenAndNow!.Metrics["arrivals"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(offered[^1], Is.EqualTo("arrivals"), "Arrivals must be offered, last in the catalog order");
                Assert.That(arrivals.AtThen.Keys, Is.EquivalentTo(Members), "Then must be frozen with all four values");
                Assert.That(arrivals.AtNow.Keys, Is.EquivalentTo(Members), "Now must be computed with all four values");
                Assert.That(arrivals.AtThen["gapPerDay"], Is.EqualTo(CapturedValue.Shown(0, 30)), "nothing started or finished is a real zero gap");
            }
        }

        private ReportOwner AnOwner(string ownerKind)
            => ownerKind == "team" ? ATeam("Team Lightspeed") : APortfolio("Project Apollo");
    }

    /// <summary>
    /// A unit on a level above the level right above the Teams owns reports as a Team or a Portfolio does: its report is
    /// found on its own level and on no other, it is listed with the others on the all-reports page under its own level,
    /// and its page can refresh its forecasts. A Team, an upper unit on the level right above the Teams and a unit on the
    /// level above that are stored side by side, as in an organization with three levels.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class UnitOnItsLevelReportsAtThePortTest : ReportsAtThePortTest
    {
        private static readonly LevelId TheTeams = LevelId.Team;

        private static readonly LevelId RightAboveTheTeams = LevelId.Portfolio;

        private static readonly LevelId AboveThat = LevelId.FromNumber(3);

        public enum Asked
        {
            TheTeamOnTheTeamsLevel,
            TheUnitRightAboveTheTeamsOnItsLevel,
            TheHigherUnitOnItsOwnLevel,
            TheHigherUnitOnTheLevelRightAboveTheTeams,
            ANumberNoUnitHas,
        }

        [TestCase(Asked.TheTeamOnTheTeamsLevel)]
        [TestCase(Asked.TheUnitRightAboveTheTeamsOnItsLevel)]
        [TestCase(Asked.TheHigherUnitOnItsOwnLevel)]
        [TestCase(Asked.TheHigherUnitOnTheLevelRightAboveTheTeams)]
        [TestCase(Asked.ANumberNoUnitHas)]
        public void A_report_owner_asked_for_by_level_and_number_is_the_unit_with_that_number_on_that_level_or_none(Asked asked)
        {
            var team = ATeam("Team Lightspeed");
            var initiative = AnUpperUnitOn(RightAboveTheTeams, "Checkout");
            var program = AnUpperUnitOn(AboveThat, "Digital");
            var (level, number, expected) = asked switch
            {
                Asked.TheTeamOnTheTeamsLevel => (TheTeams, team.Id, team),
                Asked.TheUnitRightAboveTheTeamsOnItsLevel => (RightAboveTheTeams, initiative.Id, initiative),
                Asked.TheHigherUnitOnItsOwnLevel => (AboveThat, program.Id, program),
                Asked.TheHigherUnitOnTheLevelRightAboveTheTeams => (RightAboveTheTeams, program.Id, (ReportOwner?)null),
                _ => (AboveThat, program.Id + initiative.Id + team.Id + 100, (ReportOwner?)null),
            };

            var owner = TheReportOwnerOn(level, number);

            Assert.That(owner, Is.EqualTo(expected), $"WHAT: asking for unit {number} on level {level.ToNumber()} gave {owner?.ToString() ?? "no owner"}, not {expected?.ToString() ?? "no owner"}. WHY: a report route names its owner by level and number, and must never answer for a unit on another level. HOW: find the owner among the units of the requested level only.");
        }

        [Test]
        public async Task A_report_of_a_unit_two_levels_above_the_Teams_opens_on_its_own_level()
        {
            var program = AnUpperUnitOn(AboveThat, "Digital");
            var report = await AReportOf(program);

            var owner = TheReportOwnerOn(AboveThat, program.Id);
            var read = ReadAReport(owner ?? program, report);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(owner, Is.EqualTo(program), $"WHAT: unit {program.Id} was not found on its own level {AboveThat.ToNumber()}. WHY: the unit's reports tab opens its reports by its level and number. HOW: resolve the owner on the level the route names.");
                Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"WHAT: report {report} of {program} could not be read ({read.Status} {read.Code}). WHY: a report opens from its unit's reports. HOW: read the report under the owner found on its level.");
                Assert.That(read.Value?.OwnerLevel, Is.EqualTo(AboveThat.ToNumber()), "WHAT: the report does not say it belongs to a unit on its owner's level. WHY: every link back to the owner is built from that level. HOW: answer the owner's level with the report.");
            }
        }

        [Test]
        public async Task The_all_reports_page_lists_the_report_of_a_unit_two_levels_above_the_Teams_under_its_own_level_beside_the_others()
        {
            var team = ATeam("Team Lightspeed");
            var initiative = AnUpperUnitOn(RightAboveTheTeams, "Checkout");
            var program = AnUpperUnitOn(AboveThat, "Digital");
            var teamReport = await AReportOf(team);
            var initiativeReport = await AReportOf(initiative);
            var programReport = await AReportOf(program);

            var listed = TheReportsListedAcross(team, initiative, program);

            var shown = listed.Select(report => (report.Id, report.OwnerLevel, report.OwnerId, report.OwnerName)).ToList();
            Assert.That(shown, Is.EquivalentTo(new[]
            {
                (teamReport, TheTeams.ToNumber(), team.Id, (string?)"Team Lightspeed"),
                (initiativeReport, RightAboveTheTeams.ToNumber(), initiative.Id, (string?)"Checkout"),
                (programReport, AboveThat.ToNumber(), program.Id, (string?)"Digital"),
            }), $"WHAT: the all-reports page listed {string.Join(", ", shown)}. WHY: a reader sees the report of a unit on any level they may read, named with its owner's level and number. HOW: name each owner by its own level when the owners are listed, so the report's owner matches.");
        }

        [Test]
        public async Task Refreshing_the_forecasts_of_a_unit_two_levels_above_the_Teams_is_accepted_and_queues_that_unit()
        {
            var program = AnUpperUnitOn(AboveThat, "Digital");

            var refresh = await RefreshTheForecastsOf(program.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh.Answer, Is.InstanceOf<Microsoft.AspNetCore.Mvc.AcceptedResult>(), $"WHAT: refreshing the forecasts of {program} was answered {refresh.Answer.GetType().Name}. WHY: the unit's page refreshes its forecasts by its number, whatever level it sits on. HOW: find the upper unit by its number on any level.");
                Assert.That(refresh.MarkedStale, Is.EqualTo(new[] { program.Unit }), "WHAT: the unit's forecast inputs were not marked stale under its own level. WHY: the next forecast must not reuse the inputs of before. HOW: mark the found unit stale by its level and number.");
                Assert.That(refresh.Started, Is.EqualTo(new[] { program.Id }), "WHAT: no forecast was started for the unit. WHY: the user asked for fresh forecasts. HOW: queue the forecast of the found unit.");
            }
        }

        [Test]
        public async Task Refreshing_the_forecasts_of_a_number_no_upper_unit_has_is_not_found_and_queues_nothing()
        {
            var team = ATeam("Team Lightspeed");
            var program = AnUpperUnitOn(AboveThat, "Digital");
            var nobody = program.Id + team.Id + 100;

            var refresh = await RefreshTheForecastsOf(nobody);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refresh.Answer, Is.InstanceOf<Microsoft.AspNetCore.Mvc.NotFoundResult>(), $"WHAT: refreshing the forecasts of unit {nobody}, which no upper unit has, was answered {refresh.Answer.GetType().Name}. WHY: there is no forecast to refresh. HOW: answer not found.");
                Assert.That(refresh.MarkedStale, Is.Empty, "WHAT: forecast inputs were marked stale for a unit that is not there. WHY: a refused request changes nothing. HOW: refuse before marking.");
                Assert.That(refresh.Started, Is.Empty, "WHAT: a forecast was started for a unit that is not there. WHY: a refused request changes nothing. HOW: refuse before queuing.");
            }
        }
    }
}
