using System.Security.Claims;
using Lighthouse.Backend.API;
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

        [Test]
        public async Task Two_fields_asking_at_the_same_moment_share_one_read_of_the_profile()
        {
            var read = new TaskCompletionSource<UserProfile?>();
            var profiles = new Mock<ICurrentUserProfileService>();
            profiles.Setup(service => service.GetOrCreateFromPrincipalAsync(Ann, It.IsAny<CancellationToken>())).Returns(read.Task);
            var rights = new ReportCallerRights(AskedBy(Ann), profiles.Object, SignIn(AuthMode.Enabled));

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

        // Looking somebody up creates their profile when there is none.
        [Test]
        public async Task With_sign_in_off_nobody_is_looked_up()
        {
            var profiles = new Mock<ICurrentUserProfileService>();
            var rights = new ReportCallerRights(AskedBy(Ann), profiles.Object, SignIn(AuthMode.Disabled));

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
            var rights = new ReportCallerRights(new RequestCaller(), Mock.Of<ICurrentUserProfileService>(), SignIn(mode));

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
