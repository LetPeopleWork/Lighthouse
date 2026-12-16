using Lighthouse.Backend.Models;
using System.Security.Claims;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.Modules.Access.Application
{
    public class FeatureMoveAuthorization(IRbacAdministrationService rbacAdministrationService) : IFeatureMoveAuthorization
    {
        public async Task<IReadOnlyDictionary<int, FeatureMoveVerdict>> GetVerdictsAsync(
            ClaimsPrincipal user,
            IReadOnlyCollection<Feature> features,
            ISet<int> readableUpperUnitIds,
            CancellationToken cancellationToken = default)
        {
            var requestedUpperUnitIds = features
                .SelectMany(feature => feature.UpperUnits)
                .Select(portfolio => portfolio.Id)
                .Distinct()
                .ToArray();

            // One lookup for the whole page, not one per row (OQ-1). At five hundred Features the per-row
            // form is a thousand permission checks for a list nobody asked to be authorized.
            var writableUpperUnitIds = await rbacAdministrationService
                .GetWritableUpperUnitIdsAsync(user, requestedUpperUnitIds, cancellationToken)
                .ConfigureAwait(false);

            var writable = writableUpperUnitIds is { } ? writableUpperUnitIds.ToHashSet() : requestedUpperUnitIds.ToHashSet();

            return features.ToDictionary(
                feature => feature.Id,
                feature => VerdictFor(feature, writable, readableUpperUnitIds));
        }

        private static FeatureMoveVerdict VerdictFor(Feature feature, HashSet<int> writableUpperUnitIds, ISet<int> readableUpperUnitIds)
        {
            if (feature.UpperUnits.Count == 0)
            {
                return new FeatureMoveVerdict(false, FeatureMoveVerdict.NotInAnyPortfolio, []);
            }

            var blocking = feature.UpperUnits
                .Where(portfolio => !writableUpperUnitIds.Contains(portfolio.Id))
                .ToList();

            if (blocking.Count == 0)
            {
                return FeatureMoveVerdict.Allowed;
            }

            // Symmetric with what the row already discloses (FeatureDto hides unreadable Portfolios): the
            // refusal stays true without telling the caller a Portfolio they cannot see exists.
            var nameable = blocking
                .Where(portfolio => readableUpperUnitIds.Contains(portfolio.Id))
                .ToList();

            return new FeatureMoveVerdict(false, FeatureMoveVerdict.NoWriteOnEveryPortfolio, nameable);
        }
    }
}
