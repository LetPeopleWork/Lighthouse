using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Domain;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ReportCallerRightsTest
    {
        private static readonly ClaimsPrincipal Ann = new(new ClaimsIdentity([new Claim("sub", "oidc|ann")], "oidc"));

        private CallerReadsInTurn reads = null!;

        [SetUp]
        public void StartARequest() => reads = new CallerReadsInTurn();

        [TearDown]
        public void EndTheRequest() => reads.Dispose();

        [Test]
        public async Task Two_fields_asking_at_the_same_moment_share_one_read_of_the_profile()
        {
            var read = new TaskCompletionSource<UserProfile?>();
            var profiles = new Mock<ICurrentUserProfileService>();
            profiles.Setup(service => service.GetOrCreateFromPrincipalAsync(Ann, It.IsAny<CancellationToken>())).Returns(read.Task);
            var rights = new ReportNoteCallerSource(AskedBy(Ann), SignIn(AuthMode.Enabled), profiles.Object, reads);

            var first = rights.NoteCaller(CancellationToken.None);
            var second = rights.NoteCaller(CancellationToken.None);
            read.SetResult(new UserProfile { Id = 7, DisplayName = "Ann" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await first, Is.EqualTo(new ReportNoteCaller.Signed(7, "Ann")));
                Assert.That(await second, Is.EqualTo(new ReportNoteCaller.Signed(7, "Ann")));
                profiles.Verify(service => service.GetOrCreateFromPrincipalAsync(Ann, It.IsAny<CancellationToken>()), Times.Once, "Two reads would use the request's database at the same moment.");
            }
        }

        [Test]
        public async Task The_list_and_the_choices_asking_at_the_same_moment_share_one_lookup_of_the_readable_units()
        {
            var read = new TaskCompletionSource<IReadOnlyList<int>>();
            var owners = new Mock<IReportOwnerLookup>();
            owners.Setup(port => port.All()).Returns([new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(7)), "Checkout", 0)]);
            var access = new Mock<IRbacAdministrationService>();
            access.Setup(service => service.GetReadableTeamIdsAsync(Ann, It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>())).Returns(read.Task);
            access.Setup(service => service.GetReadableUpperUnitIdsAsync(Ann, It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
            var rights = new ReportCallerRights(AskedBy(Ann), owners.Object, access.Object, reads);

            var first = rights.ReadableOwners(CancellationToken.None);
            var second = rights.ReadableOwners(CancellationToken.None);
            read.SetResult([7]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await first, Is.EqualTo(new[] { new ReportOwner(UnitId.ForTeam(7)) }));
                Assert.That(await second, Is.EqualTo(new[] { new ReportOwner(UnitId.ForTeam(7)) }));
                owners.Verify(port => port.All(), Times.Once, "Two lookups would use the request's database at the same moment.");
            }
        }

        [Test]
        public async Task The_note_writer_is_looked_up_only_after_the_readable_units_are()
        {
            var units = new TaskCompletionSource<IReadOnlyList<int>>();
            var access = new Mock<IRbacAdministrationService>();
            access.Setup(service => service.GetReadableTeamIdsAsync(Ann, It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>())).Returns(units.Task);
            access.Setup(service => service.GetReadableUpperUnitIdsAsync(Ann, It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
            var profiles = new Mock<ICurrentUserProfileService>();
            var rights = new ReportCallerRights(AskedBy(Ann), Mock.Of<IReportOwnerLookup>(port => port.All() == Array.Empty<ReportOwnerRow>()), access.Object, reads);
            var noteCallers = new ReportNoteCallerSource(AskedBy(Ann), SignIn(AuthMode.Enabled), profiles.Object, reads);

            var readable = rights.ReadableOwners(CancellationToken.None);
            var writer = noteCallers.NoteCaller(CancellationToken.None);

            profiles.Verify(service => service.GetOrCreateFromPrincipalAsync(Ann, It.IsAny<CancellationToken>()), Times.Never, "Both lookups would use the request's database at the same moment.");

            units.SetResult([]);
            await readable;
            await writer;

            profiles.Verify(service => service.GetOrCreateFromPrincipalAsync(Ann, It.IsAny<CancellationToken>()), Times.Once);
        }

        // Looking somebody up creates their profile when there is none.
        [Test]
        public async Task With_sign_in_off_nobody_is_looked_up()
        {
            var profiles = new Mock<ICurrentUserProfileService>();
            var rights = new ReportNoteCallerSource(AskedBy(Ann), SignIn(AuthMode.Disabled), profiles.Object, reads);

            var caller = await rights.NoteCaller(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(caller, Is.EqualTo(new ReportNoteCaller.Anonymous()));
                profiles.VerifyNoOtherCalls();
            }
        }

        [TestCase(AuthMode.Enabled)]
        [TestCase(AuthMode.Disabled)]
        public void Asking_before_anybody_said_who_asks_fails_and_names_nobody_anonymous(AuthMode mode)
        {
            var rights = new ReportNoteCallerSource(new RequestCaller(), SignIn(mode), Mock.Of<ICurrentUserProfileService>(), reads);

            Assert.That(async () => await rights.NoteCaller(CancellationToken.None), Throws.InvalidOperationException);
        }

        private static RequestCaller AskedBy(ClaimsPrincipal principal)
        {
            var caller = new RequestCaller();
            caller.Is(principal);
            return caller;
        }

        private static IAuthModeResolver SignIn(AuthMode mode)
        {
            var signIn = new Mock<IAuthModeResolver>();
            signIn.Setup(port => port.Resolve()).Returns(new RuntimeAuthStatus { Mode = mode });
            return signIn.Object;
        }
    }
}
