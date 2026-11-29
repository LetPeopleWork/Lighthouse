using System.Collections;
using System.Data.Common;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// OAuth credentials are read through a credential reader and written through a credential store. On SQLite
    /// and on Postgres alike, the reader must give the credentials the table holds keyed by their connection,
    /// find the credential of one connection and nothing for a connection without one, and send that
    /// connection condition to the database; the store must write back the token strings exactly as they were
    /// stored, give an added credential its tokens protected once, and save every pending change of the scope.
    /// The unique index on the connection id of the credentials is in the model, so one connection holds at
    /// most one credential and a lookup by connection finds at most one row.
    /// </summary>
    [TestFixture]
    public class OAuthCredentialReadsParityOnBothProvidersTests : IntegrationFixture
    {
        private const string ReaderContract = "Lighthouse.Backend.Modules.TrackerIntegration.Contracts.IOAuthCredentialReader";

        private const string StoreContract = "Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth.IOAuthCredentialStore";

        private const string ReaderAdapter = "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence.OAuthCredentialReader";

        private const string StoreAdapter = "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence.OAuthCredentialStore";

        private const string NothingFound = "nothing";

        private const string SealedPrefix = "sealed:";

        private static readonly string[] ConnectionNames = ["Jira Cloud", "Azure DevOps", "Linear", "Second Jira"];

        private SharedPostgresContainer? postgres;

        public enum Database
        {
            Sqlite,
            Postgres,
        }

        [OneTimeTearDown]
        public async Task StopPostgres()
        {
            if (postgres is not null)
            {
                await postgres.DisposeAsync();
            }
        }

        [Test]
        public async Task Reading_every_credential_by_connection_gives_the_credentials_the_table_holds([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            var read = instance.CredentialsByConnectionAsReadByTheReader();

            Assert.That(read, Is.EqualTo(instance.Seeded.Select(Describe).Order(StringComparer.Ordinal)), $"On {database}, the credential reader did not give the three stored credentials keyed by their connection. A connection list would then show the wrong sign-in state. Return every credential of the table under its connection id.");
        }

        [Test]
        public async Task A_lookup_for_a_connection_gives_the_credential_of_that_connection([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            var found = instance.DescribeWhatTheReaderFinds(instance.PresentConnectionId);

            Assert.That(found, Is.EqualTo(Describe(instance.SeededFor(instance.PresentConnectionId))), $"On {database}, the credential reader found another credential than the one of connection {instance.PresentConnectionId}. Return the single credential of that connection, tracked as the old repository returned it.");
        }

        [Test]
        public async Task A_lookup_for_a_connection_nobody_signed_in_gives_nothing([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            var found = instance.DescribeWhatTheReaderFinds(instance.AbsentConnectionId);

            Assert.That(found, Is.EqualTo(NothingFound), $"On {database}, the credential reader answered a credential for connection {instance.AbsentConnectionId}, which no one signed in to. A service would treat an invented sign-in as real. Return null for a connection without a credential.");
        }

        [Test]
        public async Task A_lookup_for_a_connection_sends_its_connection_condition_to_the_database([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            instance.DescribeWhatTheReaderFinds(instance.PresentConnectionId);

            Assert.That(
                instance.StatementsSent,
                Has.Some.Matches<string>(IsAConnectionFilter),
                $"On {database}, no statement of the credential lookup carried a WHERE on the WorkTrackingSystemConnectionId column compared with the connection id, so the lookup read the whole table and filtered it in memory. Every lookup that filters must send its condition to the database. Statements sent: {string.Join(" || ", instance.StatementsSent)}");
        }

        [Test]
        public async Task Saving_a_changed_credential_keeps_its_stored_token_strings_byte_for_byte([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            instance.MarkRefreshFailedAndSave(instance.PresentConnectionId);

            var expected = instance.Seeded.Select(credential => credential.ConnectionId == instance.PresentConnectionId ? credential with { Status = OAuthCredentialStatus.RefreshFailed } : credential).Select(Describe).Order(StringComparer.Ordinal);
            Assert.That(instance.CredentialsAsHeldNow(), Is.EqualTo(expected), $"On {database}, saving a changed credential through the store did not leave the stored token strings as they were, or changed another credential. A token protected a second time can never be read again. Update writes the same strings back and only the changed fields differ.");
        }

        [Test]
        public async Task An_added_credential_is_read_back_by_the_reader_in_the_next_scope_with_its_tokens_protected_once([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            instance.AddAndSaveACredentialForTheUnconnectedConnection();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(instance.NewCredentialAsHeldNow(), Does.Contain($"=>{SealedPrefix}new-access:{SealedPrefix}new-refresh:"), $"On {database}, the added credential was not stored with its tokens protected exactly once. Add then Save must write the tokens as the database context protects them.");
                Assert.That(instance.NewCredentialAsReadInTheNextScope(), Is.EqualTo(instance.NewCredentialAsHeldNow()), $"On {database}, a second reader did not find the added credential with the token strings the table holds. Add then Save must write the row, and the reader must give it back unchanged.");
            }
        }

        [Test]
        public async Task Saving_through_the_credential_store_also_saves_a_pending_change_of_another_table([Values] Database database)
        {
            await using var instance = await GivenThreeSignedInConnections(database);

            var nameHeldNow = instance.RenameAConnectionThenSaveThroughTheStore(instance.PresentConnectionId, "Renamed by a pending change");

            Assert.That(nameHeldNow, Is.EqualTo("Renamed by a pending change"), $"On {database}, the credential store's save left a pending change of the connection table unsaved. Save must be the save of the whole scope, as the generic repository's save was, so one request still persists every pending change.");
        }

        private static bool IsAConnectionFilter(string? statement)
            => Regex.IsMatch(statement ?? string.Empty, "WHERE[\\s\\S]*\"WorkTrackingSystemConnectionId\"\\s*=", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

        private static string Describe(SeededCredential credential)
            => $"{credential.ConnectionId}=>{credential.AccessToken}:{credential.RefreshToken}:{credential.ExpiresAt.UtcDateTime:O}:{credential.Status}:{credential.GrantedRights}";

        private async Task<Instance> GivenThreeSignedInConnections(Database database)
        {
            var statements = new StatementsSent();
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-oauth-credentials-parity-{Guid.NewGuid():N}.db");
            ServiceProvider provider;

            if (database == Database.Sqlite)
            {
                provider = BuildProvider(statements, options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite));
            }
            else
            {
                postgres ??= await SharedPostgresContainer.StartAsync();
                var connectionString = await postgres.ConnectionStringToANewCreatedDatabaseAsync();
                provider = BuildProvider(statements, options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));
            }

            var seeded = new List<SeededCredential>();
            int unconnectedConnectionId;

            using (var scope = provider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                await context.Database.MigrateAsync();
                context.OAuthCredentials.RemoveRange(context.OAuthCredentials);

                var connections = ConnectionNames
                    .Select(name => new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.Jira })
                    .ToList();
                context.Set<WorkTrackingSystemConnection>().AddRange(connections);
                await context.SaveChangesAsync();

                unconnectedConnectionId = connections[3].Id;
                var expiry = new DateTimeOffset(2027, 3, 1, 8, 30, 0, TimeSpan.Zero);
                seeded.Add(new SeededCredential(connections[0].Id, $"{SealedPrefix}access-one", $"{SealedPrefix}refresh-one", expiry, OAuthCredentialStatus.Valid, null));
                seeded.Add(new SeededCredential(connections[1].Id, $"{SealedPrefix}access-two", $"{SealedPrefix}refresh-two", expiry.AddDays(1), OAuthCredentialStatus.Disconnected, WorkItemRights.ReadAndWrite));
                seeded.Add(new SeededCredential(connections[2].Id, $"{SealedPrefix}access-three", $"{SealedPrefix}refresh-three", expiry.AddDays(2), OAuthCredentialStatus.RefreshFailed, WorkItemRights.Read));

                context.OAuthCredentials.AddRange(seeded.Select(credential => new OAuthCredential
                {
                    WorkTrackingSystemConnectionId = credential.ConnectionId,
                    AccessToken = credential.AccessToken,
                    RefreshToken = credential.RefreshToken,
                    ExpiresAt = credential.ExpiresAt,
                    Status = credential.Status,
                    UpdatedAt = expiry,
                    GrantedRights = credential.GrantedRights,
                }));
                await context.SaveChangesAsync();
            }

            statements.Clear();

            return new Instance(provider, statements, databaseFile, seeded, unconnectedConnectionId);
        }

        private static ServiceProvider BuildProvider(StatementsSent statements, Action<DbContextOptionsBuilder> useDatabase)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, SealingCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
            {
                useDatabase(options);
                options.AddInterceptors(statements);
            });

            return services.BuildServiceProvider();
        }

        private sealed record SeededCredential(int ConnectionId, string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, OAuthCredentialStatus Status, WorkItemRights? GrantedRights);

        private sealed class SealingCryptoService : ICryptoService
        {
            public string Encrypt(string plainText) => SealedPrefix + plainText;

            public string Encrypt(string plainText, EncryptionKey key) => SealedPrefix + plainText;

            public string Decrypt(string cipherText) => cipherText.StartsWith(SealedPrefix, StringComparison.Ordinal) ? cipherText[SealedPrefix.Length..] : cipherText;

            public SecretReadResult Read(string storedValue)
                => storedValue.StartsWith(SealedPrefix, StringComparison.Ordinal)
                    ? new SecretReadResult(SecretState.Envelope, Decrypt(storedValue), null)
                    : new SecretReadResult(SecretState.LegacyPlaintext, storedValue, null);
        }

        private sealed class Instance : IAsyncDisposable
        {
            private readonly ServiceProvider provider;
            private readonly StatementsSent statements;
            private readonly string databaseFile;

            public Instance(ServiceProvider provider, StatementsSent statements, string databaseFile, IReadOnlyList<SeededCredential> seeded, int unconnectedConnectionId)
            {
                this.provider = provider;
                this.statements = statements;
                this.databaseFile = databaseFile;
                Seeded = seeded;
                UnconnectedConnectionId = unconnectedConnectionId;
                PresentConnectionId = seeded[1].ConnectionId;
                AbsentConnectionId = unconnectedConnectionId;
            }

            public IReadOnlyList<SeededCredential> Seeded { get; }

            public int PresentConnectionId { get; }

            public int AbsentConnectionId { get; }

            public int UnconnectedConnectionId { get; }

            public IReadOnlyList<string> StatementsSent => statements.Texts;

            public SeededCredential SeededFor(int connectionId) => Seeded.Single(credential => credential.ConnectionId == connectionId);

            public IReadOnlyList<string> CredentialsByConnectionAsReadByTheReader()
            {
                using var scope = provider.CreateScope();
                var pairs = (IEnumerable)Port.Call(ReaderPort(scope), "AllByConnection")!;

                return [.. pairs.Cast<object>().Select(pair => DescribeEntity(pair.GetType().GetProperty("Value")!.GetValue(pair))).Order(StringComparer.Ordinal)];
            }

            public string DescribeWhatTheReaderFinds(int connectionId)
            {
                using var scope = provider.CreateScope();

                return DescribeEntity(Port.Call(ReaderPort(scope), "FindForConnection", connectionId));
            }

            public void MarkRefreshFailedAndSave(int connectionId)
            {
                using var scope = provider.CreateScope();
                var store = StorePort(scope);
                var credential = (OAuthCredential)Port.Call(store, "FindForConnection", connectionId)!;

                credential.Status = OAuthCredentialStatus.RefreshFailed;
                Port.Call(store, "Update", credential);
                Port.Call(store, "Save");
            }

            public void AddAndSaveACredentialForTheUnconnectedConnection()
            {
                using var scope = provider.CreateScope();
                var store = StorePort(scope);

                Port.Call(store, "Add", new OAuthCredential
                {
                    WorkTrackingSystemConnectionId = UnconnectedConnectionId,
                    AccessToken = "new-access",
                    RefreshToken = "new-refresh",
                    ExpiresAt = new DateTimeOffset(2027, 6, 1, 8, 0, 0, TimeSpan.Zero),
                    Status = OAuthCredentialStatus.Valid,
                    UpdatedAt = new DateTimeOffset(2027, 5, 1, 8, 0, 0, TimeSpan.Zero),
                });
                Port.Call(store, "Save");
            }

            public string NewCredentialAsReadInTheNextScope()
            {
                using var scope = provider.CreateScope();

                return DescribeEntity(Port.Call(ReaderPort(scope), "FindForConnection", UnconnectedConnectionId));
            }

            public string NewCredentialAsHeldNow()
                => CredentialsAsHeldNow().Single(row => row.StartsWith($"{UnconnectedConnectionId}=>", StringComparison.Ordinal));

            public IReadOnlyList<string> CredentialsAsHeldNow()
            {
                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                return [.. context.OAuthCredentials.AsNoTracking().ToList().Select(DescribeEntity).Order(StringComparer.Ordinal)];
            }

            public string RenameAConnectionThenSaveThroughTheStore(int connectionId, string name)
            {
                using (var scope = provider.CreateScope())
                {
                    var store = StorePort(scope);
                    var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

                    context.Set<WorkTrackingSystemConnection>().Single(connection => connection.Id == connectionId).Name = name;
                    Port.Call(store, "Save");
                }

                using var check = provider.CreateScope();

                return check.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<WorkTrackingSystemConnection>().AsNoTracking().Single(connection => connection.Id == connectionId).Name;
            }

            public async ValueTask DisposeAsync()
            {
                await provider.DisposeAsync();
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }

            private static string DescribeEntity(object? row)
                => row is OAuthCredential credential
                    ? $"{credential.WorkTrackingSystemConnectionId}=>{credential.AccessToken}:{credential.RefreshToken}:{credential.ExpiresAt.UtcDateTime:O}:{credential.Status}:{credential.GrantedRights}"
                    : NothingFound;

            private static object ReaderPort(IServiceScope scope) => Port.Create(scope, ReaderContract, ReaderAdapter);

            private static object StorePort(IServiceScope scope) => Port.Create(scope, StoreContract, StoreAdapter);
        }

        private static class Port
        {
            public static object Create(IServiceScope scope, string contractName, string adapterName)
            {
                var production = typeof(Team).Assembly;
                var contract = production.GetType(contractName);
                var adapter = production.GetType(adapterName);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(contract, Is.Not.Null, $"The port {contractName} does not exist yet. OAuth credentials must be read and written through named ports; create the contract with the members the callers use.");
                    Assert.That(adapter, Is.Not.Null, $"The adapter {adapterName} does not exist yet. Create the plain adapter over the database context that implements the port.");
                }

                Assert.That(contract!.IsAssignableFrom(adapter), Is.True, $"{adapterName} does not implement {contractName}.");

                return ActivatorUtilities.CreateInstance(scope.ServiceProvider, adapter!);
            }

            public static object? Call(object target, string member, params object[] arguments)
            {
                var method = target.GetType().GetMethod(member, BindingFlags.Public | BindingFlags.Instance, arguments.Select(argument => argument.GetType()).ToArray());

                Assert.That(method, Is.Not.Null, $"The port {target.GetType().Name} has no public member {member} taking {arguments.Length} argument(s). Give the named port the members the callers use.");

                var result = method!.Invoke(target, arguments);

                if (result is not Task task)
                {
                    return result;
                }

                task.GetAwaiter().GetResult();

                return task.GetType().IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
            }
        }

        private sealed class StatementsSent : DbCommandInterceptor
        {
            private readonly List<string> texts = [];

            public IReadOnlyList<string> Texts => texts;

            public void Clear() => texts.Clear();

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                texts.Add(command.CommandText);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                texts.Add(command.CommandText);
                return ValueTask.FromResult(result);
            }
        }
    }
}
