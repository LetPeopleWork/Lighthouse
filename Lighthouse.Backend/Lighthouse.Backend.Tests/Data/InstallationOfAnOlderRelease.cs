using System.Globalization;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A filled installation as release 26.7.11.4 left it, upgraded to release 26.11.28.7, given the data that only
    /// that release can hold, and upgraded to the newest version. It keeps what was stored before and after each upgrade,
    /// so the checks in <see cref="ChecksAfterTheUpgrade"/> only read.
    ///
    /// Everything is written with plain SQL in the schema of the older release, never through today's model, which would
    /// write what today's code expects instead of what an older release has left behind.
    ///
    /// When you add a migration that changes, moves or drops stored data: add rows here that it touches (to
    /// <see cref="FillAsReleaseOfNovember"/>, unless the older schema has to hold them), add a line to
    /// <see cref="ChangedOnPurpose"/> for each stored column it changes, and a check for what it fills in.
    /// </summary>
    internal sealed class InstallationOfAnOlderRelease : IAsyncDisposable
    {
        public const string Leaf = "Teams";

        public const string Upper = "Portfolios";

        public const string Units = "Units";

        public const string November = "release 26.11.28.7";

        public const string Newest = "the newest version";

        // The last migration each release shipped. The time stamp in front of the name differs per database.
        private const string LastMigrationOfJuly = "_AddIsPredefinedToAdditionalFieldDefinition";

        private const string LastMigrationOfNovember = "_AddWithinSleSnapshots";

        private const int OurJira = 1;

        private const int TheirJira = 2;

        private const int FieldOfOurJira = 1;

        private const int FieldOfTheirJira = 2;

        private const int FieldThatWasDeleted = 99;

        private const int DeletedLeafUnit = 9;

        private const int RowRecordedTwiceOnOneDay = 4;

        /// <summary>
        /// Every stored value a migration changes or drops on purpose: the upgrade it happens in, the tables, the column (or
        /// none, when whole rows go), and the reason. Everything else has to be the same after the upgrade.
        /// </summary>
        public static readonly IReadOnlyList<IntendedChange> ChangedOnPurpose =
        [
            new(November, [Leaf, Upper], "BlockedStates", "became conditions of the blocked rules"),
            new(November, [Leaf, Upper], "BlockedTags", "became conditions of the blocked rules"),
            new(November, [Leaf, Upper], "BlockedRuleSetJson", "conditions without a value were removed"),
            new(November, [Leaf], "ForecastFilterRuleSetJson", "conditions without a value were removed"),
            new(November, [Leaf, Upper], "ParentOverrideAdditionalFieldDefinitionId", "a field the unit's own connection does not have was cleared"),
            new(November, [Leaf, Upper], "EstimationAdditionalFieldDefinitionId", "a field the unit's own connection does not have was cleared"),
            new(November, [Leaf, Upper], "EstimationUnit", "cleared together with the estimation field"),
            new(November, [Leaf, Upper], "UseNonNumericEstimation", "cleared together with the estimation field"),
            new(November, [Leaf, Upper], "EstimationCategoryValues", "cleared together with the estimation field"),
            new(November, [Upper], "SizeEstimateAdditionalFieldDefinitionId", "a field the unit's own connection does not have was cleared"),
            new(November, [Upper], "FeatureOwnerAdditionalFieldDefinitionId", "a field the unit's own connection does not have was cleared"),
            new(November, ["PortfolioTeam"], null, "the link between the levels is read from the work on the Features"),
            new(November, ["DeliveryMetricSnapshots"], "ForecastHowMany", "no release ever showed it"),
            new(Newest, [Leaf], "FeatureWIP", "is at least 1"),
            new(Newest, [Leaf], "AutomaticallyAdjustFeatureWIP", "Feature WIP no longer adjusts itself"),
            new(Newest, [Leaf, Upper], "FetchFingerprint", "moved to a table of its own"),
            new(Newest, [Leaf], "RefinementSettings", "moved to a table of its own"),
            new(Newest, ["DeliveryFeature"], null, "a Feature left the active Deliveries of the units that lost it"),
        ];

        private static readonly DateTime July = new(2026, 7, 10, 8, 30, 0, DateTimeKind.Utc);

        private static readonly DateTime LateNovember = new(2026, 11, 27, 16, 45, 0, DateTimeKind.Utc);

        private readonly ServiceProvider services;

        private readonly StoredSchema schema;

        private InstallationOfAnOlderRelease(Action<DbContextOptionsBuilder> useTheDatabase)
        {
            var collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddSingleton<ICryptoService, FakeCryptoService>();
            collection.AddDbContext<LighthouseAppContext>(useTheDatabase);
            services = collection.BuildServiceProvider();
            schema = new StoredSchema(services);
        }

        /// <summary>The two upgrades in the order they ran, each with everything stored before and after it.</summary>
        public IReadOnlyList<Upgrade> Upgrades { get; private set; } = [];

        /// <summary>What is stored after the last upgrade.</summary>
        public StoredData Now => Upgrades[^1].After;

        /// <summary>The start that met two snapshots of one Delivery on one day.</summary>
        public RefusedStart RefusedStart { get; private set; } = null!;

        public static Task<InstallationOfAnOlderRelease> UpgradedOnSqlite(string databaseFile)
            => Upgraded(options => options
                .UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite)
                .AddInterceptors(NoWaitingForTheDisk.Instance));

        public static Task<InstallationOfAnOlderRelease> UpgradedOnPostgres(string connectionString)
            => Upgraded(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));

        public ValueTask DisposeAsync() => services.DisposeAsync();

        /// <summary>Reads every table through today's model and returns the tables it cannot read, each with the reason.</summary>
        public async Task<IReadOnlyList<string>> TablesTodaysLighthouseCannotRead()
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unreadable = new List<string>();
            foreach (var entity in context.Model.GetEntityTypes().Where(type => type.BaseType is null && !type.IsOwned()))
            {
                try
                {
                    await foreach (var _ in RowsOf(context, entity.Name, entity.ClrType, entity.HasSharedClrType).AsAsyncEnumerable())
                    {
                        // Reading the row is the check.
                    }
                }
                catch (Exception exception)
                {
                    unreadable.Add($"{entity.GetTableName()}: {exception.GetBaseException().Message}");
                }
            }

            return unreadable;
        }

        private static IQueryable<object> RowsOf(LighthouseAppContext context, string name, Type type, bool isShared)
        {
            if (isShared)
            {
                return context.Set<Dictionary<string, object>>(name).AsNoTracking();
            }

            var set = typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!.MakeGenericMethod(type).Invoke(context, null);
            return ((IQueryable<object>)set!).AsNoTracking();
        }

        private static async Task<InstallationOfAnOlderRelease> Upgraded(Action<DbContextOptionsBuilder> useTheDatabase)
        {
            var installation = new InstallationOfAnOlderRelease(useTheDatabase);
            try
            {
                await installation.MigrateTo(LastMigrationOfJuly);
                await installation.FillAsReleaseOfJuly();
                await installation.StartWithTwoSnapshotsOfOneDeliveryOnOneDay();

                var beforeNovember = await installation.ReadEverything();
                await installation.MigrateTo(LastMigrationOfNovember);
                var afterNovember = await installation.ReadEverything();

                await installation.FillAsReleaseOfNovember();
                var beforeTheNewest = await installation.ReadEverything();
                installation.Start();
                var afterTheNewest = await installation.ReadEverything();

                installation.Upgrades = [new(November, beforeNovember, afterNovember), new(Newest, beforeTheNewest, afterTheNewest)];
                return installation;
            }
            catch
            {
                await installation.DisposeAsync();
                throw;
            }
        }

        private async Task MigrateTo(string endOfItsName)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var stop = context.Database.GetMigrations().Single(migration => migration.EndsWith(endOfItsName, StringComparison.Ordinal));
            await context.GetService<IMigrator>().MigrateAsync(stop);
        }

        private void Start()
        {
            using var scope = services.CreateScope();
            DatabaseConfigurator.ApplyMigrations(scope.ServiceProvider);
        }

        private async Task StartWithTwoSnapshotsOfOneDeliveryOnOneDay()
        {
            await schema.Insert("DeliveryMetricSnapshots", ADeliverySnapshot(RowRecordedTwiceOnOneDay, new DateTime(2026, 7, 3, 18, 0, 0, DateTimeKind.Utc), done: 5));
            var before = await ReadEverything();

            string? refusal = null;
            try
            {
                Start();
            }
            catch (Exception exception)
            {
                refusal = exception.Message;
            }

            RefusedStart = new RefusedStart(refusal, before, await ReadEverything());

            await schema.Execute($"""DELETE FROM "DeliveryMetricSnapshots" WHERE "Id" = {RowRecordedTwiceOnOneDay}""");
        }

        private async Task<StoredData> ReadEverything()
        {
            var tables = new Dictionary<string, StoredTable>(StringComparer.Ordinal);
            foreach (var table in await schema.Tables())
            {
                var columns = (await schema.ColumnsOf(table)).Select(column => column.Name).ToList();
                var rows = (await schema.Rows(table, columns)).Select(row => new StoredRow(row.ToDictionary(value => value.Key, value => AsText(value.Value)))).ToList();
                tables[table] = new StoredTable(await schema.PrimaryKeyOf(table), columns, rows, await schema.ForeignKeysOf(table));
            }

            return new StoredData(tables);
        }

        // One form for both databases, where one stores a list as JSON text and yes or no as a number.
        private static string? AsText(object? value) => value switch
        {
            null => null,
            bool yes => yes ? "1" : "0",
            Guid guid => guid.ToString().ToUpperInvariant(),
            DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime moment => moment.ToString("yyyy-MM-dd HH:mm:ss.FFFFFF", CultureInfo.InvariantCulture),
            byte[] bytes => Convert.ToHexString(bytes),
            Array list => JsonSerializer.Serialize(list, list.GetType()),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };

        // --- What release 26.7.11.4 left behind ---

        private async Task FillAsReleaseOfJuly()
        {
            await FillTheConnections();
            await FillTheUnits();
            await FillTheItems();
            await FillTheDeliveries();
            await FillTheAccessRules();
            await FillTheHistory();
            await FillTheSettings();
            await ForgetTheDeletedUnit();
        }

        private async Task FillTheConnections()
        {
            await schema.Insert("WorkTrackingSystemConnections", new() { ["Id"] = OurJira, ["Name"] = "Jira Cloud", ["WorkTrackingSystem"] = 1, ["AuthenticationMethodKey"] = "jira.cloud", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("WorkTrackingSystemConnections", new() { ["Id"] = TheirJira, ["Name"] = "Jira of the parent company", ["WorkTrackingSystem"] = 1, ["AuthenticationMethodKey"] = "jira.cloud", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("WorkTrackingSystemConnectionOption", new() { ["Id"] = 1, ["Key"] = "Jira Url", ["Value"] = "https://jira.example.com", ["WorkTrackingSystemConnectionId"] = OurJira });
            await schema.Insert("AdditionalFieldDefinition", new() { ["Id"] = FieldOfOurJira, ["DisplayName"] = "Size", ["Reference"] = "customfield_10500", ["WorkTrackingSystemConnectionId"] = OurJira });
            await schema.Insert("AdditionalFieldDefinition", new() { ["Id"] = FieldOfTheirJira, ["DisplayName"] = "Budget", ["Reference"] = "customfield_20500", ["WorkTrackingSystemConnectionId"] = TheirJira });
            await schema.Insert("WriteBackMappingDefinition", new() { ["Id"] = 1, ["AdditionalFieldDefinitionId"] = FieldOfOurJira, ["DateFormat"] = "yyyy-MM-dd", ["WorkTrackingSystemConnectionId"] = OurJira });
            await schema.Insert("OAuthCredentials", new() { ["Id"] = 1, ["WorkTrackingSystemConnectionId"] = OurJira, ["AccessToken"] = "access", ["RefreshToken"] = "refresh", ["ExpiresAt"] = July.AddHours(1), ["UpdatedAt"] = July });
        }

        // Both levels use the numbers 1 to 4 on purpose, so a row that takes the wrong level names a unit that exists.
        private async Task FillTheUnits()
        {
            await AddALeafUnit(1, "Payments", FieldOfOurJira, blockedStates: ["On Hold", "Waiting"], blockedTags: ["blocked"], blockedRules: null, forecastFilter: """{"version":1,"mode":"and","conditions":[{"fieldKey":"workitem.type","operator":"equals","value":"Bug"}]}""", featureWip: 0);
            await AddALeafUnit(2, "Platform", FieldThatWasDeleted, blockedStates: ["Old State"], blockedTags: [], blockedRules: OneCompleteAndOneEmptyCondition("workitem.state", "Stopped"), forecastFilter: OneCompleteAndOneEmptyCondition("workitem.tags", "spike"), featureWip: 1);
            await AddALeafUnit(3, "Mobile", FieldOfTheirJira, blockedStates: [], blockedTags: [], blockedRules: OnlyAnEmptyCondition("workitem.state"), forecastFilter: OnlyAnEmptyCondition("workitem.type"), featureWip: 4, adjustsItself: true);
            await AddALeafUnit(4, "Search", field: null, blockedStates: [], blockedTags: ["impeded"], blockedRules: null, forecastFilter: null, featureWip: 2);
            await AddALeafUnit(DeletedLeafUnit, "Archive", field: null, blockedStates: [], blockedTags: [], blockedRules: null, forecastFilter: null, featureWip: 1);

            await AddAnUpperUnit(1, "Checkout", FieldOfOurJira, blockedStates: ["On Hold", "Waiting"], blockedTags: ["blocked"], blockedRules: null, ownedBy: 3);
            await AddAnUpperUnit(2, "Roadmap", FieldThatWasDeleted, blockedStates: ["Old State"], blockedTags: [], blockedRules: OneCompleteAndOneEmptyCondition("feature.state", "Stopped"), ownedBy: null);
            await AddAnUpperUnit(3, "Growth", FieldOfTheirJira, blockedStates: [], blockedTags: [], blockedRules: OnlyAnEmptyCondition("feature.state"), ownedBy: null);
            await AddAnUpperUnit(4, "Onboarding", field: null, blockedStates: [], blockedTags: ["impeded"], blockedRules: null, ownedBy: null);
            await schema.Insert("PortfolioTeam", new() { ["PortfoliosId"] = 1, ["TeamsId"] = 3 });
        }

        private async Task AddALeafUnit(int number, string name, int? field, string[] blockedStates, string[] blockedTags, string? blockedRules, string? forecastFilter, int featureWip, bool adjustsItself = false)
        {
            var row = AUnit(number, name, number, field, blockedStates, blockedTags, blockedRules);
            row["WorkItemTypes"] = new[] { "User Story", "Bug" };
            row["FeatureWIP"] = featureWip;
            row["AutomaticallyAdjustFeatureWIP"] = adjustsItself;
            row["ForecastFilterRuleSetJson"] = forecastFilter;
            row["ThroughputHistory"] = 40 + number;
            row["UseFixedDatesForThroughput"] = number == 2;
            row["ThroughputHistoryStartDate"] = July.AddDays(-50 - number);
            row["ThroughputHistoryEndDate"] = July.AddDays(-number);
            await schema.Insert(Leaf, row);
        }

        private async Task AddAnUpperUnit(int number, string name, int? field, string[] blockedStates, string[] blockedTags, string? blockedRules, int? ownedBy)
        {
            var row = AUnit(number, name, 100 + number, field, blockedStates, blockedTags, blockedRules);
            row["WorkItemTypes"] = new[] { "Epic" };
            row["OwningTeamId"] = ownedBy;
            row["SizeEstimateAdditionalFieldDefinitionId"] = field;
            row["FeatureOwnerAdditionalFieldDefinitionId"] = field;
            row["DefaultAmountOfWorkItemsPerFeature"] = 10 + number;
            row["UsePercentileToCalculateDefaultAmountOfWorkItems"] = number == 2;
            row["PercentileHistoryInDays"] = 60 + number;
            row["DefaultWorkItemPercentile"] = 70 + number;
            row["OverrideRealChildCountStates"] = new[] { "Draft" };
            await schema.Insert(Upper, row);
        }

        // Every value differs from its neighbours, so a migration that copies one column into another is seen.
        private static Dictionary<string, object?> AUnit(int number, string name, int seed, int? field, string[] blockedStates, string[] blockedTags, string? blockedRules) => new()
        {
            ["Id"] = number,
            ["Name"] = name,
            ["DataRetrievalValue"] = $"project = {name.ToUpperInvariant()}",
            ["WorkTrackingSystemConnectionId"] = OurJira,
            ["ConcurrencyToken"] = Guid.NewGuid(),
            ["UpdateTime"] = July.AddMinutes(-seed),
            ["ToDoStates"] = new[] { "New" },
            ["DoingStates"] = new[] { "In Progress", "Review" },
            ["DoneStates"] = new[] { "Done" },
            ["WaitStates"] = new[] { "Review" },
            ["StateMappings"] = """[{"Name":"Working","States":["In Progress"]}]""",
            ["CycleTimeDefinitions"] = """[{"Id":1,"Name":"Review time","StartState":"Review","EndState":"Done"}]""",
            ["ServiceLevelExpectationProbability"] = 80 + number,
            ["ServiceLevelExpectationRange"] = 200 + seed,
            ["SystemWIPLimit"] = 400 + seed,
            ["DoneItemsCutoffDays"] = 600 + seed,
            ["StalenessThresholdDays"] = 800 + seed,
            ["BlockedStalenessThresholdDays"] = 1000 + seed,
            ["ProcessBehaviourChartBaselineStartDate"] = July.AddDays(-90 - number),
            ["ProcessBehaviourChartBaselineEndDate"] = July.AddDays(-30 - number),
            ["BlockedStates"] = blockedStates,
            ["BlockedTags"] = blockedTags,
            ["BlockedRuleSetJson"] = blockedRules,
            ["ParentOverrideAdditionalFieldDefinitionId"] = field,
            ["EstimationAdditionalFieldDefinitionId"] = field,
            ["EstimationUnit"] = field is null ? null : "T-shirts",
            ["UseNonNumericEstimation"] = field is not null,
            ["EstimationCategoryValues"] = field is null ? Array.Empty<string>() : ["S", "M"],
        };

        private static string OneCompleteAndOneEmptyCondition(string field, string value)
            => $$"""{"version":1,"mode":"and","conditions":[{"fieldKey":"{{field}}","operator":"equals","value":"{{value}}"},{"fieldKey":"{{field}}","operator":"contains","value":""}]}""";

        private static string OnlyAnEmptyCondition(string field)
            => $$"""{"version":1,"mode":"and","conditions":[{"fieldKey":"{{field}}","operator":"equals","value":""}]}""";

        private async Task FillTheItems()
        {
            for (var leafUnit = 1; leafUnit <= 4; leafUnit++)
            {
                await schema.Insert("WorkItems", AnItem(leafUnit, $"PAY-{leafUnit}", $"Story {leafUnit}", "User Story", new() { ["TeamId"] = leafUnit, ["WasStaleAtLastSync"] = leafUnit == 1 }));
            }

            await schema.Insert("Features", AFeature(1, "One-click checkout"));
            await schema.Insert("Features", AFeature(2, "Dark mode"));
            await schema.Insert("Features", AFeature(3, "Search suggestions"));
            await schema.Insert("Features", AFeature(4, "Invoice export"));

            // The higher number is stored first, so an upgrade that keeps whichever claim came first gives the item to it.
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 1, ["PortfoliosId"] = 3 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 1, ["PortfoliosId"] = 1 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 2, ["PortfoliosId"] = 3 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 3, ["PortfoliosId"] = 3 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 3, ["PortfoliosId"] = 1 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 4, ["PortfoliosId"] = 2 });

            await schema.Insert("FeatureWork", new() { ["Id"] = 1, ["FeatureId"] = 1, ["TeamId"] = 3, ["RemainingWorkItems"] = 4, ["TotalWorkItems"] = 6 });
            await schema.Insert("FeatureWork", new() { ["Id"] = 2, ["FeatureId"] = 2, ["TeamId"] = 1, ["RemainingWorkItems"] = 2, ["TotalWorkItems"] = 5 });
            await schema.Insert("ForecastBase", new() { ["Id"] = 1, ["Discriminator"] = "WhenForecast", ["FeatureId"] = 1, ["TeamId"] = 3, ["NumberOfItems"] = 4, ["TotalTrials"] = 10000, ["CreationTime"] = July, ["FilterApplied"] = true, ["ExcludedSummary"] = "Type equals Bug", ["HasSufficientData"] = true });
            await schema.Insert("IndividualSimulationResult", new() { ["Id"] = 1, ["ForecastId"] = 1, ["Key"] = 12, ["Value"] = 8500 });

            await schema.Insert("FeatureStateTransitions", new() { ["Id"] = 1, ["FeatureId"] = 1, ["FromState"] = "New", ["ToState"] = "In Progress", ["TransitionedAt"] = July });
            await schema.Insert("WorkItemStateTransitions", new() { ["Id"] = 1, ["WorkItemId"] = 1, ["FromState"] = "New", ["ToState"] = "Review", ["TransitionedAt"] = July });
            await schema.Insert("WorkItemBlockedTransitions", new() { ["Id"] = 1, ["WorkItemId"] = 1, ["EnteredAt"] = July, ["LeftAt"] = July.AddHours(5) });
        }

        private static Dictionary<string, object?> AFeature(int id, string name)
            => AnItem(id, $"CHK-{id}", name, "Epic", new() { ["OwningTeam"] = "Payments", ["EstimatedSize"] = 20 + id, ["IsUsingDefaultFeatureSize"] = id == 2 });

        private static Dictionary<string, object?> AnItem(int id, string referenceId, string name, string type, Dictionary<string, object?> more) => new(more)
        {
            ["Id"] = id,
            ["ReferenceId"] = referenceId,
            ["ParentReferenceId"] = "INI-1",
            ["Name"] = name,
            ["Type"] = type,
            ["State"] = "In Progress",
            ["StateCategory"] = 2,
            ["Order"] = $"0|{id}",
            ["Url"] = $"https://jira.example.com/browse/{referenceId}",
            ["Tags"] = new[] { "checkout" },
            ["AdditionalFieldValues"] = """{"1":"M"}""",
            ["CreatedDate"] = July.AddDays(-20),
            ["StartedDate"] = July.AddDays(-10),
            ["ClosedDate"] = id == 4 ? July.AddDays(-1) : null,
            ["CurrentStateEnteredAt"] = July.AddDays(-3),
        };

        private async Task FillTheDeliveries()
        {
            await AddADelivery(1, "Spring release", upperUnit: 3, items: [1, 2]);
            await AddADelivery(2, "Payments launch", upperUnit: 1, items: [1]);
            await AddADelivery(3, "Roadmap review", upperUnit: 2, items: [4]);

            // Half an hour before midnight still belongs to the same day.
            await schema.Insert("DeliveryMetricSnapshots", ADeliverySnapshot(1, new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc), done: 2));
            await schema.Insert("DeliveryMetricSnapshots", ADeliverySnapshot(2, new DateTime(2026, 7, 2, 23, 30, 0, DateTimeKind.Utc), done: 3));
            await schema.Insert("DeliveryMetricSnapshots", ADeliverySnapshot(3, new DateTime(2026, 7, 3, 6, 15, 0, DateTimeKind.Utc), done: 4));
        }

        private async Task AddADelivery(int id, string name, int upperUnit, int[] items, Dictionary<string, object?>? more = null)
        {
            await schema.Insert("Deliveries", new(more ?? [])
            {
                ["Id"] = id,
                ["Name"] = name,
                ["Date"] = LateNovember.AddDays(90 + id),
                ["PortfolioId"] = upperUnit,
                ["ConcurrencyToken"] = Guid.NewGuid(),
                ["RuleDefinitionJson"] = "{}",
                ["RuleSchemaVersion"] = 1,
            });
            foreach (var item in items)
            {
                await schema.Insert("DeliveryFeature", new() { ["DeliveryId"] = id, ["FeaturesId"] = item });
            }
        }

        private static Dictionary<string, object?> ADeliverySnapshot(int id, DateTime recordedAt, int done) => new()
        {
            ["Id"] = id,
            ["DeliveryId"] = 1,
            ["RecordedAt"] = recordedAt,
            ["TotalWork"] = 12,
            ["DoneWork"] = done,
            ["RemainingWork"] = 12 - done,
            ["EstimatedItemCount"] = 3,
            ["ForecastHowMany"] = 7,
            ["LikelihoodPercentage"] = 72.5,
            ["WhenDistributionJson"] = "[]",
            ["FeatureBreakdownJson"] = "[]",
            ["TargetDateAtSnapshot"] = LateNovember,
        };

        // Kind of scope: 0 is the whole system, 1 a leaf unit, 2 an upper unit. The third row names the deleted unit.
        private async Task FillTheAccessRules()
        {
            await schema.Insert("UserProfiles", new() { ["Id"] = 1, ["Subject"] = "ada", ["SubjectClaimType"] = "sub", ["DisplayName"] = "Ada", ["Email"] = "ada@example.com", ["ConcurrencyToken"] = Guid.NewGuid(), ["CreatedAt"] = July, ["LastSeenAt"] = July });
            await schema.Insert("ApiKeys", new() { ["Id"] = 1, ["Name"] = "Reads", ["Description"] = "For the wall display", ["KeyHash"] = "hash", ["Salt"] = "salt", ["CreatedByUser"] = "Ada", ["CreatedAt"] = July, ["LastUsedAt"] = July, ["OwnerSubject"] = "ada", ["OwnerUserProfileId"] = 1, ["ConcurrencyToken"] = Guid.NewGuid() });
            await GrantARole(1, kindOfScope: 0, unit: null, role: 0);
            await GrantARole(2, kindOfScope: 1, unit: 2, role: 1);
            await GrantARole(3, kindOfScope: 1, unit: DeletedLeafUnit, role: 3);
            await GrantARole(4, kindOfScope: 2, unit: 2, role: 2);
        }

        private async Task GrantARole(int id, int kindOfScope, int? unit, int role)
        {
            await schema.Insert("UserPermissions", new() { ["Id"] = id, ["UserProfileId"] = 1, ["Role"] = role, ["ScopeType"] = kindOfScope, ["ScopeId"] = unit, ["GrantedAt"] = July, ["GrantedByUserProfileId"] = 1 });
            await schema.Insert("RbacGroupMappings", new() { ["Id"] = id, ["GroupValue"] = $"group {id}", ["Role"] = role, ["ScopeType"] = kindOfScope, ["ScopeId"] = unit, ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("ApiKeyPermissions", new() { ["Id"] = id, ["ApiKeyId"] = 1, ["Role"] = role, ["ScopeType"] = kindOfScope, ["ScopeId"] = unit, ["GrantedAt"] = July });
        }

        // Kind of owner: 0 is a leaf unit, 1 an upper unit. A refresh also has kind 2, a forecast, which belongs to an upper unit.
        private async Task FillTheHistory()
        {
            await schema.Insert("BlockedCountSnapshots", new() { ["Id"] = 1, ["OwnerType"] = 0, ["OwnerId"] = 1, ["RecordedAt"] = DateOnly.FromDateTime(July), ["BlockedCount"] = 2 });
            await schema.Insert("BlockedCountSnapshots", new() { ["Id"] = 2, ["OwnerType"] = 1, ["OwnerId"] = 1, ["RecordedAt"] = DateOnly.FromDateTime(July), ["BlockedCount"] = 3 });
            await schema.Insert("BlockedCountSnapshots", new() { ["Id"] = 3, ["OwnerType"] = 0, ["OwnerId"] = DeletedLeafUnit, ["RecordedAt"] = DateOnly.FromDateTime(July), ["BlockedCount"] = 4 });
            await schema.Insert("RefreshLogs", ARefresh(1, kind: 0, unit: 3, "Mobile"));
            await schema.Insert("RefreshLogs", ARefresh(2, kind: 1, unit: 3, "Growth"));
            await schema.Insert("RefreshLogs", ARefresh(3, kind: 2, unit: 1, "Checkout"));
        }

        private static Dictionary<string, object?> ARefresh(int id, int kind, int unit, string name) => new()
        {
            ["Id"] = id, ["Type"] = kind, ["EntityId"] = unit, ["EntityName"] = name, ["ItemCount"] = 30 + id, ["DurationMs"] = 400 + id, ["ExecutedAt"] = July, ["Success"] = true,
        };

        private async Task FillTheSettings()
        {
            await schema.Insert("AppSettings", new() { ["Id"] = 100, ["Key"] = "RefreshLog:RetentionRuns", ["Value"] = "30" });
            await schema.Insert("OptionalFeatures", new() { ["Id"] = 100, ["Key"] = "WallDisplay", ["Name"] = "Wall display", ["Description"] = "Shows the board on a screen", ["Enabled"] = true });
            await schema.Insert("TerminologyEntries", new() { ["Id"] = 100, ["Key"] = "feature", ["DefaultValue"] = "Feature", ["Value"] = "Initiative", ["Description"] = "What an upper unit works on" });
            await schema.Insert("BlackoutPeriods", new() { ["Id"] = 1, ["Start"] = new DateOnly(2026, 12, 24), ["End"] = new DateOnly(2026, 12, 31), ["Description"] = "Company holidays" });
            await schema.Insert("RecurringBlackoutRules", new() { ["Id"] = 1, ["Weekdays"] = "[5]", ["IntervalWeeks"] = 2, ["Start"] = new DateOnly(2026, 7, 3), ["End"] = new DateOnly(2027, 7, 2), ["Description"] = "Every other Friday" });
            await schema.Insert("LicenseInformation", new() { ["Id"] = 1, ["Name"] = "Ada", ["Email"] = "ada@example.com", ["Organization"] = "Example Company", ["ExpiryDate"] = LateNovember.AddYears(1), ["ValidFrom"] = July, ["LicenseNumber"] = "4711", ["Signature"] = "signature" });
        }

        private async Task ForgetTheDeletedUnit()
        {
            await schema.SetSequencesToTheHighestNumberStored();
            await schema.Execute($"""DELETE FROM "{Leaf}" WHERE "Id" = {DeletedLeafUnit}""");
            await schema.ForgetDeletedNumbersAsATableRebuildDoesOnSqlite(Leaf);
        }

        // --- What only release 26.11.28.7 could store ---

        private async Task FillAsReleaseOfNovember()
        {
            await AddToTheRowsOfJuly();
            await AddAnArchivedDelivery();
            await FillTheReports();
            await FillTheHistoryOfNovember();

            await GrantARole(5, kindOfScope: 3, unit: null, role: 3);
            await schema.Insert("FeatureBlockedTransitions", new() { ["Id"] = 1, ["FeatureId"] = 1, ["PortfolioId"] = 3, ["EnteredAt"] = LateNovember.AddDays(-2), ["LeftAt"] = LateNovember });
            await schema.Insert("FeatureDependencyReference", new() { ["Id"] = 1, ["FeatureId"] = 1, ["ReferenceId"] = "CHK-2" });
            await schema.Insert("SizingLogEntries", new() { ["Id"] = 1, ["TeamId"] = 2, ["WorkItemReferenceId"] = "PAY-2", ["Kind"] = 0, ["Answer"] = 1, ["Comment"] = "Needs a second look", ["VoterKey"] = "ada", ["VoterProfileId"] = 1, ["VoterDisplayName"] = "Ada", ["RecordedAt"] = LateNovember, ["YardstickDays"] = 8, ["YardstickProbability"] = 85 });
            await schema.Insert("ConnectionHealthVerdicts", new() { ["Id"] = 1, ["WorkTrackingSystemConnectionId"] = OurJira, ["Code"] = "ok", ["Message"] = "Connected", ["ObservedAt"] = LateNovember });
            await schema.Insert("EmbedSessionTokens", new() { ["Id"] = 1, ["TokenId"] = "wall-display", ["SecretHash"] = "hash", ["ApiKeyId"] = 1, ["Subject"] = "ada", ["CreatedAt"] = LateNovember, ["ExpiresAt"] = LateNovember.AddHours(1) });
            await schema.Insert("EveryoneSignedInSettings", new() { ["Id"] = 1, ["EveryoneCanView"] = true, ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("UsageDataConsents", new() { ["Id"] = 1, ["TokenHash"] = "hash", ["Decision"] = 1, ["DecidedAt"] = LateNovember, ["LastSeenAt"] = LateNovember, ["AskedAt"] = LateNovember.AddDays(-1), ["AnalyticsId"] = "a1" });

            await schema.SetSequencesToTheHighestNumberStored();
        }

        private async Task AddToTheRowsOfJuly()
        {
            const string refinement = """{"Band":{"LowPercentile":40,"HighPercentile":80}}""";
            await schema.Execute($"""UPDATE "{Leaf}" SET "FetchFingerprint" = 'fetched-payments', "RefinementSettings" = '{refinement}' WHERE "Id" = 1""");
            await schema.Execute($"""UPDATE "{Upper}" SET "FetchFingerprint" = 'fetched-checkout', "ForecastInputFingerprint" = 'forecast-of-checkout', "DependencyOverrideAdditionalFieldDefinitionId" = {FieldOfOurJira}, "DependencyFieldSource" = 1 WHERE "Id" = 1""");
            await schema.Execute($$"""UPDATE "WorkTrackingSystemConnections" SET "EstimationFieldForTeams" = {{FieldOfOurJira}}, "EstimationUnitForTeams" = 'Points', "SizeEstimateFieldForPortfolios" = {{FieldOfOurJira}}, "FeatureOwnerFieldForPortfolios" = {{FieldOfOurJira}}, "DependencyFieldForPortfolios" = {{FieldOfOurJira}}, "ParentSourcesForTeams" = '[{"Kind":0,"AdditionalFieldDefinitionId":null}]' WHERE "Id" = {{OurJira}}""");
            await schema.Execute("""UPDATE "Features" SET "ManualRank" = "Id" * 10, "LastChangedRemote" = "CreatedDate" """);
            await schema.Execute("""UPDATE "ForecastBase" SET "StartFeatureId" = 2, "StartTeamId" = 1""");
        }

        private async Task AddAnArchivedDelivery()
        {
            await AddADelivery(4, "Winter release", upperUnit: 3, items: [1], new() { ["ArchivedOn"] = LateNovember });
            await schema.Insert("DeliveryClosureRecords", new() { ["DeliveryId"] = 4, ["ArchivedOn"] = LateNovember, ["TargetDateAtClosure"] = LateNovember.AddDays(3), ["TotalWork"] = 12, ["DoneWork"] = 11, ["RemainingWork"] = 1, ["LikelihoodPercentage"] = 91.5, ["HasSufficientData"] = true });
            await schema.Insert("DeliveryNotes", new() { ["Id"] = 1, ["DeliveryId"] = 4, ["Text"] = "Shipped a day early", ["CreatedAt"] = LateNovember, ["AuthorUserProfileId"] = 1, ["AuthorDisplayName"] = "Ada" });
        }

        private async Task FillTheReports()
        {
            await schema.Insert("Reports", AReport(1, "TeamId", 2, "Flow of Platform"));
            await schema.Insert("Reports", AReport(2, "PortfolioId", 3, "Flow of Growth"));
            await schema.Insert("ReportNotes", new() { ["Id"] = 1, ["ReportId"] = 2, ["Text"] = "Discussed with the board", ["CreatedAt"] = LateNovember, ["AuthorUserProfileId"] = 1, ["AuthorDisplayName"] = "Ada" });
        }

        private static Dictionary<string, object?> AReport(int id, string ownerColumn, int owner, string name) => new()
        {
            ["Id"] = id, [ownerColumn] = owner, ["TemplateKey"] = "flow-overview", ["Name"] = name, ["CreatedAt"] = LateNovember, ["ShownMetricKeysJson"] = "[]", ["TemplatePayloadJson"] = "{}", ["PayloadSchemaVersion"] = 1, ["ConcurrencyToken"] = Guid.NewGuid(),
        };

        private async Task FillTheHistoryOfNovember()
        {
            var day = DateOnly.FromDateTime(LateNovember);
            foreach (var (id, kindOfOwner, unit) in new[] { (1, 0, 2), (2, 1, 3) })
            {
                await schema.Insert("PercentilesOverTimeSnapshots", new() { ["Id"] = id, ["OwnerType"] = kindOfOwner, ["OwnerId"] = unit, ["RecordedAt"] = day, ["Horizon"] = 30, ["P50"] = 3, ["P70"] = 5, ["P85"] = 8, ["P95"] = 13 });
                await schema.Insert("ProcessBehaviorSnapshots", new() { ["Id"] = id, ["OwnerType"] = kindOfOwner, ["OwnerId"] = unit, ["RecordedAt"] = day, ["Unpl"] = 9, ["Average"] = 5, ["Lnpl"] = 1 });
                await schema.Insert("WithinSleSnapshots", new() { ["Id"] = id, ["OwnerType"] = kindOfOwner, ["OwnerId"] = unit, ["RecordedAt"] = day, ["Horizon"] = 30, ["ClosedCount"] = 7, ["WithinCount"] = 6, ["SlePercentile"] = 85, ["SleDays"] = 10 });
            }
        }
    }

    /// <summary>A stored value that a migration changes or drops on purpose. Without a column, whole rows go.</summary>
    internal sealed record IntendedChange(string UpgradeTo, IReadOnlyList<string> Tables, string? Column, string Reason)
    {
        public bool Covers(string upgradeTo, StoredDifference difference)
            => UpgradeTo == upgradeTo && Tables.Contains(difference.Table) && Column == difference.Column;

        public override string ToString() => $"{string.Join(" and ", Tables)}, {Column ?? "whole rows"}, in the upgrade to {UpgradeTo} ({Reason})";
    }

    /// <summary>A stored row that is gone, or a stored value that is not the same. The table and the column are those of the older release.</summary>
    internal sealed record StoredDifference(string Table, string? Column, string Description);

    /// <summary>A start of Lighthouse on data it does not accept: what it said, and everything stored before and after it.</summary>
    internal sealed record RefusedStart(string? Message, StoredData Before, StoredData After);

    internal sealed record StoredRow(IReadOnlyDictionary<string, string?> Values)
    {
        public string? this[string column] => Values.GetValueOrDefault(column);

        public string KeyOver(IEnumerable<string> columns) => string.Join("/", columns.Select(column => this[column]));
    }

    internal sealed record StoredTable(IReadOnlyList<string> Key, IReadOnlyList<string> Columns, IReadOnlyList<StoredRow> Rows, IReadOnlyList<ForeignKey> ForeignKeys);

    /// <summary>Every row of every table, each value as text in a form that is the same on both databases.</summary>
    internal sealed record StoredData(IReadOnlyDictionary<string, StoredTable> Tables)
    {
        public IReadOnlyList<StoredRow> Rows(string table) => Tables[table].Rows;
    }

    /// <summary>One upgrade: everything stored before it and after it.</summary>
    internal sealed record Upgrade(string To, StoredData Before, StoredData After)
    {
        private static readonly string[] KeyOfAUnit = ["LevelId", "Id"];

        /// <summary>
        /// Every stored value that is not the same after the upgrade. A unit is looked up in its old table and also in the
        /// one table that holds the units of every level since.
        /// </summary>
        public IReadOnlyList<StoredDifference> Differences()
        {
            var differences = new List<StoredDifference>();
            foreach (var (name, before) in Before.Tables.Where(table => table.Value.Rows.Count > 0))
            {
                differences.AddRange(DifferencesIn(name, before, name, before.Key, row => row.KeyOver(before.Key)));
                if (name is InstallationOfAnOlderRelease.Leaf or InstallationOfAnOlderRelease.Upper && After.Tables.ContainsKey(InstallationOfAnOlderRelease.Units))
                {
                    var level = LevelOf(name);
                    differences.AddRange(DifferencesIn(name, before, InstallationOfAnOlderRelease.Units, KeyOfAUnit, row => $"{level}/{row["Id"]}"));
                }
            }

            return differences;
        }

        /// <summary>
        /// Every reference that names no stored row after the upgrade, that is no longer kept by the database, or that names a
        /// unit on another level than before.
        /// </summary>
        public IReadOnlyList<string> BrokenReferences()
        {
            var broken = new List<string>();
            foreach (var (name, table) in After.Tables)
            {
                broken.AddRange(table.ForeignKeys.SelectMany(key => RowsNamingNothing(name, table, key)));
            }

            foreach (var (name, table) in Before.Tables.Where(table => After.Tables.ContainsKey(table.Key)))
            {
                broken.AddRange(table.ForeignKeys.SelectMany(key => ReferencesThatMoved(name, key)));
            }

            return broken;
        }

        private static string LevelOf(string table) => table == InstallationOfAnOlderRelease.Leaf ? "1" : "2";

        private IEnumerable<StoredDifference> DifferencesIn(string name, StoredTable before, string nameNow, IReadOnlyList<string> keyNow, Func<StoredRow, string> keyOf)
        {
            if (!After.Tables.TryGetValue(nameNow, out var after))
            {
                yield return new StoredDifference(name, null, $"table {name} is gone, with {before.Rows.Count} rows");
                yield break;
            }

            var rowsNow = after.Rows.ToLookup(row => row.KeyOver(keyNow));
            foreach (var row in before.Rows)
            {
                var key = keyOf(row);
                if (rowsNow[key].FirstOrDefault() is not { } now)
                {
                    yield return new StoredDifference(name, null, $"table {nameNow}, row {key}: the row is gone");
                    continue;
                }

                foreach (var (column, value) in row.Values.Where(stored => now[stored.Key] != stored.Value))
                {
                    var held = after.Columns.Contains(column) ? $"holds {now[column] ?? "nothing"}" : "is gone";
                    yield return new StoredDifference(name, column, $"table {nameNow}, row {key}, column {column}: held {value ?? "nothing"}, now {held}");
                }
            }
        }

        private IEnumerable<string> RowsNamingNothing(string name, StoredTable table, ForeignKey key)
        {
            var parents = After.Rows(key.Parent).Select(row => row.KeyOver(key.Columns.Select(pair => pair.Parent))).ToHashSet();
            return table.Rows
                .Where(row => key.Columns.All(pair => row[pair.Child] is not null))
                .Select(row => (Row: row, Names: row.KeyOver(key.Columns.Select(pair => pair.Child))))
                .Where(reference => !parents.Contains(reference.Names))
                .Select(reference => $"table {name}, row {reference.Row.KeyOver(table.Key)}: names {key.Parent} {reference.Names}, which is not stored");
        }

        private IEnumerable<string> ReferencesThatMoved(string name, ForeignKey before)
        {
            var column = before.Columns[^1].Child;
            var table = After.Tables[name];
            var namesAUnit = before.Parent is InstallationOfAnOlderRelease.Leaf or InstallationOfAnOlderRelease.Upper;
            var now = table.ForeignKeys.FirstOrDefault(key => key.Columns.Any(pair => pair.Child == column) && (key.Parent == before.Parent || (namesAUnit && key.Parent == InstallationOfAnOlderRelease.Units)));
            if (now is null)
            {
                return [$"table {name}, column {column}: the database no longer ties it to {before.Parent}"];
            }

            if (now.Parent == before.Parent)
            {
                return [];
            }

            var levelColumn = now.Columns.Single(pair => pair.Parent == "LevelId").Child;
            return table.Rows
                .Where(row => row[column] is not null && row[levelColumn] != LevelOf(before.Parent))
                .Select(row => $"table {name}, row {row.KeyOver(table.Key)}: named unit {row[column]} on level {LevelOf(before.Parent)}, now names it on level {row[levelColumn] ?? "none"}");
        }
    }
}
