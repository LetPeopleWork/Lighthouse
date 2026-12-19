using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Two administrators who read the same SSO group rule and both change its role: the first save wins, and the second
    /// is refused instead of silently overwriting it. Run with the real access service over a database of the scenario's
    /// own and no web host.
    /// </summary>
    [TestFixture]
    public class GroupMappingConcurrencyAtThePortTest
    {
        private ServicePortHarness harness = null!;

        private int ruleId;

        [SetUp]
        public void BuildTheServicesAndStoreARule()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, GroupClaimName = "groups" }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var rule = new RbacGroupMapping { GroupValue = "team-alpha-group", Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = 1 };
            context.RbacGroupMappings.Add(rule);
            context.SaveChanges();
            ruleId = rule.Id;
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [Test]
        public async Task A_stale_role_change_of_a_group_rule_is_refused_and_the_first_change_stays()
        {
            var tokenBothAdministratorsRead = TheRule().ConcurrencyToken;

            using (var firstAdministrator = harness.NewScope())
            {
                var first = await firstAdministrator.ServiceProvider.GetRequiredService<IRbacAdministrationService>()
                    .UpdateGroupMappingRoleAsync(ruleId, UserRole.Viewer, tokenBothAdministratorsRead, CancellationToken.None);
                Assert.That(first.Succeeded, Is.True, first.Message);
            }

            using var secondAdministrator = harness.NewScope();
            var secondService = secondAdministrator.ServiceProvider.GetRequiredService<IRbacAdministrationService>();

            Assert.That(
                async () => await secondService.UpdateGroupMappingRoleAsync(ruleId, UserRole.TeamAdmin, tokenBothAdministratorsRead, CancellationToken.None),
                Throws.InstanceOf<DbUpdateConcurrencyException>(),
                "WHAT: a role change made on a stale read was accepted. WHY: it would silently undo the first administrator's change. HOW: compare the rule's concurrency token on save and refuse a mismatch.");

            Assert.That(TheRule().Role, Is.EqualTo(UserRole.Viewer),
                "WHAT: the refused change still overwrote the rule's role. WHY: the first save must stay. HOW: let the failed save change nothing.");
        }

        private RbacGroupMapping TheRule()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().RbacGroupMappings.AsNoTracking().Single(rule => rule.Id == ruleId);
        }
    }
}
