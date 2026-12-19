using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// A person creates an API key, sees it in their list and deletes it, with the real key service over a database of
    /// the scenario's own and no web host. What the list shows of a key's limits is read back from what creating it stored.
    /// How the answers are named on the wire is asserted once, on the wire contract.
    /// </summary>
    [TestFixture]
    public class ApiKeysAtThePortTest
    {
        private const string Owner = "oidc|alex-chen";

        private const int PortfolioNumber = 7;

        private ServicePortHarness harness = null!;

        [SetUp]
        public void BuildTheService()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [Test]
        public async Task A_key_that_was_created_is_listed_until_it_is_deleted()
        {
            var created = await Create("report key", "for the monthly report", scope: null);

            var listedAfterCreate = ListedFor(Owner);
            var deleted = await Delete(created.Id, Owner);
            var listedAfterDelete = ListedFor(Owner);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.Id, Is.GreaterThan(0), "WHAT: the new key has no id. WHY: the list and the delete name a key by it. HOW: return the stored id.");
                Assert.That(created.PlainTextKey, Is.Not.Empty, "WHAT: the new key came back without its secret. WHY: it is shown once, at creation. HOW: return the generated key.");
                Assert.That(listedAfterCreate.Select(key => (key.Id, key.Name, key.Description)), Is.EqualTo(new[] { (created.Id, "report key", "for the monthly report") }), "WHAT: the new key is not the only one listed. WHY: a person sees the keys they own. HOW: list the keys stored for the owner.");
                Assert.That(deleted, Is.True, "WHAT: deleting the person's own key was refused. WHY: an owner may delete a key. HOW: remove a key owned by the caller.");
                Assert.That(listedAfterDelete, Is.Empty, "WHAT: a deleted key is still listed. WHY: it can no longer sign anyone in. HOW: remove the stored key.");
            }
        }

        [Test]
        public async Task A_key_is_listed_to_its_owner_only_and_only_its_owner_deletes_it()
        {
            var created = await Create("report key", string.Empty, scope: null);

            var deletedByAStranger = await Delete(created.Id, "oidc|sam-weber");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ListedFor("oidc|sam-weber"), Is.Empty, "WHAT: a key shows in another person's list. WHY: a person sees only the keys they own. HOW: filter the list by the owner's subject.");
                Assert.That(deletedByAStranger, Is.False, "WHAT: a stranger deleted the key. WHY: any other id answers as if it did not exist. HOW: delete only where the owner's subject matches.");
                Assert.That(ListedFor(Owner), Has.Count.EqualTo(1), "WHAT: the key is gone after a stranger's delete. WHY: the refusal must change nothing. HOW: leave the key stored.");
            }
        }

        [Test]
        public async Task A_key_limited_to_one_role_on_one_unit_lists_that_limit()
        {
            await Create("limited key", string.Empty, [new ApiKeyScopeDto { Role = UserRole.PortfolioAdmin, ScopeType = PermissionScopeType.Portfolio, ScopeId = PortfolioNumber }]);

            var listed = ListedFor(Owner);

            Assert.That(listed, Has.Count.EqualTo(1), "WHAT: the limited key is not listed once. WHY: the list shows each stored key once. HOW: list the key and its rows together.");
            Assert.That(
                listed[0].Scopes.Select(scope => (scope.Role, scope.ScopeType, scope.ScopeId)),
                Is.EqualTo(new[] { (UserRole.UnitAdmin, PermissionScopeType.Portfolio, (int?)PortfolioNumber) }),
                "WHAT: the list does not show the key's limit as it was asked for. WHY: a person checks what a key may do from the list. HOW: read the stored rows back with their role, scope and unit.");
        }

        private async Task<ApiKeyCreationResult> Create(string name, string description, IReadOnlyList<ApiKeyScopeDto>? scope)
        {
            using var scopeOfTheStep = harness.NewScope();
            return await Keys(scopeOfTheStep).CreateApiKeyAsync(name, description, "Alex Chen", Owner, scope);
        }

        private List<ApiKeyInfo> ListedFor(string owner)
        {
            using var scopeOfTheStep = harness.NewScope();
            return [.. Keys(scopeOfTheStep).GetApiKeysByOwnerSubject(owner)];
        }

        private async Task<bool> Delete(int id, string owner)
        {
            using var scopeOfTheStep = harness.NewScope();
            return await Keys(scopeOfTheStep).DeleteApiKey(id, owner);
        }

        private static IApiKeyService Keys(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyService>();
    }
}
