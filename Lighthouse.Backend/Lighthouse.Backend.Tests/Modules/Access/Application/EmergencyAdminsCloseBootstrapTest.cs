using System.Security.Claims;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    /// <summary>
    /// Access is switched on and no System Admin is stored yet. When the server configuration names emergency admins,
    /// nobody else can take System Admin by being first: self-bootstrap is refused, a signed-in user is not treated as
    /// System Admin, and only a System Admin may import or clear the licence, while the configured emergency admin is
    /// System Admin from the start. With no emergency admin configured, the first signed-in user still sets things up.
    /// </summary>
    [TestFixture]
    public class EmergencyAdminsCloseBootstrapTest
    {
        private const string Erin = "auth0|erin-emergency-admin";

        private const string Nora = "auth0|nora-signs-in-first";

        private FreshInstance instance = null!;

        [TearDown]
        public void Dispose() => instance.Dispose();

        [Test]
        public async Task A_signed_in_user_cannot_make_themselves_System_Admin_when_an_emergency_admin_is_configured()
        {
            instance = FreshInstance.WithEmergencyAdmins(Erin);

            var attempt = await instance.TriesToBecomeTheFirstSystemAdmin(Nora);

            var status = await instance.Status();
            var noraManagesAccess = await instance.ManagesAccess(Nora);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(attempt.Succeeded, Is.False, "WHAT: a signed-in user made themselves System Admin although an emergency admin is configured. WHY: configured emergency admins are the System Admins from the start, so nobody may take the role by being first. HOW: refuse self-bootstrap whenever an emergency admin is configured.");
                Assert.That(attempt.ErrorCode, Is.EqualTo(RbacOperationErrorCodes.AlreadyBootstrapped), "WHAT: the refusal does not say the instance is already set up. WHY: the page and clients read this answer as 'bootstrap is closed'. HOW: refuse with the existing already-bootstrapped answer.");
                Assert.That(status.HasSystemAdmin, Is.False, "WHAT: a System Admin is stored after a refused bootstrap. WHY: a refusal grants nothing. HOW: refuse before storing the grant.");
                Assert.That(noraManagesAccess, Is.False, "WHAT: the user who was refused can still manage access. WHY: a refused bootstrap leaves them without System Admin rights. HOW: grant nothing on refusal.");
            }
        }

        [Test]
        public async Task The_configured_emergency_admin_needs_no_bootstrap_and_keeps_System_Admin_rights()
        {
            instance = FreshInstance.WithEmergencyAdmins(Erin);

            var attempt = await instance.TriesToBecomeTheFirstSystemAdmin(Erin);

            var status = await instance.Status();
            var erinManagesAccess = await instance.ManagesAccess(Erin);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(attempt.Succeeded, Is.False, "WHAT: self-bootstrap was accepted while an emergency admin is configured. WHY: bootstrap is open only while no emergency admin is configured; the configured people are already admins. HOW: refuse self-bootstrap for everyone once an emergency admin is configured.");
                Assert.That(attempt.ErrorCode, Is.EqualTo(RbacOperationErrorCodes.AlreadyBootstrapped), "WHAT: the refusal does not say the instance is already set up. WHY: the page and clients read this answer as 'bootstrap is closed'. HOW: refuse with the existing already-bootstrapped answer.");
                Assert.That(status.HasSystemAdmin, Is.False, "WHAT: a System Admin is stored after a refused bootstrap. WHY: a refusal stores nothing. HOW: refuse before storing the grant.");
                Assert.That(erinManagesAccess, Is.True, "WHAT: the configured emergency admin cannot manage access. WHY: emergency admins are System Admins from the start, with nothing stored. HOW: keep the configured subjects as System Admins.");
            }
        }

        [TestCaseSource(nameof(WhoIsSystemAdminWhileNoneIsStored))]
        public async Task A_signed_in_user_is_System_Admin_while_none_is_stored_only_when_no_emergency_admin_is_configured(string[] emergencyAdmins, string person, bool expectedSystemAdmin)
        {
            instance = FreshInstance.WithEmergencyAdmins(emergencyAdmins);

            var summary = await instance.SummaryOf(person);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary.IsRbacEnabled, Is.True, "WHAT: the summary says access control is off. WHY: every case here has it switched on. HOW: report the configured switch.");
                Assert.That(summary.IsSystemAdmin, Is.EqualTo(expectedSystemAdmin), $"WHAT: {person} is reported as System Admin = {summary.IsSystemAdmin} with emergency admins [{string.Join(", ", emergencyAdmins)}] and none stored; expected {expectedSystemAdmin}. WHY: everyone counts as System Admin only while bootstrap is open, and bootstrap is closed once an emergency admin is configured, who is System Admin from the start. HOW: take the everyone-is-admin path only while no admin is stored and none is configured.");
            }
        }

        private static IEnumerable<TestCaseData> WhoIsSystemAdminWhileNoneIsStored()
        {
            yield return new TestCaseData(new[] { Erin }, Nora, false).SetName("A signed-in user is not System Admin when an emergency admin is configured");
            yield return new TestCaseData(new[] { Erin }, Erin, true).SetName("The configured emergency admin is System Admin from the start");
            yield return new TestCaseData(Array.Empty<string>(), Nora, true).SetName("Any signed-in user is System Admin while none is stored and none is configured");
        }

        [Test]
        public async Task A_signed_in_user_is_not_offered_to_create_a_Team_when_an_emergency_admin_is_configured()
        {
            instance = FreshInstance.WithEmergencyAdmins(Erin);
            instance.ATeamExists();

            var summary = await instance.SummaryOf(Nora);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary.CanCreateTeam, Is.False, "WHAT: a signed-in user with no role is offered to create a Team. WHY: with bootstrap closed they get their own access, not the blanket rights everyone gets while setting up. HOW: answer from the user's own access once an emergency admin is configured.");
                Assert.That(summary.CanCreatePortfolio, Is.False, "WHAT: a signed-in user with no role is offered to create a Portfolio. WHY: as above. HOW: as above.");
            }
        }

        [Test]
        public async Task The_configured_emergency_admin_is_offered_to_create_Teams_and_Portfolios_from_the_start()
        {
            instance = FreshInstance.WithEmergencyAdmins(Erin);
            instance.ATeamExists();

            var summary = await instance.SummaryOf(Erin);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary.IsSystemAdmin, Is.True, "WHAT: the configured emergency admin is not reported as System Admin. WHY: emergency admins are System Admins from the start. HOW: count the configured subjects as System Admins.");
                Assert.That(summary.CanCreateTeam, Is.True, "WHAT: the configured emergency admin is not offered to create a Team while no System Admin is stored. WHY: the configured people are the admins from the start, so access is in force for them without a stored System Admin. HOW: let a configured emergency admin satisfy the enforcement gate like a stored System Admin.");
                Assert.That(summary.CanCreatePortfolio, Is.True, "WHAT: the configured emergency admin is not offered to create a Portfolio although a Team exists. WHY: as above. HOW: as above.");
            }
        }

        [TestCaseSource(nameof(WhoReadsAnExistingTeamWhileOnlyAnEmergencyAdminIsConfigured))]
        public async Task Only_the_configured_emergency_admin_reads_an_existing_Team_while_no_System_Admin_is_stored(string person, bool expectedReads)
        {
            instance = FreshInstance.WithEmergencyAdmins(Erin);
            var teamZenith = instance.ATeamExists();

            var reads = await instance.ReadsTeam(person, teamZenith);

            Assert.That(reads, Is.EqualTo(expectedReads), $"WHAT: {person} reads Team Zenith = {reads} with emergency admin {Erin} configured and no System Admin stored; expected {expectedReads}. WHY: the emergency admin is System Admin from the start and reads every Team, while a signed-in user with no role reads none. HOW: let a configured emergency admin satisfy the enforcement gate, and keep answering everyone else from their own access.");
        }

        private static IEnumerable<TestCaseData> WhoReadsAnExistingTeamWhileOnlyAnEmergencyAdminIsConfigured()
        {
            yield return new TestCaseData(Erin, true).SetName("The configured emergency admin reads an existing Team from the start");
            yield return new TestCaseData(Nora, false).SetName("A signed-in user with no role does not read an existing Team when an emergency admin is configured");
        }

        [TestCaseSource(nameof(WhoMayImportOrClearTheLicenceWhileNoneIsStored))]
        public async Task Importing_or_clearing_the_licence_is_open_to_a_signed_in_user_only_when_no_emergency_admin_is_configured(string[] emergencyAdmins, string person, bool expectedAllowed)
        {
            instance = FreshInstance.WithEmergencyAdmins(emergencyAdmins);

            var allowed = await instance.MayImportOrClearTheLicence(person);

            Assert.That(allowed, Is.EqualTo(expectedAllowed), $"WHAT: {person} may import or clear the licence = {allowed} with emergency admins [{string.Join(", ", emergencyAdmins)}] and none stored; expected {expectedAllowed}. WHY: the licence is open to anyone only while bootstrap is open; once an emergency admin is configured it needs a System Admin, and the emergency admin is one. HOW: let the licence check through without a System Admin only while no admin is stored and none is configured.");
        }

        private static IEnumerable<TestCaseData> WhoMayImportOrClearTheLicenceWhileNoneIsStored()
        {
            yield return new TestCaseData(new[] { Erin }, Nora, false).SetName("A signed-in user may not import or clear the licence when an emergency admin is configured");
            yield return new TestCaseData(new[] { Erin }, Erin, true).SetName("The configured emergency admin may import or clear the licence");
            yield return new TestCaseData(Array.Empty<string>(), Nora, true).SetName("Any signed-in user may import or clear the licence while none is stored and none is configured");
        }

        [TestCase(true, true, true, TestName = "Access is ready to switch on when the licence allows it and an emergency admin is configured")]
        [TestCase(false, true, false, TestName = "Access is not ready without a premium licence even with an emergency admin configured")]
        [TestCase(true, false, false, TestName = "Access is not ready with neither a stored nor a configured System Admin")]
        public async Task Access_is_ready_once_the_licence_allows_it_and_a_System_Admin_is_stored_or_configured(bool premiumLicence, bool emergencyAdminConfigured, bool expectedReady)
        {
            instance = FreshInstance.WithLicenceAndEmergencyAdmins(premiumLicence, emergencyAdminConfigured ? new[] { Erin } : Array.Empty<string>());

            var status = await instance.Status();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.ReadyForEnablement, Is.EqualTo(expectedReady), $"WHAT: ready = {status.ReadyForEnablement} with premium licence {premiumLicence} and emergency admin configured {emergencyAdminConfigured}; expected {expectedReady}. WHY: access is ready when the licence allows it and a System Admin exists, and a configured emergency admin is one. HOW: count a configured emergency admin like a stored System Admin, behind the licence check.");
                Assert.That(status.HasSystemAdmin, Is.False, "WHAT: the status says a System Admin is stored although none is. WHY: this field means a stored System Admin; clients rely on that. HOW: keep reading it from stored grants only.");
                Assert.That(status.HasEmergencyAdminConfigured, Is.EqualTo(emergencyAdminConfigured), "WHAT: the status misreports whether an emergency admin is configured. WHY: the Access page decides what to offer from it. HOW: report the configured subjects.");
            }
        }

        [Test]
        public async Task Without_an_emergency_admin_the_first_signed_in_user_still_becomes_System_Admin()
        {
            instance = FreshInstance.WithEmergencyAdmins();

            var attempt = await instance.TriesToBecomeTheFirstSystemAdmin(Nora);

            var status = await instance.Status();
            var noraManagesAccess = await instance.ManagesAccess(Nora);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(attempt.Succeeded, Is.True, $"WHAT: the first signed-in user could not become System Admin ({attempt.ErrorCode}: {attempt.Message}). WHY: with no emergency admin configured, self-bootstrap stays as it was. HOW: keep bootstrap open while no admin is stored and none is configured.");
                Assert.That(status.HasSystemAdmin, Is.True, "WHAT: no System Admin is stored after a successful bootstrap. WHY: bootstrap stores the first System Admin. HOW: store the grant.");
                Assert.That(noraManagesAccess, Is.True, "WHAT: the user who bootstrapped cannot manage access. WHY: they are now System Admin. HOW: store the grant for that user.");
            }
        }

        /// <summary>
        /// One instance with access control switched on, an empty database of its own and no System Admin stored. People
        /// are recorded the way a real sign-in records them, so the first call for a person is their first sign-in.
        /// </summary>
        private sealed class FreshInstance : IDisposable
        {
            private static readonly DateTimeOffset Now = new(2026, 12, 4, 9, 0, 0, TimeSpan.Zero);

            private readonly ServicePortHarness harness;

            private FreshInstance(bool premiumLicence, string[] emergencyAdmins)
            {
                var licence = new Mock<ILicenseService>();
                licence.Setup(service => service.CanUsePremiumFeatures()).Returns(premiumLicence);

                harness = new ServicePortHarness(services =>
                {
                    services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, EmergencySystemAdminSubjects = emergencyAdmins }));
                    services.AddSingleton(licence.Object);
                    services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
                    services.AddScoped<ICurrentUserProfileService, CurrentUserProfileService>();
                    services.AddScoped<IRbacAdministrationService, RbacAdministrationService>();
                });
            }

            public static FreshInstance WithEmergencyAdmins(params string[] emergencyAdmins) => new(premiumLicence: true, emergencyAdmins);

            public static FreshInstance WithLicenceAndEmergencyAdmins(bool premiumLicence, string[] emergencyAdmins) => new(premiumLicence, emergencyAdmins);

            public int ATeamExists()
            {
                using var scope = harness.NewScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var team = new Team
                {
                    Name = "Team Zenith",
                    WorkTrackingSystemConnection = new WorkTrackingSystemConnection { Name = "Team Zenith connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                    DataRetrievalValue = "project = ZENITH",
                };
                context.Teams.Add(team);
                context.SaveChanges();
                return team.Id;
            }

            public Task<RbacOperationResult> TriesToBecomeTheFirstSystemAdmin(string person) => Port(port => port.BootstrapCurrentUserAsSystemAdminAsync(SignedIn(person)));

            public Task<UserAuthorizationSummary> SummaryOf(string person) => Port(port => port.GetAuthorizationSummaryAsync(SignedIn(person)));

            public Task<bool> MayImportOrClearTheLicence(string person) => Port(port => port.CanSatisfyRequirementAsync(SignedIn(person), RbacGuardRequirement.SystemAdminOrBootstrap));

            public Task<bool> ReadsTeam(string person, int teamId) => Port(port => port.CanReadTeamAsync(SignedIn(person), teamId));

            public Task<bool> ManagesAccess(string person) => Port(port => port.CanManageRbacAsync(SignedIn(person)));

            public Task<RbacStatus> Status() => Port(port => port.GetStatusAsync());

            public void Dispose() => harness.Dispose();

            private static ClaimsPrincipal SignedIn(string subject)
                => new(new ClaimsIdentity([new Claim("sub", subject), new Claim("name", subject)], "oidc"));

            private async Task<T> Port<T>(Func<IRbacAdministrationService, Task<T>> step)
            {
                using var scope = harness.NewScope();
                return await step(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>());
            }
        }
    }
}
