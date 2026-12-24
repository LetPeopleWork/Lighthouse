using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    [TestFixture]
    public class ApiKeyOfAPersonWithoutAProfileTest
    {
        [Test]
        public async Task A_key_whose_owner_no_longer_has_a_profile_signs_in_without_an_owner()
        {
            var text = ApiKeyText.Make();
            var key = new ApiKey { Id = 7, OwnerSubject = "oidc|alex-chen", CreatedByUser = "Alex Chen" };
            key.ProtectWith(text.PublicId, text.Digest, text.Text);
            var somebodyElse = new UserProfile { Id = 5, Subject = "oidc|sam-weber", DisplayName = "Sam Weber" };
            var keys = new Mock<IApiKeyRepository>();
            keys.Setup(stored => stored.FindByPublicIdAsync(text.PublicId)).ReturnsAsync(key);
            var service = new ApiKeyService(
                keys.Object,
                Mock.Of<IUserProfileReader>(profiles => profiles.GetAll() == new[] { somebodyElse }),
                Mock.Of<IApiKeyPermissionStore>(),
                context: null!,
                Mock.Of<IUnitReader>(),
                NullLogger<ApiKeyService>.Instance,
                TimeProvider.System,
                new SlowKeyCheckLimit(Mock.Of<IOptionsMonitor<RateLimitingConfiguration>>(monitor => monitor.CurrentValue == new RateLimitingConfiguration()), TimeProvider.System));

            var answer = await service.ValidateApiKeyWithOwnerAsync(text.Text);

            Assert.That(
                (answer.IsValid, answer.ApiKeyId, answer.OwnerResolutionState, answer.OwnerSubject),
                Is.EqualTo((true, (int?)7, ApiKeyOwnerResolutionState.Unlinked, (string?)null)),
                "WHAT: a key whose owner has no profile any more was not signed in without an owner. WHY: such a key keeps working with the least rights until somebody revokes it. HOW: treat an owner nobody finds as no owner, not as an error.");
        }
    }
}
