using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Lets a connection a fixture wrote straight into the database list more item types on one level, keeping the
    /// ones it lists already. A Team or Portfolio save is refused when it names a type its connection does not list
    /// for the unit's level, and a fresh connection lists only the create defaults, so a fixture whose units read
    /// other types gives the connection the list an installation upgraded with such units would hold.
    /// </summary>
    public static class ConnectionLevelTypes
    {
        public static void Map(IServiceProvider services, int connectionId, LevelId level, params string[] types)
        {
            using var scope = services.CreateScope();
            var store = scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>();

            var mapping = store.ForConnection(connectionId, CancellationToken.None).GetAwaiter().GetResult();
            var typesByLevel = new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [LevelId.Team] = mapping.TypesOn(LevelId.Team),
                [LevelId.Portfolio] = mapping.TypesOn(LevelId.Portfolio),
            };
            typesByLevel[level] = [.. typesByLevel[level], .. types];

            store.Save(ConnectionMapping.From(connectionId, typesByLevel), CancellationToken.None).GetAwaiter().GetResult();
        }
    }
}
