using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    // Single use and clearing spent rows are each one conditional statement over the stored row.
    // The HTTP tests reach them only at whatever instant the clock is at, so the edges are pinned
    // here at the exact instant.
    public class EmbedSessionTokenRepositoryTest
    {
        private static readonly DateTime Now = new(2026, 8, 4, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = Now.AddMinutes(5);
        private static readonly DateTime Earlier = Now.AddMinutes(-5);

        private const int ApiKeyId = 41;
        private const int OtherApiKeyId = 42;

        private static readonly int[] OnlyTheFirstCollectionOfEach = [1, 0, 1, 0];
        private static readonly int[] OnlyTheOpenWindow = [0, 1];

        private ServicePortHarness harness = null!;
        private LighthouseAppContext databaseContext = null!;

        // The tokens carry a foreign key to the owning API key, so the keys have to exist first.
        [SetUp]
        public void SetUp()
        {
            harness = new ServicePortHarness();
            databaseContext = harness.NewScope().ServiceProvider.GetRequiredService<LighthouseAppContext>();

            databaseContext.ApiKeys.AddRange(AnApiKey(ApiKeyId), AnApiKey(OtherApiKeyId));
            databaseContext.SaveChanges();
        }

        [TearDown]
        public void TearDown()
        {
            databaseContext.Dispose();
            harness.Dispose();
        }

        [Test]
        public async Task A_token_is_refused_at_the_instant_it_expires_and_redeemed_a_second_before()
        {
            await GivenTokens(
                AToken("expires-exactly-now", expiresAt: Now),
                AToken("expires-a-second-later", expiresAt: Now.AddSeconds(1)));

            var atTheBoundary = await CreateSubject().TryMarkRedeemedAsync("expires-exactly-now", Now, CancellationToken.None);
            var insideTheWindow = await CreateSubject().TryMarkRedeemedAsync("expires-a-second-later", Now, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(atTheBoundary, Is.Zero,
                    "expiry is exclusive: a token is dead at its own ExpiresAt, not one tick after it");
                Assert.That(insideTheWindow, Is.EqualTo(1),
                    "differential control: the same call inside the window still marks exactly one row");
            }
        }

        [Test]
        public async Task A_token_that_was_redeemed_revoked_or_has_expired_is_refused()
        {
            await GivenTokens(
                Spent(AToken("already-redeemed", expiresAt: Later), redeemedAt: Earlier),
                Revoked(AToken("revoked", expiresAt: Later), revokedAt: Earlier),
                AToken("expired", expiresAt: Earlier),
                AToken("outstanding", expiresAt: Later));

            var redeemedAgain = await CreateSubject().TryMarkRedeemedAsync("already-redeemed", Now, CancellationToken.None);
            var revoked = await CreateSubject().TryMarkRedeemedAsync("revoked", Now, CancellationToken.None);
            var expired = await CreateSubject().TryMarkRedeemedAsync("expired", Now, CancellationToken.None);
            var outstanding = await CreateSubject().TryMarkRedeemedAsync("outstanding", Now, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(redeemedAgain, Is.Zero,
                    "single use is the affected-row count: a second redemption of the same token is a second session");
                Assert.That(revoked, Is.Zero);
                Assert.That(expired, Is.Zero);
                Assert.That(outstanding, Is.EqualTo(1),
                    "differential control: without it a zero everywhere proves only that the predicate never matches");
            }
        }

        [Test]
        public async Task Clearing_spent_tokens_removes_the_redeemed_revoked_and_expired_ones_and_keeps_the_rest()
        {
            await GivenTokens(
                AToken("expires-exactly-now", expiresAt: Now),
                Spent(AToken("redeemed-but-unexpired", expiresAt: Later), redeemedAt: Earlier),
                Revoked(AToken("revoked-but-unexpired", expiresAt: Later), revokedAt: Earlier),
                AToken("outstanding", expiresAt: Later),
                Collected(AToken("collected-not-yet-redeemed", expiresAt: Later), collectedAt: Earlier));

            var deleted = await CreateSubject().PruneSpentAsync(Now, CancellationToken.None);
            var survivors = await databaseContext.EmbedSessionTokens.AsNoTracking().Select(token => token.TokenId).ToListAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deleted, Is.EqualTo(3));
                Assert.That(survivors, Is.EquivalentTo(["outstanding", "collected-not-yet-redeemed"]),
                    "each spent state is enough on its own, and a token still waiting to be redeemed, collected or not, must survive the clearing that every sign-in performs");
            }
        }

        [Test]
        public async Task A_sign_in_outcome_is_collected_once_and_a_later_attempt_changes_nothing()
        {
            var granted = AwaitingCollection(AToken("granted", expiresAt: Later), "granted-nonce");
            var refused = AwaitingCollection(AToken("refused", expiresAt: Later), "refused-nonce");
            await GivenTokens(granted, refused);

            var grant = await Grant("granted-nonce", Now, "first-secret", Later.AddMinutes(1));
            var grantAgain = await Grant("granted-nonce", Now.AddSeconds(1), "second-secret", Later.AddHours(1));
            var refusal = await CreateSubject().TryConsumeHandshakeRefusalAsync("refused-nonce", Now, CancellationToken.None);
            var grantAfterRefusal = await Grant("refused-nonce", Now.AddSeconds(1), "late-secret", Later.AddHours(1));
            var rows = await databaseContext.EmbedSessionTokens.AsNoTracking().ToDictionaryAsync(token => token.TokenId!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { grant, grantAgain, refusal, grantAfterRefusal }, Is.EqualTo(OnlyTheFirstCollectionOfEach),
                    "one sign-in outcome is handed out once: a second collection would mint a second session");
                Assert.That(rows["granted"].SecretHash, Is.EqualTo("first-secret"),
                    "the winning collection stores its secret and no later one replaces it");
                Assert.That(rows["granted"].ExpiresAt, Is.EqualTo(Later.AddMinutes(1)),
                    "the winning collection starts the token's own lifetime in the same write as its secret");
                Assert.That(rows["refused"].SecretHash, Is.EqualTo("hash-of-refused"),
                    "a refusal that was already collected cannot be turned into a token");
            }
        }

        [Test]
        public async Task A_sign_in_outcome_cannot_be_collected_at_or_after_the_instant_its_window_closes()
        {
            await GivenTokens(
                AwaitingCollection(AToken("closes-exactly-now", expiresAt: Now), "closed-nonce"),
                AwaitingCollection(AToken("closes-a-second-later", expiresAt: Now.AddSeconds(1)), "open-nonce"));

            var closed = await Grant("closed-nonce", Now, "secret", Later);
            var open = await Grant("open-nonce", Now, "secret", Later);

            Assert.That(new[] { closed, open }, Is.EqualTo(OnlyTheOpenWindow),
                "an outcome is dead at the instant its window closes, not one tick after it");
        }

        private Task<int> Grant(string nonceHash, DateTime collectedAt, string secretHash, DateTime tokenExpiresAt)
        {
            return CreateSubject().TryConsumeHandshakeGrantAsync(nonceHash, collectedAt, secretHash, tokenExpiresAt, CancellationToken.None);
        }

        private static EmbedSessionToken AwaitingCollection(EmbedSessionToken token, string nonceHash)
        {
            token.HandshakeNonceHash = nonceHash;
            return token;
        }

        private static EmbedSessionToken Collected(EmbedSessionToken token, DateTime collectedAt)
        {
            token.HandshakeConsumedAt = collectedAt;
            return token;
        }

        private EmbedSessionTokenRepository CreateSubject()
        {
            return new EmbedSessionTokenRepository(databaseContext);
        }

        private async Task GivenTokens(params EmbedSessionToken[] tokens)
        {
            databaseContext.EmbedSessionTokens.AddRange(tokens);
            await databaseContext.SaveChangesAsync();
        }

        private static ApiKey AnApiKey(int apiKeyId)
        {
            return new ApiKey
            {
                Id = apiKeyId,
                Name = $"embed-repository-key-{apiKeyId}",
                KeyHash = "hash",
                Salt = "salt",
            };
        }

        private static EmbedSessionToken AToken(string tokenId, DateTime expiresAt, int apiKeyId = ApiKeyId)
        {
            return new EmbedSessionToken
            {
                TokenId = tokenId,
                SecretHash = $"hash-of-{tokenId}",
                ApiKeyId = apiKeyId,
                CreatedAt = Earlier,
                ExpiresAt = expiresAt,
            };
        }

        private static EmbedSessionToken Spent(EmbedSessionToken token, DateTime redeemedAt)
        {
            token.RedeemedAt = redeemedAt;
            return token;
        }

        private static EmbedSessionToken Revoked(EmbedSessionToken token, DateTime revokedAt)
        {
            token.RevokedAt = revokedAt;
            return token;
        }
    }
}
