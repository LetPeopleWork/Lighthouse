using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Reads a key entry for an IApiKeyManagement double as the service reads it, in a world whose upper units all sit on
    /// level 2, so a double answers the same rule the controller asks for.
    /// </summary>
    public static class AskedKeyEntry
    {
        public static Task<PermissionRule> ReadAsync(ApiKeyScopeDto entry, CancellationToken cancellationToken)
            => ReadOnLevelTwoAsync(entry, cancellationToken);

        public static void ReadsEntriesAsTheServiceDoes(this Mock<IApiKeyManagement> keys)
        {
            ArgumentNullException.ThrowIfNull(keys);
            keys.Setup(service => service.ReadAskedEntryAsync(It.IsAny<ApiKeyScopeDto>(), It.IsAny<CancellationToken>()))
                .Returns((ApiKeyScopeDto entry, CancellationToken cancellationToken) => ReadAsync(entry, cancellationToken));
        }

        private static async Task<PermissionRule> ReadOnLevelTwoAsync(ApiKeyScopeDto entry, CancellationToken cancellationToken)
        {
            var scope = await AskedScope.ReadAsync(entry.ScopeType, entry.Level, entry.ScopeId, (number, _) => Task.FromResult(UnitId.ForPortfolio(number)), cancellationToken);
            return new PermissionRule(scope, StoredRole.Read(entry.Role, scope));
        }
    }
}
