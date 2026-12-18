using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Integration.Containers;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Everything stored against a unit outside its own row: who may see or administer it, through a person, an SSO
    /// group or an API key, its reports and its rows in the four snapshot tables. Each key is named after the units it
    /// is limited to.
    /// </summary>
    internal static class UnitKeyedRows
    {
        private static readonly DateTime At = new(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);

        private static readonly DateOnly Day = new(2026, 11, 27);

        public static IReadOnlyList<string> EverythingOf(UnitId unit) =>
        [
            $"user permission on {Named(unit)}",
            $"group mapping on {Named(unit)}",
            $"report of {Named(unit)}",
            $"blocked count snapshot of {Named(unit)}",
            $"percentiles snapshot of {Named(unit)}",
            $"process behaviour snapshot of {Named(unit)}",
            $"within SLE snapshot of {Named(unit)}",
            KeyLimitedTo([unit], unit),
        ];

        public static string KeyLimitedTo(IReadOnlyList<UnitId> keyFor, params UnitId[] stillLimitedTo)
            => $"key {KeyName(keyFor)} limited to [{string.Join(", ", stillLimitedTo.Select(Named).Order(StringComparer.Ordinal))}]";

        public static async Task GiveEverythingTo(IServiceProvider services, params UnitId[] units)
        {
            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            var person = new UserProfile { Subject = "ada@letpeoplework.com", SubjectClaimType = "email", DisplayName = "Ada", CreatedAt = At };
            dbContext.UserProfiles.Add(person);
            await dbContext.SaveChangesAsync();

            foreach (var unit in units)
            {
                var onTeam = unit.Level == LevelId.Team;
                var owner = onTeam ? OwnerType.Team : OwnerType.Portfolio;
                dbContext.UserPermissions.Add(new UserPermission { UserProfileId = person.Id, Role = AdminOf(unit), ScopeType = ScopeOf(unit), ScopeId = unit.Number, GrantedAt = At });
                dbContext.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = $"admins of {Named(unit)}", Role = AdminOf(unit), ScopeType = ScopeOf(unit), ScopeId = unit.Number });
                dbContext.Set<Report>().Add(new Report
                {
                    OwnerLevelId = unit.Level.Id,
                    OwnerUnitId = unit.Number,
                    TeamId = onTeam ? unit.Number : null,
                    PortfolioId = onTeam ? null : unit.Number,
                    TemplateKey = "flow-overview",
                    Name = $"Weekly flow of {Named(unit)}",
                    CreatedAt = At,
                    PayloadSchemaVersion = Report.CurrentPayloadSchemaVersion,
                });
                dbContext.Set<BlockedCountSnapshot>().Add(new BlockedCountSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, BlockedCount = 2 });
                dbContext.Set<PercentilesOverTimeSnapshot>().Add(new PercentilesOverTimeSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, Horizon = PercentilesOverTimeSnapshot.NoHorizon });
                dbContext.Set<ProcessBehaviorSnapshot>().Add(new ProcessBehaviorSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, Unpl = 9, Average = 5, Lnpl = 1 });
                dbContext.Set<WithinSleSnapshot>().Add(new WithinSleSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, Horizon = 30, ClosedCount = 4, WithinCount = 3, SlePercentile = 85, SleDays = 10 });
            }

            await dbContext.SaveChangesAsync();

            foreach (var unit in units)
            {
                await AKeyLimitedTo(services, unit);
            }
        }

        public static async Task<int> AKeyLimitedTo(IServiceProvider services, params UnitId[] units)
        {
            var created = await services.GetRequiredService<IApiKeyService>().CreateApiKeyAsync(
                KeyName(units), "Reads the units it is limited to", "Ada", "ada@letpeoplework.com",
                [.. units.Select(unit => new ApiKeyScopeDto { Role = UserRole.Viewer, ScopeType = ScopeOf(unit), ScopeId = unit.Number })]);
            return created.Id;
        }

        /// <summary>One line per row kept against a unit, and one per API key with the units it is still limited to.</summary>
        public static IReadOnlyList<string> WhatIsKeyedToUnits(IServiceProvider services)
        {
            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            var lines = new List<string>();

            lines.AddRange(dbContext.UserPermissions.AsNoTracking().Where(row => row.ScopeType != PermissionScopeType.System).ToList()
                .Select(row => $"user permission on {Named(row.ScopeType, row.ScopeId)}"));
            lines.AddRange(dbContext.RbacGroupMappings.AsNoTracking().Where(row => row.ScopeType != PermissionScopeType.System).ToList()
                .Select(row => $"group mapping on {Named(row.ScopeType, row.ScopeId)}"));
            lines.AddRange(dbContext.Set<Report>().AsNoTracking().ToList()
                .Select(report => $"report of {(report.TeamId is { } team ? Named(UnitId.ForTeam(team)) : Named(UnitId.ForPortfolio(report.PortfolioId!.Value)))}"));
            lines.AddRange(dbContext.Set<BlockedCountSnapshot>().AsNoTracking().ToList().Select(row => $"blocked count snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.Set<PercentilesOverTimeSnapshot>().AsNoTracking().ToList().Select(row => $"percentiles snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.Set<ProcessBehaviorSnapshot>().AsNoTracking().ToList().Select(row => $"process behaviour snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.Set<WithinSleSnapshot>().AsNoTracking().ToList().Select(row => $"within SLE snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.ApiKeys.AsNoTracking().ToList().Select(key => KeyState(dbContext, key.Id)!));

            return [.. lines.Order(StringComparer.Ordinal)];
        }

        /// <summary>A key as access reads it: gone, limited to the units it still names, or with no row at all, which means its owner's full access.</summary>
        public static string? KeyState(LighthouseAppContext dbContext, int keyId)
        {
            var key = dbContext.ApiKeys.AsNoTracking().SingleOrDefault(stored => stored.Id == keyId);
            if (key is null)
            {
                return null;
            }

            var limitedTo = dbContext.ApiKeyPermissions.AsNoTracking().Where(row => row.ApiKeyId == keyId).ToList()
                .Select(row => Named(row.ScopeType, row.ScopeId)).Order(StringComparer.Ordinal).ToList();

            return limitedTo.Count == 0
                ? $"key {key.Name} with no unit, so with its owner's full access"
                : $"key {key.Name} limited to [{string.Join(", ", limitedTo)}]";
        }

        private static string KeyName(IEnumerable<UnitId> units) => $"for {string.Join(" and ", units.Select(Named))}";

        private static string Named(UnitId unit) => $"{unit.Level} {unit.Number}";

        private static string Named(PermissionScopeType scope, int? id) => $"{scope} {id}";

        private static string Named(OwnerType owner, int id) => $"{owner} {id}";

        private static PermissionScopeType ScopeOf(UnitId unit) => unit.Level == LevelId.Team ? PermissionScopeType.Team : PermissionScopeType.Portfolio;

        private static UserRole AdminOf(UnitId unit) => unit.Level == LevelId.Team ? UserRole.TeamAdmin : UserRole.PortfolioAdmin;
    }
}
