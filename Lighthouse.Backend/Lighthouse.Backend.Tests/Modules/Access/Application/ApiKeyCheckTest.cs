using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    public class ApiKeyCheckTest
    {
        private Mock<IApiKeyRepository> repositoryMock;
        private Mock<IUserProfileReader> userProfileReaderMock;
        private Mock<ILogger<ApiKeyCheck>> loggerMock;
        private ApiKeyCheck subject;
        private readonly FakeTimeProvider time = new(TheClocksInstant);

        private static readonly DateTimeOffset TheClocksInstant = new(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);

        /// <summary>
        /// The clock's local zone is moved far off UTC, so a stamp taken from the local wall clock
        /// instead of the UTC instant lands fourteen hours away and fails on its value, not only on its kind.
        /// </summary>
        [SetUp]
        public void Setup()
        {
            time.SetLocalTimeZone(TestZones.FarAheadOfUtc);
            repositoryMock = new Mock<IApiKeyRepository>();
            userProfileReaderMock = new Mock<IUserProfileReader>();
            loggerMock = new Mock<ILogger<ApiKeyCheck>>();
            userProfileReaderMock.Setup(r => r.GetAll()).Returns([]);
            subject = new ApiKeyCheck(
                repositoryMock.Object,
                userProfileReaderMock.Object,
                loggerMock.Object,
                time,
                SlowKeyCheckLimits.WithTheBuiltInNumbers(time));
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_StampsLastUsedAtWithTheClockInstant()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 78, KeyHash = hash, Salt = salt };
            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            await subject.ValidateApiKeyWithOwnerAsync(plainText);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(key.LastUsedAt, Is.EqualTo(TheClocksInstant.UtcDateTime));
                Assert.That(key.LastUsedAt?.Kind, Is.EqualTo(DateTimeKind.Utc));
            }
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_ResolvedOwner_ReturnsResolvedState()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 1, Name = "k", KeyHash = hash, Salt = salt, CreatedByUser = "alice", OwnerSubject = "alice-subject" },
            };
            var profiles = new List<UserProfile>
            {
                new UserProfile { Id = 5, Subject = "alice-subject", SubjectClaimType = "sub", DisplayName = "Alice" },
            };

            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync(keys);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns(profiles);

            var result = await subject.ValidateApiKeyWithOwnerAsync(plainText);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.OwnerResolutionState, Is.EqualTo(ApiKeyOwnerResolutionState.Resolved));
                Assert.That(result.OwnerSubject, Is.EqualTo("alice-subject"));
            }
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_UnlinkedOwner_ReturnsUnlinkedState()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 1, Name = "k", KeyHash = hash, Salt = salt, CreatedByUser = "unknown" },
            };

            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync(keys);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns([]);

            var result = await subject.ValidateApiKeyWithOwnerAsync(plainText);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.OwnerResolutionState, Is.EqualTo(ApiKeyOwnerResolutionState.Unlinked));
                Assert.That(result.OwnerSubject, Is.Null);
            }
        }

        [TestCase(5, "bob-subject", "", "alice-subject", TestName = "The linked profile wins over a stale subject")]
        [TestCase(99, "bob-subject", "", "bob-subject", TestName = "A link to a deleted profile falls back to the subject")]
        [TestCase(null, null, "Alice", "alice-subject", TestName = "A key with no owner is matched by its creator's display name")]
        [TestCase(null, null, "BOB@example.com", "bob-subject", TestName = "A key with no owner is matched by its creator's email, ignoring case")]
        [TestCase(null, null, "", null, TestName = "A key with no owner and no creator stays unlinked")]
        public async Task ValidateApiKeyWithOwnerAsync_ResolvesTheOwnerFromWhatTheKeyRecords(
            int? ownerProfileId, string? ownerSubject, string createdByUser, string? expectedSubject)
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 1, KeyHash = hash, Salt = salt, OwnerUserProfileId = ownerProfileId, OwnerSubject = ownerSubject, CreatedByUser = createdByUser };
            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns(OwnerCandidates());

            var result = await subject.ValidateApiKeyWithOwnerAsync(plainText);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsValid, Is.True);
                Assert.That(result.OwnerSubject, Is.EqualTo(expectedSubject));
            }
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_OwnerFoundByCreator_LinksTheKeyToThatProfileAndSavesIt()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 1, KeyHash = hash, Salt = salt, CreatedByUser = "Alice" };
            repositoryMock.Invocations.Clear();
            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns(OwnerCandidates());

            await subject.ValidateApiKeyWithOwnerAsync(plainText);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(key.OwnerUserProfileId, Is.EqualTo(5));
                Assert.That(key.OwnerSubject, Is.EqualTo("alice-subject"));
                repositoryMock.Verify(r => r.Save(), Times.Once);
            }
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_WhenOwnerUnlinked_LogsWarning()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 77, KeyHash = hash, Salt = salt };
            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns([]);

            await subject.ValidateApiKeyWithOwnerAsync(plainText);

            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("77")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_WhenOwnerResolved_LogsDebug()
        {
            var profile = new UserProfile { Id = 5, Subject = "alice-subject", DisplayName = "Alice" };
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 88, KeyHash = hash, Salt = salt, OwnerSubject = "alice-subject" };
            repositoryMock.Setup(r => r.FindByDigestOrWithoutOneAsync(It.IsAny<string>())).ReturnsAsync([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns([profile]);

            await subject.ValidateApiKeyWithOwnerAsync(plainText);

            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Debug,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("88")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        private static List<UserProfile> OwnerCandidates() =>
        [
            new UserProfile { Id = 5, Subject = "alice-subject", DisplayName = "Alice", Email = "alice@example.com" },
            new UserProfile { Id = 6, Subject = "bob-subject", DisplayName = "Bob", Email = "bob@example.com" },
            new UserProfile { Id = 7, Subject = "carol-subject", DisplayName = "Carol", Email = "" },
        ];

        // A key as it was made before keys had an ID, with the slow hash that was stored for it.
        private static (string plainText, string hash, string salt) GenerateTestKey()
        {
            const string plainText = "Zm9yLXRoZS1tb250aGx5LXJlcG9ydC1vZi1BbGV4LUM";
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(plainText), salt, 100_000, HashAlgorithmName.SHA256, 32);
            return (plainText, Convert.ToBase64String(hash), Convert.ToBase64String(salt));
        }
    }
}
