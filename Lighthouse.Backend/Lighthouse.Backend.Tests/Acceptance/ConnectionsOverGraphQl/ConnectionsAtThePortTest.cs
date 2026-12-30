using System.Collections.Concurrent;
using System.Data.Common;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// Stored connections with their sign-in and the units on them, asked over GraphQL and over REST with no web host. Alex is
    /// System Admin; Ines reads or changes only the units a scenario gives her.
    /// </summary>
    public abstract class ConnectionsAtThePortTest : GraphQlAtThePortTest
    {
        /// <summary>A stored text that starts like this can no longer be read.</summary>
        protected const string Unreadable = "locked-with-a-lost-key-";

        protected const int NotStored = 999;

        private const string WhatIsAsked =
            "id name tracker version highestPlace signIn { method needsReconnect grantedRights needsConsent } options { key value isOptional secretState } usedBy { leafUnits upperUnits }";

        private readonly EveryLineKept log = new();

        private readonly CommandsSent commands = new();

        protected IReadOnlyCollection<string> EverythingLogged => log.Lines;

        // --- Given ---

        protected async Task GivenConnectionsCanBeAsked()
        {
            await GivenAccessRulesAreOn(services =>
            {
                services.AddTrackerIntegration(new ConfigurationBuilder().Build());
                services.AddOrganisationSetup();
                services.AddSingleton<ICryptoService, SomeSecretsCannotBeRead>();
                KeepEveryLineLogged(services);
                services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(commands));
            });
        }

        /// <summary>Starts an empty log that keeps the lines of every level, also those an installation shows only when it is asked to.</summary>
        protected void KeepEveryLineLogged(IServiceCollection services)
        {
            log.Lines.Clear();
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace));
            services.AddSingleton<ILoggerProvider>(log);
        }

        protected Task GivenConnections(params WorkTrackingSystemConnection[] connections)
            => Seed(context => context.AddRange(connections));

        protected static WorkTrackingSystemConnection AConnection(int id, string name, WorkTrackingSystems tracker, string signInMethod, params WorkTrackingSystemConnectionOption[] options)
        {
            var connection = new WorkTrackingSystemConnection { Id = id, Name = name, WorkTrackingSystem = tracker, AuthenticationMethodKey = signInMethod };
            connection.Options.AddRange(options);
            return connection;
        }

        protected static WorkTrackingSystemConnectionOption Plain(string key, string value, bool optional = false)
            => new() { Key = key, Value = value, IsOptional = optional };

        protected static WorkTrackingSystemConnectionOption Secret(string key, string stored)
            => new() { Key = key, Value = stored, IsSecret = true };

        protected Task GivenASignIn(int connection, OAuthCredentialStatus status, WorkItemRights granted, string token)
            => Seed(context => context.Add(new OAuthCredential
            {
                WorkTrackingSystemConnectionId = connection,
                AccessToken = $"{token}-access",
                RefreshToken = $"{token}-refresh",
                Status = status,
                GrantedRights = granted,
            }));

        protected async Task<UnitId> GivenAUnitOn(int connection, int level, int number)
        {
            var unit = new UnitId(LevelId.FromNumber(level), number);
            await Seed(context =>
            {
                Unit stored = unit.Level.IsUpper ? new Portfolio() : new Team();
                stored.Id = number;
                stored.Name = $"Checkout {level}-{number}";
                stored.WorkTrackingSystemConnectionId = connection;
                context.Add(stored);
            });

            return unit;
        }

        // --- When ---

        protected Task<string> WhenTheListIsAsked(ClaimsPrincipal who)
            => WhenAsked(who, $"query Connections {{ connections {{ {WhatIsAsked} }} }}");

        protected Task<string> WhenOneIsAsked(ClaimsPrincipal who, int id)
            => WhenAsked(who, $"query Connection($id: Int!) {{ connection(id: $id) {{ {WhatIsAsked} }} }}", Named(id));

        protected Task<string> WhenOneIsDeleted(ClaimsPrincipal who, int id)
            => WhenAsked(who, "mutation DeleteConnection($id: Int!) { deleteConnection(id: $id) { refusal { reason message } } }", Named(id));

        protected async Task<(string Answer, int Commands)> WhenTheListIsAskedAndCommandsAreCounted()
        {
            commands.Count = 0;
            var answer = await WhenTheListIsAsked(Alex);
            return (answer, commands.Count);
        }

        // --- Reading the answer ---

        /// <summary>One line per connection in the order of the answer, or the answer itself when it holds no connection.</summary>
        protected static string[] ConnectionsIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["connections"] is JsonArray listed ? [.. listed.Select(one => LineOf(one!))] : [answer];

        protected static string TheConnectionIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["connection"] is JsonObject one ? LineOf(one) : answer;

        protected static string[] VersionsIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["connections"] is JsonArray listed ? [.. listed.Select(one => one!["version"]!.GetValue<string>())] : [answer];

        /// <summary>The codes a request was refused with, or what the server said where it gave no code.</summary>
        protected static string RefusalIn(string answer)
            => JsonNode.Parse(answer)?["errors"] is JsonArray errors
                ? string.Join(", ", errors.Select(error => error?["extensions"]?["code"]?.GetValue<string>() ?? error?["message"]?.GetValue<string>()))
                : $"answered {answer}";

        /// <summary>The same lines and versions from the REST list.</summary>
        protected (string[] Connections, string[] Versions) WhatRestLists()
        {
            using var scope = TheHarness.NewScope();
            var answer = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionsController>(scope.ServiceProvider).GetWorkTrackingSystemConnections();
            var listed = ((IEnumerable<WorkTrackingSystemConnectionDto>)((OkObjectResult)answer.Result!).Value!).ToList();
            return ([.. listed.Select(LineOf)], [.. listed.Select(one => $"{one.ConcurrencyToken}")]);
        }

        protected int[] ConnectionsStored()
            => Stored(context => context.Set<WorkTrackingSystemConnection>().OrderBy(one => one.Id).Select(one => one.Id).ToArray());

        protected int ConnectionStoredOn(UnitId unit)
            => Stored(context => context.Set<Unit>().AsNoTracking().AsEnumerable().Single(one => LevelId.Of(one) == unit.Level && one.Id == unit.Number).WorkTrackingSystemConnectionId);

        // --- Behind the steps ---

        private static string LineOf(JsonNode one)
        {
            var signIn = one["signIn"]!;
            var usedBy = one["usedBy"]!;
            return Line(
                $"{one["id"]!.GetValue<int>()} {one["name"]!.GetValue<string>()}",
                one["tracker"]!.GetValue<string>(),
                one["highestPlace"]?.GetValue<int>(),
                SignInLine(signIn["method"]!.GetValue<string>(), signIn["needsReconnect"]!.GetValue<bool>(), signIn["grantedRights"]?.GetValue<string>(), signIn["needsConsent"]!.GetValue<bool>()),
                one["options"]!.AsArray().Select(option => OptionLine(
                    option!["key"]!.GetValue<string>(),
                    option["value"]?.GetValue<string>(),
                    option["secretState"]?.GetValue<string>(),
                    option["isOptional"]!.GetValue<bool>())),
                $"{usedBy["leafUnits"]!.GetValue<int>()}+{usedBy["upperUnits"]!.GetValue<int>()}");
        }

        private static string LineOf(WorkTrackingSystemConnectionDto one)
            => Line(
                $"{one.Id} {one.Name}",
                $"{one.WorkTrackingSystem}",
                one.HighestFillablePlace,
                SignInLine(one.AuthenticationMethodKey, one.RequiresReconnect == true, one.GrantedRights?.ToString(), one.NeedsWriteConsent),
                one.Options.Select(option => OptionLine(option.Key, option.Value, option.SecretState?.ToString(), option.IsOptional)),
                $"{one.UsedBy!.Teams}+{one.UsedBy.Portfolios}");

        private static string Line(string who, string tracker, int? highestPlace, string signIn, IEnumerable<string> options, string usedBy)
            => $"{who} ({OneWord(tracker)}, up to {(highestPlace is null ? "any" : $"{highestPlace}")}) by {signIn} [{string.Join(", ", options.Order(StringComparer.Ordinal))}] used by {usedBy}";

        private static string SignInLine(string method, bool needsReconnect, string? rights, bool needsConsent)
            => $"{method}{(needsReconnect ? ", reconnect" : "")}{(rights is null ? "" : $", may {OneWord(rights)}")}{(needsConsent ? ", asks to write" : "")}";

        private static string OptionLine(string key, string? value, string? secretState, bool optional)
        {
            var state = secretState is null ? "" : $"<{(OneWord(secretState) == "unreadable" ? "unreadable" : "stored")}>";
            return $"{key}{(optional ? "?" : "")}={value}{state}";
        }

        // REST and GraphQL spell the members of an enum differently.
        private static string OneWord(string member) => member.Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();

        private static Dictionary<string, object?> Named(int id) => new() { ["id"] = id };

        private T Stored<T>(Func<LighthouseAppContext, T> read)
        {
            using var scope = TheHarness.NewScope();
            return read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private sealed class SomeSecretsCannotBeRead : FakeCryptoService, ICryptoService
        {
            SecretReadResult ICryptoService.Read(string storedValue)
                => storedValue.StartsWith(Unreadable, StringComparison.Ordinal)
                    ? new SecretReadResult(SecretState.Unreadable, null, null)
                    : new SecretReadResult(SecretState.Envelope, storedValue, "the-key-in-use");
        }

        private sealed class EveryLineKept : ILoggerProvider, ILogger
        {
            public ConcurrentQueue<string> Lines { get; } = [];

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => Lines.Enqueue($"{formatter(state, exception)} {exception}");

            public void Dispose()
            {
                // Nothing is held: the lines end with the scenario.
            }
        }

        private sealed class CommandsSent : DbCommandInterceptor
        {
            private int count;

            public int Count
            {
                get => Volatile.Read(ref count);
                set => Volatile.Write(ref count, value);
            }

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                Interlocked.Increment(ref count);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref count);
                return ValueTask.FromResult(result);
            }
        }
    }
}
