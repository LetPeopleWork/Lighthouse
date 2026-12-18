using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Licensing.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Tests.Acceptance.SystemWideAccess;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Who may do what on a Team or a Portfolio, how many of each a free licence holds, and which unit a report or a
    /// history belongs to are all answered through the unit and its level, while every value already stored keeps its
    /// number: a person or a key can do exactly what they could before, a free licence still holds three Teams and one
    /// Portfolio, and its refusal names the units in the organisation's own word.
    /// </summary>
    [TestFixture]
    public class OwnersThroughTheUnitTest
    {
        private static readonly Dictionary<string, int> OwnerKindsAsStored = new() { ["Team"] = 0, ["Portfolio"] = 1 };

        private static readonly Dictionary<string, int> ScopesAsStored = new() { ["System"] = 0, ["Team"] = 1, ["Portfolio"] = 2, ["AllUnits"] = 3 };

        private SystemWideAccessScenario access = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => access = new SystemWideAccessScenario();

        [TearDown]
        public void Dispose() => access.Dispose();

        /// <summary>Every stored owner kind names a unit on the level of its own name and reads back as the same kind and number.</summary>
        [TestCase(OwnerType.Team, 7, "Team")]
        [TestCase(OwnerType.Portfolio, 5, "Portfolio")]
        public void A_stored_owner_kind_names_the_unit_on_its_level_and_reads_back_unchanged(OwnerType kind, int id, string level)
        {
            var unit = StoredUnitKind.UnitOf(kind, id);

            ThenTheUnitIs(unit, new UnitId(level == "Team" ? LevelId.Team : LevelId.Portfolio, id), $"owner kind {kind} {id}");
            Assert.That(StoredUnitKind.OwnerTypeOf(unit), Is.EqualTo(kind), $"WHAT: the unit {unit.Level} {unit.Number} reads back as owner kind {StoredUnitKind.OwnerTypeOf(unit)}, not {kind}. WHY: a forecast, a snapshot or a metric stored for {kind} {id} must still be found under it. HOW: translate the level key back to the owner kind of the same name.");
        }

        /// <summary>Every stored report owner kind names a unit on the level of its own name and reads back as the same kind and number.</summary>
        [TestCase(ReportOwnerKind.Team, 7, "Team")]
        [TestCase(ReportOwnerKind.Portfolio, 5, "Portfolio")]
        public void A_stored_report_owner_kind_names_the_unit_on_its_level_and_reads_back_unchanged(ReportOwnerKind kind, int id, string level)
        {
            var unit = StoredUnitKind.UnitOf(kind, id);

            ThenTheUnitIs(unit, new UnitId(level == "Team" ? LevelId.Team : LevelId.Portfolio, id), $"report owner kind {kind} {id}");
            Assert.That(StoredUnitKind.ReportOwnerKindOf(unit), Is.EqualTo(kind), $"WHAT: the unit {unit.Level} {unit.Number} reads back as report owner kind {StoredUnitKind.ReportOwnerKindOf(unit)}, not {kind}. WHY: a saved report of {kind} {id} must still belong to it. HOW: translate the level key back to the report owner kind of the same name.");
        }

        /// <summary>A Team or Portfolio permission scope names a unit on the level of its own name and reads back as the same scope and number.</summary>
        [TestCase(PermissionScopeType.Team, 7, "Team")]
        [TestCase(PermissionScopeType.Portfolio, 5, "Portfolio")]
        public void A_stored_unit_permission_scope_names_the_unit_on_its_level_and_reads_back_unchanged(PermissionScopeType scope, int id, string level)
        {
            var unit = StoredUnitKind.UnitOf(scope, id);

            ThenTheUnitIs(unit, new UnitId(level == "Team" ? LevelId.Team : LevelId.Portfolio, id), $"permission scope {scope} {id}");
            Assert.That(StoredUnitKind.PermissionScopeTypeOf(unit), Is.EqualTo(scope), $"WHAT: the unit {unit.Level} {unit.Number} reads back as scope {StoredUnitKind.PermissionScopeTypeOf(unit)}, not {scope}. WHY: a permission stored on {scope} {id} must still grant on that unit and no other. HOW: translate the level key back to the scope of the same name.");
        }

        /// <summary>The system scope and the every-unit scope are not units, and asking for their unit is refused.</summary>
        [TestCase(PermissionScopeType.System)]
        [TestCase(PermissionScopeType.AllUnits)]
        public void A_permission_scope_that_is_not_a_unit_is_refused_as_a_unit(PermissionScopeType scope)
        {
            Assert.That(() => StoredUnitKind.UnitOf(scope, 1), Throws.Exception, $"WHAT: the scope {scope} was translated to a unit. WHY: a System Admin or an every-unit rule is decided where it is stored, never as a Team or Portfolio with a number. HOW: refuse {scope} when asked for its unit.");
        }

        /// <summary>The stored numbers of the owner kinds, the report owner kinds and the permission scopes are the ones every installation already holds.</summary>
        [Test]
        public void The_stored_owner_report_and_permission_kinds_keep_their_numbers()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Stored<OwnerType>(), Is.EqualTo(OwnerKindsAsStored), "WHAT: the owner kinds are not Team 0 and Portfolio 1. WHY: forecasts, snapshots and metrics are stored under these numbers, and an upgrade rewrites none of them. HOW: keep the owner kinds and their numbers.");
                Assert.That(Stored<ReportOwnerKind>(), Is.EqualTo(OwnerKindsAsStored), "WHAT: the report owner kinds are not Team 0 and Portfolio 1. WHY: saved reports are stored under these numbers. HOW: keep the report owner kinds and their numbers.");
                Assert.That(Stored<PermissionScopeType>(), Is.EqualTo(ScopesAsStored), "WHAT: the permission scopes are not System 0, Team 1, Portfolio 2 and AllUnits 3. WHY: every permission, rule and key is stored under these numbers. HOW: keep the scopes and their numbers.");
            }
        }

        /// <summary>A report or history owner names its unit, and a Portfolio never names the Team with the same number.</summary>
        [Test]
        public void A_report_owner_names_its_own_unit_and_a_Portfolio_is_never_the_Team_with_the_same_number()
        {
            using (Assert.EnterMultipleScope())
            {
                ThenTheUnitIs(new ReportOwner(UnitId.ForTeam(5)).Unit, UnitId.ForTeam(5), "the report owner Team 5");
                ThenTheUnitIs(new ReportOwner(UnitId.ForPortfolio(5)).Unit, UnitId.ForPortfolio(5), "the report owner Portfolio 5");
            }
        }

        /// <summary>A free licence holds up to three units of the leaf level and refuses from the fourth.</summary>
        [TestCase(3, false)]
        [TestCase(4, true)]
        public void A_free_licence_holds_three_Teams_and_refuses_a_fourth(int teams, bool refused)
        {
            ThenTheLimitIs(LevelRole.Leaf, 3);
            ThenTheCountIsRefused(FreeTierLimits.For(LevelRole.Leaf, FreeTierLimits.DefaultFor(LevelRole.Leaf)), teams, refused, "Teams");
        }

        /// <summary>A free licence holds one unit of the Feature level and refuses from the second; the leaf's three never applies to it.</summary>
        [TestCase(1, false)]
        [TestCase(2, true)]
        public void A_free_licence_holds_one_Portfolio_and_refuses_a_second(int portfolios, bool refused)
        {
            ThenTheLimitIs(LevelRole.FeatureLevel, 1);
            ThenTheCountIsRefused(FreeTierLimits.For(LevelRole.FeatureLevel, FreeTierLimits.DefaultFor(LevelRole.FeatureLevel)), portfolios, refused, "Portfolios");
        }

        /// <summary>A create route that counts before the new unit is added uses its own limit and refuses only above it.</summary>
        [TestCase(2, false)]
        [TestCase(3, true)]
        public void A_route_that_counts_before_the_create_refuses_only_above_its_own_limit(int teams, bool refused)
        {
            ThenTheCountIsRefused(FreeTierLimits.For(LevelRole.Leaf, 2), teams, refused, "Teams counted before a create");
        }

        /// <summary>The refusal names the leaf level in the organisation's plural word.</summary>
        [Test]
        public void The_refusal_for_the_leaf_level_names_the_organisations_plural_word()
        {
            var message = FreeTierLimits.For(LevelRole.Leaf, FreeTierLimits.DefaultFor(LevelRole.Leaf)).Message("Squad", "Squads");

            Assert.That(message, Is.EqualTo("Free users can use up to 3 Squads."), $"WHAT: the refusal reads '{message}'. WHY: the organisation calls its Teams Squads, and a refusal names the units in the word the reader sees everywhere else. HOW: say 'Free users can use up to <limit> <plural word>.'.");
        }

        /// <summary>A limit of one names the Feature level in the singular word.</summary>
        [Test]
        public void The_refusal_for_a_limit_of_one_names_the_level_in_the_singular_word()
        {
            var message = FreeTierLimits.For(LevelRole.FeatureLevel, FreeTierLimits.DefaultFor(LevelRole.FeatureLevel)).Message("Portfolio", "Portfolios");

            Assert.That(message, Is.EqualTo("Free users can use up to 1 Portfolio."), $"WHAT: the refusal reads '{message}'. WHY: one of a unit is said in the singular. HOW: use the singular word when the limit is 1.");
        }

        /// <summary>An Admin of one Team edits that Team only, and a Viewer of the Portfolio with the same number only reads it.</summary>
        [Test]
        public async Task An_Admin_of_one_Team_edits_it_only_and_reads_the_Portfolio_they_view_without_editing_it()
        {
            var (paymentsCrew, otherTeam) = TwoTeamsAreStored();
            var checkoutRevamp = paymentsCrew;
            access.NoorHoldsDirectly(UserRole.TeamAdmin, PermissionScopeType.Team, paymentsCrew);
            access.NoorHoldsDirectly(UserRole.Viewer, PermissionScopeType.Portfolio, checkoutRevamp);
            var noor = SystemWideAccessScenario.Noor_SignedIn();

            using (Assert.EnterMultipleScope())
            {
                await ThenTheAnswerIs(access.CanWriteTeam(noor, paymentsCrew), true, "Noor edits the Team she is Admin of");
                await ThenTheAnswerIs(access.CanWriteTeam(noor, otherTeam), false, "Noor edits a Team she holds nothing on");
                await ThenTheAnswerIs(access.CanReadPortfolio(noor, checkoutRevamp), true, "Noor reads the Portfolio she is Viewer of");
                await ThenTheAnswerIs(access.CanWritePortfolio(noor, checkoutRevamp), false, "Noor edits the Portfolio she only views, which has the number of the Team she is Admin of");
            }
        }

        /// <summary>A key limited to Viewer on one Team reads that Team and nothing else, not even the Portfolio with the same number.</summary>
        [Test]
        public async Task A_key_limited_to_viewing_one_Team_reads_that_Team_and_is_refused_elsewhere()
        {
            var (paymentsCrew, otherTeam) = TwoTeamsAreStored();
            access.NoorHoldsDirectly(UserRole.TeamAdmin, PermissionScopeType.Team, paymentsCrew);
            access.NoorHoldsDirectly(UserRole.TeamAdmin, PermissionScopeType.Team, otherTeam);
            access.NoorHoldsDirectly(UserRole.PortfolioAdmin, PermissionScopeType.Portfolio, paymentsCrew);
            var key = SystemWideAccessScenario.TheKey(SystemWideAccessScenario.Noor, access.AKeyIsStoredFor(SystemWideAccessScenario.Noor, (UserRole.Viewer, PermissionScopeType.Team, paymentsCrew)));

            using (Assert.EnterMultipleScope())
            {
                await ThenTheAnswerIs(access.CanReadTeam(key, paymentsCrew), true, "the key reads the Team it is limited to");
                await ThenTheAnswerIs(access.CanWriteTeam(key, paymentsCrew), false, "the key edits the Team it may only view");
                await ThenTheAnswerIs(access.CanReadTeam(key, otherTeam), false, "the key reads another Team its owner is Admin of");
                await ThenTheAnswerIs(access.CanReadPortfolio(key, paymentsCrew), false, "the key reads the Portfolio with the number of its Team");
            }
        }

        /// <summary>A System Admin reads and edits every Team and Portfolio and manages access, as before.</summary>
        [Test]
        public async Task A_System_Admin_still_reads_and_edits_every_unit()
        {
            var (paymentsCrew, otherTeam) = TwoTeamsAreStored();
            var alex = SystemWideAccessScenario.SignedIn(SystemWideAccessScenario.Alex);

            using (Assert.EnterMultipleScope())
            {
                await ThenTheAnswerIs(access.CanWriteTeam(alex, paymentsCrew), true, "the System Admin edits a Team");
                await ThenTheAnswerIs(access.CanReadTeam(alex, otherTeam), true, "the System Admin reads a Team");
                await ThenTheAnswerIs(access.CanWritePortfolio(alex, paymentsCrew), true, "the System Admin edits a Portfolio");
                await ThenTheAnswerIs(access.CanManageAccess(alex), true, "the System Admin manages access");
            }
        }

        /// <summary>The report and the 90 days of blocked-count history of a Portfolio stay with that Portfolio, never with the Team that has the same number.</summary>
        [Test]
        public void A_Portfolios_report_and_its_ninety_days_of_blocked_history_stay_with_it_when_a_Team_has_the_same_number()
        {
            using var harness = new ServicePortHarness(services =>
            {
                services.AddScoped<TeamRepository>();
                services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
                services.AddScoped<PortfolioRepository>();
                services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<IReportOwnerLookup, ReportOwnerLookup>();
                Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery, Lighthouse.Backend.Tests.TestDoubles.StructureNotBuilt>(services);
                services.AddScoped<IUnitReader, UnitReader>();
                services.AddScoped<IBlockedCountSnapshotRepository, BlockedCountSnapshotRepository>();
            });
            var today = new DateOnly(2026, 11, 30);
            var firstDay = today.AddDays(-89);
            CheckoutRevampAndPaymentsCrewShareTheNumber(harness, SharedNumber, firstDay);

            using var scope = harness.NewScope();
            var report = scope.ServiceProvider.GetRequiredService<IReportOwnerLookup>().Find(new ReportOwner(UnitId.ForPortfolio(SharedNumber)));
            var history = BlockedCountSeriesBuilder.BuildDailySeries(scope.ServiceProvider.GetRequiredService<IBlockedCountSnapshotRepository>(), SharedNumber, OwnerType.Portfolio, firstDay, today);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(report?.Name, Is.EqualTo("Checkout Revamp"), $"WHAT: the report of Portfolio {SharedNumber} belongs to '{report?.Name}'. WHY: a saved Then and Now report stays with the Portfolio it was made for, and Payments Crew is a Team with the same number. HOW: find the report owner on the Portfolio level.");
                Assert.That(history.Select(day => day.BlockedCount), Is.EqualTo(Enumerable.Repeat(CheckoutRevampBlocked, 90)), $"WHAT: the 90 days of blocked-count history of Checkout Revamp read {string.Join(", ", history.Select(day => day.BlockedCount).Distinct())}. WHY: the history recorded for the Portfolio is read for every day of the window, never the Team's {PaymentsCrewBlocked}. HOW: read the snapshots of the Portfolio unit only.");
            }
        }

        private const int SharedNumber = 5;

        private const int CheckoutRevampBlocked = 4;

        private const int PaymentsCrewBlocked = 9;

        private static void CheckoutRevampAndPaymentsCrewShareTheNumber(ServicePortHarness harness, int number, DateOnly firstDay)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "letpeoplework.atlassian.net", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.Teams.Add(new Team { Id = number, Name = "Payments Crew", StoredOn = connection, DataRetrievalValue = "project = PAY" });
            context.Portfolios.Add(new Portfolio { Id = number, Name = "Checkout Revamp", StoredOn = connection, DataRetrievalValue = "project = PAY" });
            context.Set<BlockedCountSnapshot>().Add(new BlockedCountSnapshot { OwnerId = number, OwnerType = OwnerType.Portfolio, RecordedAt = firstDay, BlockedCount = CheckoutRevampBlocked });
            context.Set<BlockedCountSnapshot>().Add(new BlockedCountSnapshot { OwnerId = number, OwnerType = OwnerType.Team, RecordedAt = firstDay.AddDays(30), BlockedCount = PaymentsCrewBlocked });
            context.SaveChanges();
        }

        private (int PaymentsCrew, int OtherTeam) TwoTeamsAreStored()
        {
            var teams = access.TeamsAreStored(2);
            return (teams[0], teams[1]);
        }

        private static Dictionary<string, int> Stored<TKind>()
            where TKind : struct, Enum
            => Enum.GetValues<TKind>().ToDictionary(kind => kind.ToString(), kind => Convert.ToInt32(kind, System.Globalization.CultureInfo.InvariantCulture));

        private static void ThenTheUnitIs(UnitId actual, UnitId expected, string owner)
            => Assert.That((actual.Level, actual.Number), Is.EqualTo((expected.Level, expected.Number)), $"WHAT: {owner} names the unit '{actual.Level}' {actual.Number}, not {expected.Level} {expected.Number}. WHY: a stored owner resolves to the unit on the level of its own name with the same number, and a Portfolio is never the Team with the same number. HOW: name the level by the stored kind's name and keep the number.");

        private static void ThenTheLimitIs(LevelRole level, int expected)
            => Assert.That(FreeTierLimits.DefaultFor(level), Is.EqualTo(expected), $"WHAT: the free-tier limit of the {level} level is {FreeTierLimits.DefaultFor(level)}. WHY: a free licence holds three Teams and one Portfolio, as before. HOW: hold 3 for the leaf level and 1 for the Feature level.");

        private static void ThenTheCountIsRefused(FreeTierLimit limit, int count, bool refused, string what)
            => Assert.That(limit.Exceeded(count), Is.EqualTo(refused), $"WHAT: {count} {what} {(refused ? "were allowed" : "were refused")} under a limit of {limit.Limit}. WHY: a free licence refuses only when the count is above its limit. HOW: refuse when the count is greater than the limit, never when it equals it.");

        private static async Task ThenTheAnswerIs(Task<bool> asked, bool expected, string what)
        {
            var answer = await asked;
            Assert.That(answer, Is.EqualTo(expected), $"WHAT: asking whether {what} answered {answer}. WHY: every person and key can do exactly what they could before the units moved onto levels. HOW: grant by the unit's own level and number, as stored.");
        }
    }
}
