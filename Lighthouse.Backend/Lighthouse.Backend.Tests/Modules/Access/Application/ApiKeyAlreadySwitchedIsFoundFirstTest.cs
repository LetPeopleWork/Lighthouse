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
    public class ApiKeyAlreadySwitchedIsFoundFirstTest
    {
        // Only a slow check reads a salt, so a slow check of this key throws.
        private const string ASaltNobodyCanRead = "!no salt!";

        [Test]
        public async Task A_key_with_its_fast_hash_signs_in_without_a_slow_check_even_when_the_database_lists_an_unused_key_first()
        {
            var sent = ApiKeyText.Read(new string('k', 43))!;
            var neverUsed = new ApiKey { Id = 1, Salt = ASaltNobodyCanRead };
            var alreadyUsed = new ApiKey { Id = 2, Salt = ASaltNobodyCanRead, KeyDigest = sent.Digest };
            var keys = new Mock<IApiKeyRepository>();
            keys.Setup(stored => stored.FindByDigestOrWithoutOneAsync(sent.Digest)).ReturnsAsync([neverUsed, alreadyUsed]);
            var service = new ApiKeyService(
                keys.Object,
                Mock.Of<IUserProfileReader>(profiles => profiles.GetAll() == Array.Empty<UserProfile>()),
                Mock.Of<IApiKeyPermissionStore>(),
                context: null!,
                Mock.Of<IUnitReader>(),
                NullLogger<ApiKeyService>.Instance,
                TimeProvider.System,
                new SlowKeyCheckLimit(Mock.Of<IOptionsMonitor<RateLimitingConfiguration>>(monitor => monitor.CurrentValue == new RateLimitingConfiguration()), TimeProvider.System));

            var answer = await service.ValidateApiKeyWithOwnerAsync(sent.Text);

            Assert.That(
                answer.ApiKeyId,
                Is.EqualTo(2),
                "WHAT: the key whose fast hash matches was not the one that signed in. WHY: a database may list stored keys in any order. HOW: compare every fast hash before the first slow check.");
        }
    }
}
