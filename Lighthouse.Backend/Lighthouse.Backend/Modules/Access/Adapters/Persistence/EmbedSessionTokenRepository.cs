using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.Access.Adapters.Persistence
{
    public class EmbedSessionTokenRepository(LighthouseAppContext context) : IEmbedSessionTokenRepository
    {
        public async Task AddAsync(EmbedSessionToken token, CancellationToken cancellationToken)
        {
            await context.EmbedSessionTokens.AddAsync(token, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        public Task<EmbedSessionToken?> FindByTokenIdAsync(string tokenId, CancellationToken cancellationToken)
        {
            return context.EmbedSessionTokens
                .AsNoTracking()
                .SingleOrDefaultAsync(token => token.TokenId == tokenId, cancellationToken);
        }

        // One conditional statement, so the number of changed rows says who won and a token is used once.
        public Task<int> TryMarkRedeemedAsync(string tokenId, DateTime redeemedAt, CancellationToken cancellationToken)
        {
            return context.EmbedSessionTokens
                .Where(token => token.TokenId == tokenId
                    && token.RedeemedAt == null
                    && token.RevokedAt == null
                    && token.ExpiresAt > redeemedAt)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.RedeemedAt, redeemedAt),
                    cancellationToken);
        }

        public Task<EmbedSessionToken?> FindByHandshakeNonceHashAsync(string nonceHash, CancellationToken cancellationToken)
        {
            return context.EmbedSessionTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(token => token.HandshakeNonceHash == nonceHash, cancellationToken);
        }

        public Task<int> TryConsumeHandshakeGrantAsync(
            string nonceHash,
            DateTime consumedAt,
            string secretHash,
            DateTime tokenExpiresAt,
            CancellationToken cancellationToken)
        {
            return UnconsumedOutcome(nonceHash, consumedAt)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(token => token.HandshakeConsumedAt, consumedAt)
                        .SetProperty(token => token.SecretHash, secretHash)
                        .SetProperty(token => token.ExpiresAt, tokenExpiresAt),
                    cancellationToken);
        }

        public Task<int> TryConsumeHandshakeRefusalAsync(string nonceHash, DateTime consumedAt, CancellationToken cancellationToken)
        {
            return UnconsumedOutcome(nonceHash, consumedAt)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.HandshakeConsumedAt, consumedAt),
                    cancellationToken);
        }

        public Task<int> PruneSpentAsync(DateTime now, CancellationToken cancellationToken)
        {
            return context.EmbedSessionTokens
                .Where(token => token.ExpiresAt <= now
                    || token.RedeemedAt != null
                    || token.RevokedAt != null)
                .ExecuteDeleteAsync(cancellationToken);
        }

        // The nonce hash stays on the row after collection, so the row can still be found. What decides
        // the winner is therefore that nobody has collected it yet, not that the hash is missing.
        private IQueryable<EmbedSessionToken> UnconsumedOutcome(string nonceHash, DateTime consumedAt)
        {
            return context.EmbedSessionTokens
                .Where(token => token.HandshakeNonceHash == nonceHash
                    && token.HandshakeConsumedAt == null
                    && token.ExpiresAt > consumedAt);
        }
    }
}
