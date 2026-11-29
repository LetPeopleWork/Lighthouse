using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    /// <summary>
    /// A key restricted to some units is created with all of its permission rows or not at all. A key with no rows
    /// answers with its owner's full access, so a key that is left behind when its rows cannot be saved would give more
    /// than was asked for. The service is taken from a container built as the product builds it, over a relational
    /// SQLite database held in memory, so the key and its rows are written by the real repositories.
    /// </summary>
    [TestFixture]
    public class ApiKeyServiceCreatesAllOrNothingTest
    {
        private const string Owner = "ada-subject";

        private static readonly DateTimeOffset Now = new(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);

        private SqliteConnection connection = null!;

        private PermissionRowsThatCannotBeSaved permissionRowsFail = null!;

        private ServiceProvider services = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            permissionRowsFail = new PermissionRowsThatCannotBeSaved();
            services = AccessAsTheProductBuildsIt(connection, permissionRowsFail);

            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.EnsureCreated();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            services.Dispose();
            connection.Dispose();
        }

        [Test]
        public async Task A_key_for_Team_3_whose_permission_rows_cannot_be_saved_is_not_created()
        {
            permissionRowsFail.OnTheNextSave();

            await Assert.ThrowsAsync<InvalidOperationException>(
                async () => await WhenAdaCreatesAKey("Team 3 reader", ViewerOn(PermissionScopeType.Team, 3)),
                "WHAT: creating a key whose permission rows could not be saved did not fail. WHY: a failed create must say so. HOW: let the save's error leave the create.");

            ThenNoKeyAndNoPermissionRowIsStored();
        }

        [Test]
        public async Task A_key_that_could_not_be_created_leaves_nothing_behind_for_the_next_key_created_in_the_same_request()
        {
            using var request = services.CreateScope();
            var keys = request.ServiceProvider.GetRequiredService<IApiKeyService>();
            permissionRowsFail.OnTheNextSave();
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await keys.CreateApiKeyAsync("Team 3 reader", "", "Ada", Owner, ViewerOn(PermissionScopeType.Team, 3)));

            var created = await keys.CreateApiKeyAsync("Portfolio 2 reader", "", "Ada", Owner, ViewerOn(PermissionScopeType.Portfolio, 2));

            ThenTheStoredKeysAre((created.Id, "Portfolio 2 reader", [$"{UserRole.Viewer} on {PermissionScopeType.Portfolio} 2"]));
        }

        [Test]
        public async Task A_key_for_Team_3_and_Portfolio_2_is_stored_with_exactly_those_two_permission_rows()
        {
            var created = await WhenAdaCreatesAKey(
                "Team 3 and Portfolio 2",
                [.. ViewerOn(PermissionScopeType.Team, 3), .. ViewerOn(PermissionScopeType.Portfolio, 2)]);

            ThenTheStoredKeysAre((created.Id, "Team 3 and Portfolio 2",
                [$"{UserRole.Viewer} on {PermissionScopeType.Portfolio} 2", $"{UserRole.Viewer} on {PermissionScopeType.Team} 3"]));
        }

        [Test]
        public async Task A_key_created_without_a_scope_is_stored_with_no_permission_row_as_before()
        {
            var created = await WhenAdaCreatesAKey("Everything Ada may do", []);

            ThenTheStoredKeysAre((created.Id, "Everything Ada may do", []));
        }

        private static List<ApiKeyScopeDto> ViewerOn(PermissionScopeType scope, int id)
            => [new ApiKeyScopeDto { Role = UserRole.Viewer, ScopeType = scope, ScopeId = id }];

        private async Task<ApiKeyCreationResult> WhenAdaCreatesAKey(string name, IReadOnlyList<ApiKeyScopeDto> scope)
        {
            using var request = services.CreateScope();
            return await request.ServiceProvider.GetRequiredService<IApiKeyService>().CreateApiKeyAsync(name, "", "Ada", Owner, scope);
        }

        private void ThenNoKeyAndNoPermissionRowIsStored()
        {
            var (keys, rows) = WhatIsStored();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(keys.Select(key => key.Name), Is.Empty,
                    "WHAT: a key was stored although its permission rows were not. WHY: a key with no rows answers with its owner's full access. HOW: save the key and its rows in one transaction that rolls back as a whole.");
                Assert.That(rows.Select(Described), Is.Empty,
                    "WHAT: permission rows were stored for a key that was not created. WHY: a create is all or nothing. HOW: roll back every row of the failed create.");
            }
        }

        private void ThenTheStoredKeysAre(params (int Id, string Name, string[] Rows)[] expected)
        {
            var (keys, rows) = WhatIsStored();
            var stored = keys.Select(key => (key.Id, key.Name, Rows: rows.Where(row => row.ApiKeyId == key.Id).Select(Described).Order().ToArray())).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.Select(Shown), Is.EqualTo(expected.Select(Shown)),
                    "WHAT: the stored keys and their permission rows differ from the keys created. WHY: each key holds exactly the rows it was created with, and a failed create stores nothing. HOW: save a key with its rows in one transaction, and forget what a failed create added.");
                Assert.That(rows.Select(row => row.ApiKeyId).Distinct(), Is.SubsetOf(keys.Select(key => key.Id)),
                    "WHAT: a permission row belongs to no stored key. WHY: rows only exist with their key. HOW: roll back the rows of a failed create.");
            }
        }

        private static string Shown((int Id, string Name, string[] Rows) key) => $"key {key.Id} '{key.Name}': [{string.Join(", ", key.Rows)}]";

        private static string Described(ApiKeyPermission row) => $"{row.Role} on {row.ScopeType} {row.ScopeId}";

        private (List<ApiKey> Keys, List<ApiKeyPermission> Rows) WhatIsStored()
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return ([.. context.ApiKeys.AsNoTracking().OrderBy(key => key.Id)], [.. context.ApiKeyPermissions.AsNoTracking()]);
        }

        private static ServiceProvider AccessAsTheProductBuildsIt(SqliteConnection connection, IInterceptor permissionRowsFail)
        {
            var collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddSingleton<ICryptoService, FakeCryptoService>();
            collection.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            collection.AddDbContext<LighthouseAppContext>(options => options.UseSqlite(connection).AddInterceptors(permissionRowsFail));
            collection.AddScoped<IApiKeyRepository, ApiKeyRepository>();
            collection.AddScoped<IRepository<UserProfile>, UserProfileRepository>();
            collection.AddScoped<IRepository<ApiKeyPermission>, ApiKeyPermissionRepository>();
            collection.AddAccess();
            return collection.BuildServiceProvider();
        }

        /// <summary>
        /// Stands for a database that refuses the permission rows, once, as a lost connection or a full disk would.
        /// </summary>
        private sealed class PermissionRowsThatCannotBeSaved : SaveChangesInterceptor
        {
            private bool armed;

            public void OnTheNextSave() => armed = true;

            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                RefuseWhenPermissionRowsAreSaved(eventData.Context);
                return base.SavingChangesAsync(eventData, result, cancellationToken);
            }

            public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
            {
                RefuseWhenPermissionRowsAreSaved(eventData.Context);
                return base.SavingChanges(eventData, result);
            }

            private void RefuseWhenPermissionRowsAreSaved(DbContext? context)
            {
                if (!armed || context is null || !context.ChangeTracker.Entries<ApiKeyPermission>().Any(entry => entry.State == EntityState.Added))
                {
                    return;
                }

                armed = false;
                throw new InvalidOperationException("The permission rows of the key could not be saved.");
            }
        }
    }
}
