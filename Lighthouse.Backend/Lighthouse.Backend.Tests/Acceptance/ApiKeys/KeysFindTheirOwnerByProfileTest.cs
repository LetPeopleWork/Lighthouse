using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// A stored key can name its owner only by the number of their profile, with no subject and no creator name. Such a
    /// key still signs in, so its owner must be able to see it and end it.
    /// </summary>
    [TestFixture]
    public class KeysFindTheirOwnerByProfileTest
    {
        private const string Alex = "oidc|alex-chen";

        private const string Sam = "oidc|sam-weber";

        private const string TheKeyOfAlex = "report key";

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SamAndAlexHaveAProfile()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });

            Store(new UserProfile { Subject = Sam, SubjectClaimType = "sub", DisplayName = "Sam Weber" });
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [Test]
        public async Task A_key_that_names_its_owner_only_by_their_profile_is_listed_for_them_and_can_be_deleted_by_them()
        {
            var alex = Store(new UserProfile { Subject = Alex, SubjectClaimType = "sub", DisplayName = "Alex Chen" });
            var key = Store(new ApiKey { Name = TheKeyOfAlex, OwnerUserProfileId = alex.Id, OwnerSubject = null, CreatedByUser = string.Empty });

            var listed = await KeysListedFor(Alex);
            var answerToDeleting = await AsksToDelete(key.Id, Alex);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.EqualTo(new[] { TheKeyOfAlex }), "WHAT: the key is not in its owner's list. WHY: it still signs in, so its owner must see it. HOW: when a key holds no owner subject, take the subject of the profile it names.");
                Assert.That(answerToDeleting, Is.InstanceOf<NoContentResult>(), "WHAT: the owner was refused deleting the key. WHY: it still signs in, so its owner must be able to end it. HOW: when a key holds no owner subject, take the subject of the profile it names.");
                Assert.That(StoredKeys(), Is.Empty, "WHAT: the key is still stored after its owner deleted it. WHY: it would keep signing in. HOW: remove the stored key.");
            }
        }

        private async Task<string[]> KeysListedFor(string subject)
        {
            using var scope = harness.NewScope();
            var answer = await ControllerFor(subject, scope).GetApiKeys();
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), "WHAT: listing the keys was refused. WHY: every signed-in person may ask for their keys. HOW: answer with the keys they own.");
            return [.. ((IEnumerable<ApiKeyInfo>)((OkObjectResult)answer).Value!).Select(key => key.Name)];
        }

        private async Task<IActionResult> AsksToDelete(int id, string subject)
        {
            using var scope = harness.NewScope();
            return await ControllerFor(subject, scope).DeleteApiKey(id);
        }

        private static ApiKeyController ControllerFor(string subject, IServiceScope scope)
        {
            var caller = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", subject)], "oidc"));
            var controller = ActivatorUtilities.CreateInstance<ApiKeyController>(scope.ServiceProvider);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = caller, RequestServices = scope.ServiceProvider } };
            return controller;
        }

        private T Store<T>(T row)
            where T : class
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Add(row);
            context.SaveChanges();
            return row;
        }

        private string[] StoredKeys()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ApiKeys.Select(key => key.Name)];
        }
    }
}
