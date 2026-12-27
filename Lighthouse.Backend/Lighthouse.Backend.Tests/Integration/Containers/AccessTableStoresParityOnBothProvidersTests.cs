using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// API-key permission rows are written through a named port. On SQLite and on Postgres alike, one save must
    /// write the pending key of another table too, and a restricted key created through ApiKeyManagement must be
    /// stored with exactly its rows, or, when its rows are refused, with neither the key nor any row, leaving the
    /// next create in the same request clean.
    /// </summary>
    [TestFixture]
    public class AccessTableStoresParityOnBothProvidersTests : IntegrationFixture
    {
        private const string ReaderContract = "Lighthouse.Backend.Modules.Access.Application.IUserProfileReader";

        private const string StoreContract = "Lighthouse.Backend.Modules.Access.Application.IApiKeyPermissionStore";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.Access.Adapters.Persistence.ApiKeyPermissionStore";

        private const string Owner = "ada-subject";

        private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

        private static readonly string[] TheKeyThePermissionStoreSaved = ["Pending key"];

        private static readonly string[] TheKeyForTwoUnitsWithItsRows = ["Team 3 and Portfolio 2|Ada|PortfolioAdmin on Portfolio 2, Viewer on Team 3"];

        private static readonly string[] NothingStored = [];

        private static readonly string[] TheKeyCreatedAfterTheRefusalWithItsOwnRows = ["Portfolio 2 reader|Ada|Viewer on Portfolio 2"];

        private readonly Dictionary<Database, Instance> instances = [];

        private SharedPostgresContainer? postgres;

        public enum Database
        {
            Sqlite,
            Postgres,
        }

        [OneTimeTearDown]
        public async Task StopDatabases()
        {
            foreach (var instance in instances.Values)
            {
                await instance.DisposeAsync();
            }

            if (postgres is not null)
            {
                await postgres.DisposeAsync();
            }
        }

        /// <summary>A pending API key added through the key repository is saved by the permission store Save.</summary>
        [Test]
        public async Task One_save_also_saves_the_pending_key_of_another_table_in_the_same_unit_of_work([Values] Database database)
        {
            var instance = await Given(database, []);

            instance.SaveThePermissionStoreWithAKeyPending(AKey("Pending key"));

            Assert.That(
                instance.KeysAsStored(),
                Is.EqualTo(TheKeyThePermissionStoreSaved),
                $"On {database}, the pending key of another table was not saved by the permission store's save. The old repository saved the whole unit of work, so the create of a restricted key relied on one save writing both. Make Save save the scoped context, not only the permission rows.");
        }

        /// <summary>A key for two units is stored with exactly those two rows.</summary>
        [Test]
        public async Task A_key_for_two_units_is_stored_with_exactly_those_two_permission_rows([Values] Database database)
        {
            var instance = await Given(database, ThreeProfiles());

            await instance.AdaCreatesAKey("Team 3 and Portfolio 2", [.. ViewerOn(PermissionScopeType.Team, 3), .. PortfolioAdminOn(2)]);

            Assert.That(
                instance.KeysWithTheirRowsAsStored(),
                Is.EqualTo(TheKeyForTwoUnitsWithItsRows),
                $"On {database}, the stored key and its permission rows differ from the key created for Team 3 and Portfolio 2. A restricted key holds exactly the rows it was created with; a key with no rows answers with its owner's full access. Save the key and its rows in one transaction on one context.");
        }

        /// <summary>A refused permission save leaves no key and no row.</summary>
        [Test]
        public async Task A_key_whose_permission_rows_are_refused_leaves_neither_the_key_nor_any_row([Values] Database database)
        {
            var instance = await Given(database, ThreeProfiles());
            instance.RefuseThePermissionRowsOnce();

            var refusal = await instance.AdaCreatesAKeyAndTheCreateFails("Team 3 reader", ViewerOn(PermissionScopeType.Team, 3));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.TypeOf<InvalidOperationException>(), $"On {database}, creating a key whose permission rows were refused did not fail with the save's error. A failed create must say so; let the error leave the service.");
                Assert.That(
                    instance.KeysWithTheirRowsAsStored(),
                    Is.EqualTo(NothingStored),
                    $"On {database}, a key or a permission row was stored although the permission rows were refused. A key with no rows answers with its owner's full access. The store must save on the one context the service's transaction uses, so the refusal rolls the key back too.");
            }
        }

        /// <summary>The next key created in the same request scope after a refused save is stored with its own rows.</summary>
        [Test]
        public async Task The_next_key_created_in_the_same_request_after_a_refusal_is_stored_with_its_own_rows([Values] Database database)
        {
            var instance = await Given(database, ThreeProfiles());

            await instance.AdaCreatesAKeyAfterARefusedOneInTheSameRequest(refused: ("Team 3 reader", ViewerOn(PermissionScopeType.Team, 3)), next: ("Portfolio 2 reader", ViewerOn(PermissionScopeType.Portfolio, 2)));

            Assert.That(
                instance.KeysWithTheirRowsAsStored(),
                Is.EqualTo(TheKeyCreatedAfterTheRefusalWithItsOwnRows),
                $"On {database}, the keys stored after a refused create and a following create in the same request were not exactly the second key with its own row. The rolled-back key and rows must be forgotten, or the next save writes them again.");
        }

        private static List<ApiKeyScopeDto> ViewerOn(PermissionScopeType scope, int id) => [new ApiKeyScopeDto { Role = UserRole.Viewer, ScopeType = scope, ScopeId = id }];

        private static List<ApiKeyScopeDto> PortfolioAdminOn(int id) => [new ApiKeyScopeDto { Role = UserRole.PortfolioAdmin, ScopeType = PermissionScopeType.Portfolio, ScopeId = id }];

        private static UserProfile[] ThreeProfiles() =>
        [
            AProfile(Owner, "Ada"),
            AProfile("grace-subject", "Grace"),
            AProfile("linus-subject", "Linus"),
        ];

        private static UserProfile AProfile(string subject, string displayName) => new()
        {
            Subject = subject,
            SubjectClaimType = "sub",
            DisplayName = displayName,
            Email = $"{displayName.ToLowerInvariant()}@example.com",
            CreatedAt = Now,
            LastSeenAt = Now,
        };

        private static ApiKey AKey(string name) => new() { Name = name, KeyHash = "hash", Salt = "salt", CreatedAt = Now, OwnerSubject = Owner };

        private async Task<Instance> Given(Database database, UserProfile[] profiles)
        {
            if (!instances.TryGetValue(database, out var instance))
            {
                instance = await StartInstance(database);
                instances[database] = instance;
            }

            await instance.Reset(profiles);

            return instance;
        }

        private async Task<Instance> StartInstance(Database database)
        {
            var refusal = new PermissionRowsThatCannotBeSaved();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-access-tables-parity-{Guid.NewGuid():N}.db");
            ServiceProvider provider;

            if (database == Database.Sqlite)
            {
                provider = BuildProvider(refusal, options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite));
            }
            else
            {
                postgres ??= await SharedPostgresContainer.StartAsync();
                var connectionString = await postgres.ConnectionStringToANewCreatedDatabaseAsync();
                provider = BuildProvider(refusal, options => options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres");
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
                }));
            }

            using (var scope = provider.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.MigrateAsync();
            }

            return new Instance(provider, refusal, databaseFile);
        }

        private static ServiceProvider BuildProvider(PermissionRowsThatCannotBeSaved refusal, Action<DbContextOptionsBuilder> useDatabase)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            services.AddDbContext<LighthouseAppContext>(options =>
            {
                useDatabase(options);
                options.AddInterceptors(refusal);
            });
            services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
            services.AddSingleton(Mock.Of<IUnitReader>());
            services.AddAccess();

            return services.BuildServiceProvider();
        }

        private sealed class Instance(ServiceProvider provider, PermissionRowsThatCannotBeSaved refusal, string databaseFile) : IAsyncDisposable
        {
            public async Task Reset(UserProfile[] profiles)
            {
                refusal.Disarm();

                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                context.ApiKeyPermissions.RemoveRange(context.ApiKeyPermissions);
                context.ApiKeys.RemoveRange(context.ApiKeys);
                context.UserProfiles.RemoveRange(context.UserProfiles);
                await context.SaveChangesAsync();

                context.UserProfiles.AddRange(profiles);
                await context.SaveChangesAsync();
            }

            public void SaveThePermissionStoreWithAKeyPending(ApiKey pending)
            {
                using var scope = provider.CreateScope();
                var store = new Port(PortOf(scope, StoreContract, StoreAdapter));

                scope.ServiceProvider.GetRequiredService<IApiKeyRepository>().Add(pending);

                store.Do("Save");
            }

            public IReadOnlyList<string> KeysAsStored()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.ApiKeys.AsNoTracking().OrderBy(key => key.Id).Select(key => key.Name)];
            }

            public IReadOnlyList<string> KeysWithTheirRowsAsStored()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var rows = context.ApiKeyPermissions.AsNoTracking().ToList();
                var profileNames = context.UserProfiles.AsNoTracking().ToDictionary(profile => profile.Id, profile => profile.DisplayName);

                return [.. context.ApiKeys.AsNoTracking().OrderBy(key => key.Id).ToList().Select(key =>
                    $"{key.Name}|{(key.OwnerUserProfileId is { } ownerId ? profileNames[ownerId] : "unlinked")}|{string.Join(", ", rows.Where(row => row.ApiKeyId == key.Id).Select(row => $"{row.Role} on {row.ScopeType} {row.ScopeId}").Order())}")];
            }

            public void RefuseThePermissionRowsOnce() => refusal.OnTheNextSave();

            public async Task AdaCreatesAKey(string name, IReadOnlyList<ApiKeyScopeDto> scope)
            {
                using var request = provider.CreateScope();

                await ApiKeyManagementOf(request).CreateApiKeyAsync(name, string.Empty, "Ada", Owner, scope);
            }

            public async Task<Exception?> AdaCreatesAKeyAndTheCreateFails(string name, IReadOnlyList<ApiKeyScopeDto> scope)
            {
                using var request = provider.CreateScope();
                var keys = ApiKeyManagementOf(request);

                return await CaptureFailure(() => keys.CreateApiKeyAsync(name, string.Empty, "Ada", Owner, scope));
            }

            public async Task AdaCreatesAKeyAfterARefusedOneInTheSameRequest((string Name, IReadOnlyList<ApiKeyScopeDto> Scope) refused, (string Name, IReadOnlyList<ApiKeyScopeDto> Scope) next)
            {
                using var request = provider.CreateScope();
                var keys = ApiKeyManagementOf(request);
                refusal.OnTheNextSave();

                await CaptureFailure(() => keys.CreateApiKeyAsync(refused.Name, string.Empty, "Ada", Owner, refused.Scope));
                await keys.CreateApiKeyAsync(next.Name, string.Empty, "Ada", Owner, next.Scope);
            }

            public async ValueTask DisposeAsync()
            {
                await provider.DisposeAsync();
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }

            private static async Task<Exception?> CaptureFailure(Func<Task> create)
            {
                try
                {
                    await create();
                    return null;
                }
                catch (Exception failure)
                {
                    return failure;
                }
            }

            private static IApiKeyManagement ApiKeyManagementOf(IServiceScope request)
            {
                var readerContract = ContractOf(ReaderContract);
                var storeContract = ContractOf(StoreContract);

                Assert.That(
                    typeof(ApiKeyManagement).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType),
                    Has.Member(readerContract).And.Member(storeContract),
                    $"The API-key service does not take {ReaderContract} and {StoreContract}. It must read profiles and keep permission rows through the named ports and no longer through the generic repository, with the store on the one context of its transaction.");

                return request.ServiceProvider.GetRequiredService<IApiKeyManagement>();
            }

            private static Type ContractOf(string contractName)
            {
                var contract = typeof(ApiKeyManagement).Assembly.GetType(contractName);

                Assert.That(contract, Is.Not.Null, $"The port {contractName} does not exist yet. User profiles and API-key permissions must be read and written through named ports; create the contract in the Access application with only the members the callers use.");

                return contract!;
            }

            private static object PortOf(IServiceScope scope, string contractName, string adapterName)
            {
                var contract = ContractOf(contractName);
                var adapter = typeof(ApiKeyManagement).Assembly.GetType(adapterName);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(adapter, Is.Not.Null, $"The adapter {adapterName} does not exist yet. Create the plain adapter over the database context that implements the port.");
                    Assert.That(contract.IsAssignableFrom(adapter), Is.True, $"{adapterName} does not implement {contractName}.");
                }

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }
        }

        private sealed class Port(object target)
        {
            public void Do(string member, params object[] arguments)
            {
                if (Call(member, arguments) is Task task)
                {
                    task.GetAwaiter().GetResult();
                }
            }

            private object? Call(string member, params object[] arguments)
            {
                var method = target.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

                Assert.That(method, Is.Not.Null, $"The port {target.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the callers use.");

                return method!.Invoke(target, arguments);
            }
        }

        /// <summary>
        /// Stands for a database that refuses the permission rows, once, as a lost connection or a full disk would.
        /// </summary>
        private sealed class PermissionRowsThatCannotBeSaved : SaveChangesInterceptor
        {
            private bool armed;

            public void OnTheNextSave() => armed = true;

            public void Disarm() => armed = false;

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
