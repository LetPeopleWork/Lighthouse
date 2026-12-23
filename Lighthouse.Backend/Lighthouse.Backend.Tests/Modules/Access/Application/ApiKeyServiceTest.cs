using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using System.Security.Cryptography;
using System.Text;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    public class ApiKeyServiceTest
    {
        private Mock<IApiKeyRepository> repositoryMock;
        private Mock<IUserProfileReader> userProfileReaderMock;
        private Mock<IApiKeyPermissionStore> apiKeyPermissionStoreMock;
        private Mock<ILogger<ApiKeyService>> loggerMock;
        private LighthouseAppContext context;
        private ApiKeyService subject;
        private readonly FakeTimeProvider time = new(TheClocksInstant);

        private static readonly string AnOldKeyNobodyHas = new('n', 43);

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
            apiKeyPermissionStoreMock = new Mock<IApiKeyPermissionStore>();
            loggerMock = new Mock<ILogger<ApiKeyService>>();
            context = new LighthouseAppContext(
                new DbContextOptionsBuilder<LighthouseAppContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                    .Options,
                Mock.Of<ICryptoService>(),
                Mock.Of<ILogger<LighthouseAppContext>>());
            userProfileReaderMock.Setup(r => r.GetAll()).Returns([]);
            apiKeyPermissionStoreMock.Setup(r => r.GetAll()).Returns([]);
            subject = new ApiKeyService(
                repositoryMock.Object,
                userProfileReaderMock.Object,
                apiKeyPermissionStoreMock.Object,
                context,
                Mock.Of<IUnitReader>(),
                loggerMock.Object,
                time);
        }

        [TearDown]
        public void TearDown()
        {
            context.Dispose();
        }

        // --- CreateApiKey ---

        [Test]
        public async Task CreateApiKey_StampsCreatedAtAndGrantedAtWithTheClockInstant_NeverMinValue()
        {
            ApiKey? storedKey = null;
            var storedGrants = new List<ApiKeyPermission>();
            repositoryMock.Setup(r => r.Add(It.IsAny<ApiKey>())).Callback<ApiKey>(k => storedKey = k);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            apiKeyPermissionStoreMock.Setup(r => r.Add(It.IsAny<ApiKeyPermission>())).Callback<ApiKeyPermission>(storedGrants.Add);
            apiKeyPermissionStoreMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            var scope = new List<ApiKeyScopeDto> { new() { Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = 12 } };

            var result = await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject", scope);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedKey!.CreatedAt, Is.EqualTo(TheClocksInstant.UtcDateTime));
                Assert.That(storedKey.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(result.CreatedAt, Is.EqualTo(TheClocksInstant.UtcDateTime));
                Assert.That(result.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(storedGrants.Select(g => g.GrantedAt), Is.EqualTo(new[] { TheClocksInstant.UtcDateTime }));
                Assert.That(storedGrants.Select(g => g.GrantedAt.Kind), Is.All.EqualTo(DateTimeKind.Utc));
            }
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_StampsLastUsedAtWithTheClockInstant()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 78, KeyHash = hash, Salt = salt };
            repositoryMock.Setup(r => r.GetAll()).Returns([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            await subject.ValidateApiKeyWithOwnerAsync(plainText);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(key.LastUsedAt, Is.EqualTo(TheClocksInstant.UtcDateTime));
                Assert.That(key.LastUsedAt?.Kind, Is.EqualTo(DateTimeKind.Utc));
            }
        }

        [Test]
        public async Task CreateApiKey_TwoCallsReturnDifferentKeys()
        {
            SetupSave();

            var result1 = await subject.CreateApiKeyAsync("key1", "desc", "alice", "alice-subject");
            var result2 = await subject.CreateApiKeyAsync("key2", "desc", "alice", "alice-subject");

            Assert.That(result1.PlainTextKey, Is.Not.EqualTo(result2.PlainTextKey));
        }

        [Test]
        public async Task CreateApiKey_PersistsApiKeyWithHash()
        {
            ApiKey? savedKey = null;
            repositoryMock.Setup(r => r.Add(It.IsAny<ApiKey>()))
                .Callback<ApiKey>(k => savedKey = k);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject");

            Assert.That(savedKey, Is.Not.Null);
            Assert.That(savedKey!.KeyHash, Is.Not.Empty);
        }

        [Test]
        public async Task CreateApiKey_StoredHashIsNotPlainTextKey()
        {
            ApiKey? savedKey = null;
            repositoryMock.Setup(r => r.Add(It.IsAny<ApiKey>()))
                .Callback<ApiKey>(k => savedKey = k);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            var result = await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject");

            Assert.That(savedKey!.KeyHash, Is.Not.EqualTo(result.PlainTextKey));
        }

        [Test]
        public async Task CreateApiKey_StoredHashHasSalt()
        {
            ApiKey? savedKey = null;
            repositoryMock.Setup(r => r.Add(It.IsAny<ApiKey>()))
                .Callback<ApiKey>(k => savedKey = k);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject");

            Assert.That(savedKey!.Salt, Is.Not.Empty);
        }

        [Test]
        public async Task CreateApiKey_ReturnsCorrectMetadata()
        {
            SetupSave();

            var result = await subject.CreateApiKeyAsync("my-key", "A description", "alice", "alice-subject");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Name, Is.EqualTo("my-key"));
                Assert.That(result.Description, Is.EqualTo("A description"));
            }
        }

        // --- GetApiKeysByOwnerSubject ---

        [Test]
        public void GetApiKeysByOwnerSubject_ReturnsInfoWithoutHash()
        {
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 1, Name = "key1", Description = "d1", CreatedByUser = "alice", OwnerSubject = "alice-subject", CreatedAt = DateTime.UtcNow },
                new ApiKey { Id = 2, Name = "key2", Description = "d2", CreatedByUser = "bob", OwnerSubject = "bob-subject", CreatedAt = DateTime.UtcNow },
            };
            repositoryMock.Setup(r => r.GetAll()).Returns(keys);

            var result = subject.GetApiKeysByOwnerSubject("alice-subject").ToList();

            Assert.That(result, Has.Count.EqualTo(1));
        }

        [Test]
        public void GetApiKeysByOwnerSubject_MapsMetadataCorrectly()
        {
            var createdAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var lastUsed = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 42, Name = "k", Description = "desc", CreatedByUser = "alice", OwnerSubject = "alice-subject", CreatedAt = createdAt, LastUsedAt = lastUsed },
            };
            repositoryMock.Setup(r => r.GetAll()).Returns(keys);

            var result = subject.GetApiKeysByOwnerSubject("alice-subject").Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(42));
                Assert.That(result.Name, Is.EqualTo("k"));
                Assert.That(result.Description, Is.EqualTo("desc"));
                Assert.That(result.CreatedAt, Is.EqualTo(createdAt));
                Assert.That(result.LastUsedAt, Is.EqualTo(lastUsed));
            }
        }

        [Test]
        public void GetApiKeysByOwnerSubject_PopulatesScopesFromPermissionRows()
        {
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 1, Name = "k1", CreatedByUser = "alice", OwnerSubject = "alice-subject", CreatedAt = DateTime.UtcNow },
                new ApiKey { Id = 2, Name = "k2", CreatedByUser = "alice", OwnerSubject = "alice-subject", CreatedAt = DateTime.UtcNow },
            };
            var permissions = new List<ApiKeyPermission>
            {
                new ApiKeyPermission { Id = 10, ApiKeyId = 1, Role = UserRole.PortfolioAdmin, ScopeType = PermissionScopeType.Portfolio, ScopeId = 7 },
                new ApiKeyPermission { Id = 11, ApiKeyId = 1, Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = 42 },
                new ApiKeyPermission { Id = 12, ApiKeyId = 2, Role = UserRole.Viewer, ScopeType = PermissionScopeType.Portfolio, ScopeId = 9 },
            };
            repositoryMock.Setup(r => r.GetAll()).Returns(keys);
            apiKeyPermissionStoreMock.Setup(r => r.GetAll()).Returns(permissions);

            var result = subject.GetApiKeysByOwnerSubject("alice-subject").ToList();

            var key1Info = result.Single(k => k.Id == 1);
            var key2Info = result.Single(k => k.Id == 2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Has.Count.EqualTo(2));
                Assert.That(key1Info.Scopes, Has.Count.EqualTo(2));
                Assert.That(key1Info.Scopes.Any(s =>
                    s.Role == UserRole.UnitAdmin
                    && s.ScopeType == PermissionScopeType.Portfolio
                    && s.ScopeId == 7), Is.True);
                Assert.That(key1Info.Scopes.Any(s =>
                    s.Role == UserRole.UnitAdmin
                    && s.ScopeType == PermissionScopeType.Team
                    && s.ScopeId == 42), Is.True);
                Assert.That(key2Info.Scopes, Has.Count.EqualTo(1));
                Assert.That(key2Info.Scopes.Single().Role, Is.EqualTo(UserRole.Viewer));
                Assert.That(key2Info.Scopes.Single().ScopeType, Is.EqualTo(PermissionScopeType.Portfolio));
                Assert.That(key2Info.Scopes.Single().ScopeId, Is.EqualTo(9));
            }
        }

        [Test]
        public void GetApiKeysByOwnerSubject_KeyWithoutPermissions_HasEmptyScopes()
        {
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 99, Name = "lonely-key", CreatedByUser = "alice", OwnerSubject = "alice-subject", CreatedAt = DateTime.UtcNow },
            };
            repositoryMock.Setup(r => r.GetAll()).Returns(keys);
            apiKeyPermissionStoreMock.Setup(r => r.GetAll()).Returns([]);

            var result = subject.GetApiKeysByOwnerSubject("alice-subject").Single();

            Assert.That(result.Scopes, Is.Empty);
        }

        // --- DeleteApiKey ---

        [Test]
        public async Task DeleteApiKey_ExistingIdOwnedByCurrentUser_ReturnsTrue()
        {
            repositoryMock.Setup(r => r.Exists(7)).Returns(true);
            repositoryMock.Setup(r => r.GetById(7)).Returns(new ApiKey { Id = 7, CreatedByUser = "alice", OwnerSubject = "alice-subject" });
            repositoryMock.Setup(r => r.Remove(7));
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            var result = await subject.DeleteApiKey(7, "alice-subject");

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task DeleteApiKey_NonExistentId_ReturnsFalse()
        {
            repositoryMock.Setup(r => r.Exists(99)).Returns(false);

            var result = await subject.DeleteApiKey(99, "alice-subject");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task DeleteApiKey_ExistingIdOwnedByDifferentUser_ReturnsFalse()
        {
            repositoryMock.Setup(r => r.Exists(99)).Returns(true);
            repositoryMock.Setup(r => r.GetById(99)).Returns(new ApiKey { Id = 99, CreatedByUser = "bob", OwnerSubject = "bob-subject" });

            var result = await subject.DeleteApiKey(99, "alice-subject");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task DeleteApiKey_NonExistentId_DoesNotCallRemove()
        {
            repositoryMock.Setup(r => r.Exists(99)).Returns(false);

            await subject.DeleteApiKey(99, "alice-subject");

            repositoryMock.Verify(r => r.Remove(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task DeleteApiKey_DifferentOwner_DoesNotCallRemove()
        {
            repositoryMock.Setup(r => r.Exists(99)).Returns(true);
            repositoryMock.Setup(r => r.GetById(99)).Returns(new ApiKey { Id = 99, CreatedByUser = "bob", OwnerSubject = "bob-subject" });

            await subject.DeleteApiKey(99, "alice-subject");

            repositoryMock.Verify(r => r.Remove(It.IsAny<int>()), Times.Never);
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

            repositoryMock.Setup(r => r.GetAll()).Returns(keys);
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

            repositoryMock.Setup(r => r.GetAll()).Returns(keys);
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

        // --- ValidateApiKeyWithOwnerAsync ---

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_InvalidKey_IsNotValid()
        {
            var (_, hash, salt) = GenerateTestKey();
            var keys = new List<ApiKey>
            {
                new ApiKey { Id = 1, Name = "k", KeyHash = hash, Salt = salt, CreatedByUser = "alice", OwnerSubject = "alice-subject" },
            };
            repositoryMock.Setup(r => r.GetAll()).Returns(keys);

            var result = await subject.ValidateApiKeyWithOwnerAsync(AnOldKeyNobodyHas);

            Assert.That(result.IsValid, Is.False);
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_EmptyKey_IsNotValid()
        {
            repositoryMock.Setup(r => r.GetAll()).Returns([]);

            var result = await subject.ValidateApiKeyWithOwnerAsync("");

            Assert.That(result.IsValid, Is.False);
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_NoKeys_IsNotValid()
        {
            repositoryMock.Setup(r => r.GetAll()).Returns([]);

            var result = await subject.ValidateApiKeyWithOwnerAsync(AnOldKeyNobodyHas);

            Assert.That(result.IsValid, Is.False);
        }

        // --- Helpers ---

        private void SetupSave()
        {
            repositoryMock.Setup(r => r.Add(It.IsAny<ApiKey>()));
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
        }

        [Test]
        public async Task CreateApiKey_EmptyScope_GrantsNothing()
        {
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject", []);

            using (Assert.EnterMultipleScope())
            {
                apiKeyPermissionStoreMock.Verify(r => r.Add(It.IsAny<ApiKeyPermission>()), Times.Never);
                apiKeyPermissionStoreMock.Verify(r => r.Save(), Times.Never);
            }
        }

        [Test]
        public async Task CreateApiKey_WithScope_SavesTheGrants()
        {
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            apiKeyPermissionStoreMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            var scope = new List<ApiKeyScopeDto> { new() { Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = 12 } };

            await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject", scope);

            apiKeyPermissionStoreMock.Verify(r => r.Save(), Times.Once);
        }

        [Test]
        public async Task DeleteApiKey_OwnedByTheCaller_RemovesAndSavesIt()
        {
            repositoryMock.Setup(r => r.Exists(7)).Returns(true);
            repositoryMock.Setup(r => r.GetById(7)).Returns(new ApiKey { Id = 7, OwnerSubject = "alice-subject" });
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);

            await subject.DeleteApiKey(7, "alice-subject");

            using (Assert.EnterMultipleScope())
            {
                repositoryMock.Verify(r => r.Remove(7), Times.Once);
                repositoryMock.Verify(r => r.Save(), Times.Once);
            }
        }

        [Test]
        public async Task DeleteApiKey_KeyVanishesBetweenTheExistenceCheckAndTheRead_ReturnsFalse()
        {
            repositoryMock.Setup(r => r.Exists(7)).Returns(true);
            repositoryMock.Setup(r => r.GetById(7)).Returns((ApiKey?)null);

            var result = await subject.DeleteApiKey(7, "alice-subject");

            Assert.That(result, Is.False);
        }

        private static List<UserProfile> OwnerCandidates() =>
        [
            new UserProfile { Id = 5, Subject = "alice-subject", DisplayName = "Alice", Email = "alice@example.com" },
            new UserProfile { Id = 6, Subject = "bob-subject", DisplayName = "Bob", Email = "bob@example.com" },
            new UserProfile { Id = 7, Subject = "carol-subject", DisplayName = "Carol", Email = "" },
        ];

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
            repositoryMock.Setup(r => r.GetAll()).Returns([key]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns(OwnerCandidates());

            var result = await subject.ValidateApiKeyWithOwnerAsync(plainText);

            Assert.That(result.OwnerSubject, Is.EqualTo(expectedSubject));
        }

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_OwnerFoundByCreator_LinksTheKeyToThatProfileAndSavesIt()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 1, KeyHash = hash, Salt = salt, CreatedByUser = "Alice" };
            repositoryMock.Invocations.Clear();
            repositoryMock.Setup(r => r.GetAll()).Returns([key]);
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

        // A key as it was made before keys had an ID, with the slow hash that was stored for it.
        private static (string plainText, string hash, string salt) GenerateTestKey()
        {
            const string plainText = "Zm9yLXRoZS1tb250aGx5LXJlcG9ydC1vZi1BbGV4LUM";
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(plainText), salt, 100_000, HashAlgorithmName.SHA256, 32);
            return (plainText, Convert.ToBase64String(hash), Convert.ToBase64String(salt));
        }

        // --- Authorization telemetry ---

        [Test]
        public async Task ValidateApiKeyWithOwnerAsync_WhenOwnerUnlinked_LogsWarning()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            var key = new ApiKey { Id = 77, KeyHash = hash, Salt = salt };
            repositoryMock.Setup(r => r.GetAll()).Returns([key]);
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
            repositoryMock.Setup(r => r.GetAll()).Returns([key]);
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

        [Test]
        public async Task SigningIn_NeverLogsTheKeyOrWhatIsStoredForIt()
        {
            var (plainText, hash, salt) = GenerateTestKey();
            repositoryMock.Setup(r => r.GetAll()).Returns([new ApiKey { Id = 1, KeyHash = hash, Salt = salt }]);
            repositoryMock.Setup(r => r.Save()).Returns(Task.CompletedTask);
            var created = await subject.CreateApiKeyAsync("my-key", "desc", "alice", "alice-subject");
            string[] presented = [plainText, AnOldKeyNobodyHas, created.PlainTextKey, created.PlainTextKey[..^1]];

            foreach (var key in presented)
            {
                await subject.ValidateApiKeyWithOwnerAsync(key);
            }

            var logged = loggerMock.Invocations
                .Where(call => call.Method.Name == nameof(ILogger.Log))
                .Select(call => call.Arguments[2].ToString()!)
                .ToList();
            string[] secrets = [.. presented, .. presented.Select(FastHashOf), hash, created.PlainTextKey[^43..]];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(logged, Is.Not.Empty, "WHAT: nothing was logged. WHY: without a log line this test proves nothing. HOW: sign in with a key whose owner is unknown, which is logged.");
                Assert.That(logged.Where(line => secrets.Any(secret => line.Contains(secret, StringComparison.Ordinal))), Is.Empty, "WHAT: a log line carries a key or its hash. WHY: whoever reads the log could use the key. HOW: log only the number of the stored key.");
            }
        }

        private static string FastHashOf(string key) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

        [Test]
        public void DeleteApiKey_WhenOwnerSubjectMismatch_LogsWarning()
        {
            var profile = new UserProfile { Id = 5, Subject = "alice-subject", DisplayName = "Alice" };
            var key = new ApiKey { Id = 99, OwnerSubject = "alice-subject" };
            repositoryMock.Setup(r => r.Exists(99)).Returns(true);
            repositoryMock.Setup(r => r.GetById(99)).Returns(key);
            userProfileReaderMock.Setup(r => r.GetAll()).Returns([profile]);

            subject.DeleteApiKey(99, "other-subject");

            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("99")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}
