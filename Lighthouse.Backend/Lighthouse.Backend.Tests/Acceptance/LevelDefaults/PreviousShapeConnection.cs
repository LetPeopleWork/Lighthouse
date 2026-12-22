using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.LevelDefaults
{
    /// <summary>
    /// A connection as the release before level defaults stored it: one default per kind of unit, for the Teams and
    /// for the Portfolios, and no defaults per level. Each value names an additional field of the connection, or none.
    /// Estimation and parent sources are named by their field too: see <see cref="Estimations"/> for the rest of an
    /// estimation, and a parent list is that field, then the tracker's own parent.
    /// </summary>
    public sealed record PreviousShapeConnection(string Name, WorkTrackingSystems Tracker, KindDefaults Defaults);

    /// <summary>The defaults the previous release kept per kind of unit, by field name; null is none.</summary>
    public sealed record KindDefaults(
        string? TeamParentSources,
        string? TeamEstimation,
        string? PortfolioParentSources,
        string? PortfolioEstimation,
        string? DependencyField,
        string? SizeEstimateField,
        string? FeatureOwnerField)
    {
        public static KindDefaults None { get; } = new(null, null, null, null, null, null, null);

        public IEnumerable<string> FieldNames()
            => new[] { TeamParentSources, TeamEstimation, PortfolioParentSources, PortfolioEstimation, DependencyField, SizeEstimateField, FeatureOwnerField }.OfType<string>();
    }

    /// <summary>Whether a unit follows its default for one setting, or owns a value: a field name, or none.</summary>
    public sealed record SettingChoice(bool Follows, string? OwnField)
    {
        public static SettingChoice Follow { get; } = new(true, null);

        public static SettingChoice Own(string? field) => new(false, field);

        public override string ToString() => Follows ? "follows" : $"owns {OwnField ?? "none"}";
    }

    /// <summary>
    /// A unit on a connection: a Team on level 1, any other level an upper unit. A setting it does not name follows;
    /// a Team holds only parent sources and estimation.
    /// </summary>
    public sealed record UnitPlan(string Name, string Connection, int Level, IReadOnlyDictionary<SharedSetting, SettingChoice> Choices)
    {
        public SettingChoice ChoiceFor(SharedSetting setting) => Choices.GetValueOrDefault(setting, SettingChoice.Follow);

        public IReadOnlyList<SharedSetting> SettingsHeld()
            => Level == 1 ? [SharedSetting.ParentSources, SharedSetting.Estimation] : Enum.GetValues<SharedSetting>();

        public IEnumerable<string> FieldNames() => Choices.Values.Select(choice => choice.OwnField).OfType<string>();

        public override string ToString()
            => $"{Name} on level {Level} of {Connection} ({string.Join(", ", SettingsHeld().Select(setting => $"{setting} {ChoiceFor(setting)}"))})";
    }

    /// <summary>What a unit reads, as its settings answer it: per setting the source and the effective value, and its fetch.</summary>
    public sealed record UnitReading(string Name, IReadOnlyList<string> Sources, IReadOnlyList<string> Values, string Fetch)
    {
        public bool Equals(UnitReading? other)
            => other is not null && Name == other.Name && Sources.SequenceEqual(other.Sources) && Values.SequenceEqual(other.Values) && Fetch == other.Fetch;

        public override int GetHashCode() => HashCode.Combine(Name, Fetch);

        public override string ToString() => $"{Name}: sources [{string.Join("; ", Sources)}], values [{string.Join("; ", Values)}], fetch {Fetch}";
    }

    /// <summary>One level of a connection as the level defaults read answers it.</summary>
    public sealed record LevelShown(int Place, LevelId Level, string Offered, string ParentSources, string Estimation, string DependencyField, string SizeEstimateField, string FeatureOwnerField, bool Stored)
    {
        public override string ToString()
            => $"place {Place} (level {Level.ToNumber()}): offers [{Offered}], parent sources {ParentSources}, estimation {Estimation}, dependency {DependencyField}, "
                + $"size {SizeEstimateField}, owner {FeatureOwnerField}, {(Stored ? "stored" : "not stored")}";
    }

    /// <summary>How an estimation default reads, by the field it names.</summary>
    public static class Estimations
    {
        public const string StoryPoints = "Story Points";

        public const string TShirtSize = "T-Shirt Size";

        private static readonly string[] Sizes = ["S", "M", "L"];

        public static EstimationBundle Of(string? field, int? fieldId) => field switch
        {
            null => EstimationBundle.None,
            StoryPoints => new EstimationBundle(fieldId, "points", false, []),
            TShirtSize => new EstimationBundle(fieldId, null, true, Sizes),
            _ => new EstimationBundle(fieldId, "days", false, []),
        };

        public static string Text(string? field) => field switch
        {
            null => "none",
            StoryPoints => $"{field} in points",
            TShirtSize => $"{field} as S/M/L",
            _ => $"{field} in days",
        };
    }

    /// <summary>
    /// An installation on its own database, driven as the product composes Organisation set-up: the previous release
    /// is written and started, then the installation starts with this release's start-up steps. Real storage; the
    /// licence is Premium, so levels can be added on top.
    /// </summary>
    public sealed class LevelDefaultsInstallation : IDisposable
    {
        private const string TheTrackersOwnParent = "the tracker's own parent";

        private static readonly string[] ToDo = ["To Do"];

        private static readonly string[] Doing = ["In Progress"];

        private static readonly string[] Done = ["Done"];

        private readonly ServicePortHarness harness;

        private readonly HashSet<int> connectionsTheDatabaseRefuses = [];

        private readonly WarningsSeen warnings = new();

        private int levelsAddedOnTop;

        public LevelDefaultsInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            var refused = connectionsTheDatabaseRefuses;
            var seenWarnings = warnings;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => licence.Object);
                services.AddScoped(_ => Mock.Of<IPredefinedAdditionalFields>(fields => fields.For(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>()));
                services.AddLogging(logging => logging.AddProvider(seenWarnings));
                services.AddScoped<IConnectionStore>(provider => new StoreThatRefusesSomeConnections(
                    ActivatorUtilities.CreateInstance<Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence.ConnectionStore>(provider),
                    provider.GetRequiredService<LighthouseAppContext>(),
                    refused));
            });
            queue.RunIn(harness.NewScope);
        }

        /// <summary>The warnings logged since the installation was written.</summary>
        public IReadOnlyList<string> Warnings => warnings.Messages;

        public DatabaseWriteWatch Writes => harness.Writes;

        public void Dispose() => harness.Dispose();

        /// <summary>
        /// The previous release's data and its start: the connections with their kind defaults and no level defaults,
        /// the organisation on <paramref name="levels"/> levels, and the units.
        /// </summary>
        public async Task WriteThePreviousRelease(int levels, IReadOnlyList<PreviousShapeConnection> connections, IReadOnlyList<UnitPlan> units)
        {
            foreach (var connection in connections)
            {
                var fields = connection.Defaults.FieldNames().Concat(units.Where(unit => unit.Connection == connection.Name).SelectMany(unit => unit.FieldNames()));
                await StoreTheConnectionAsThePreviousReleaseDid(connection, fields);
            }

            await StoreUnits(units.Where(unit => unit.Level <= 2));
            await StartThePreviousRelease();
            for (var level = 3; level <= levels; level++)
            {
                await AddALevelOnTop();
            }

            await StoreUnits(units.Where(unit => unit.Level > 2));
        }

        /// <summary>A connection made after the upgrade, as the create path stores it: no defaults at all.</summary>
        public Task StoreAConnectionMadeLater(string name, WorkTrackingSystems tracker, IEnumerable<string> fields)
            => StoreTheConnectionAsThePreviousReleaseDid(new PreviousShapeConnection(name, tracker, KindDefaults.None), fields);

        /// <summary>This release starts: every start-up step, as the host runs them before it serves requests.</summary>
        public async Task Start()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        public async Task AddALevelOnTop()
        {
            levelsAddedOnTop++;
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                .AddLevelOnTop(new LevelNames($"Program {levelsAddedOnTop}", $"Programs {levelsAddedOnTop}", $"Change {levelsAddedOnTop}", $"Changes {levelsAddedOnTop}"));
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level must be added on top before the scenario's step; the add answered {outcome}");
        }

        public async Task RemoveTheTopLevel()
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the empty top level must be removed before the scenario's step; the removal answered {outcome}");
        }

        /// <summary>The database refuses to store anything of this connection until <see cref="StoreEverythingAgain"/>.</summary>
        public void RefuseToStore(string connection) => connectionsTheDatabaseRefuses.Add(ConnectionId(connection));

        public void StoreEverythingAgain() => connectionsTheDatabaseRefuses.Clear();

        /// <summary>
        /// The kind default columns change in the database, as a build one release back writes them after a downgrade,
        /// without this release's code.
        /// </summary>
        public async Task TheOldBuildStores(string connection, KindDefaults defaults)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var id = ConnectionId(connection);
            var fieldIds = context.Set<AdditionalFieldDefinition>().AsNoTracking().Where(field => field.WorkTrackingSystemConnectionId == id)
                .ToDictionary(field => field.DisplayName, field => field.Id);
            await WriteTheKindColumns(context, id, defaults, fieldIds);
        }

        /// <summary>An admin saves the connection with its kind defaults changed, through the connection save.</summary>
        public async Task<ConnectionSaveOutcome> SaveTheConnection(string connection, KindDefaults defaults)
        {
            using var scope = harness.NewScope();
            var saves = scope.ServiceProvider.GetRequiredService<IConnectionSaveService>();
            var handle = await saves.Open(ConnectionId(connection), CancellationToken.None)
                ?? throw new InvalidOperationException($"The connection {connection} cannot be opened for a save.");
            var stored = handle.Connection;
            int? Id(string? field) => field is null ? null : stored.AdditionalFieldDefinitions.Single(definition => definition.DisplayName == field).Id;
            stored.SetParentSourcesDefaultForTeams(ParentSourcesOf(Id(defaults.TeamParentSources)));
            stored.EstimationForTeams = Estimations.Of(defaults.TeamEstimation, Id(defaults.TeamEstimation));
            stored.SetParentSourcesDefaultForPortfolios(ParentSourcesOf(Id(defaults.PortfolioParentSources)));
            stored.EstimationForPortfolios = Estimations.Of(defaults.PortfolioEstimation, Id(defaults.PortfolioEstimation));
            stored.DependencyFieldForPortfolios = Id(defaults.DependencyField);
            stored.SizeEstimateFieldForPortfolios = Id(defaults.SizeEstimateField);
            stored.FeatureOwnerFieldForPortfolios = Id(defaults.FeatureOwnerField);
            return await saves.Commit(handle, stored.ConcurrencyToken, false, CancellationToken.None);
        }

        public async Task<LevelDefaultsRead> ReadTheLevelDefaults(string connection)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Read(ConnectionId(connection), CancellationToken.None);
        }

        public async Task<LevelDefaultsRead> ReadTheLevelDefaultsOf(int connectionId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Read(connectionId, CancellationToken.None);
        }

        /// <summary>Each level of the answer in words, or a refusal to read it when the connection was not found.</summary>
        public async Task<IReadOnlyList<LevelShown>> LevelsShownFor(string connection)
        {
            var read = await ReadTheLevelDefaults(connection);
            if (read is not LevelDefaultsRead.Found found)
            {
                Assert.Fail($"WHAT: the level defaults of {connection} read as {read}. WHY: every stored connection holds its defaults per level, and the read "
                    + "answers each held level. HOW: find the connection and answer one entry per level the organisation holds, leaf first.");
                return [];
            }

            var names = FieldNames(connection);
            string Field(int? id) => id is { } known ? names.GetValueOrDefault(known, $"field {known}") : "none";
            return [.. found.Levels.Select(level => new LevelShown(
                level.Position.Place,
                level.Level,
                string.Join(", ", level.Offered.Order()),
                level.Values.ParentSources is { } list ? ListText(list, Field) : "none",
                EstimationText(level.Values.Estimation, Field),
                Field(level.Values.DependencyFieldId),
                Field(level.Values.SizeEstimateFieldId),
                Field(level.Values.FeatureOwnerFieldId),
                level.Version is not null))];
        }

        /// <summary>What a unit reads, through the unit settings as the unit pages and the refresh pair it with its connection.</summary>
        public async Task<UnitReading> ReadingOf(string name)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var units = services.GetRequiredService<IUnitReader>();
            var settings = services.GetRequiredService<IUnitSettings>();
            var connections = services.GetRequiredService<IConnectionReader>();
            if (units.AllTeams().SingleOrDefault(team => team.Name == name) is { } leafUnit)
            {
                var read = await settings.ReadTeamSettings(leafUnit.Id, CancellationToken.None);
                var team = ((TeamSettingsView.Found)read).Team;
                return ReadingOf(new TeamOnItsConnection(team, connections.Find(team.WorkTrackingSystemConnectionId)!));
            }

            var upperUnit = units.AllPortfolios().Single(portfolio => portfolio.Name == name);
            var upperRead = await settings.ReadPortfolioSettings(upperUnit.Id, CancellationToken.None);
            var portfolio = ((PortfolioSettingsView.Found)upperRead).Portfolio;
            return ReadingOf(new PortfolioOnItsConnection(portfolio, connections.Find(portfolio.WorkTrackingSystemConnectionId)!));
        }

        /// <summary>
        /// What the fetch of a stored unit is when it reads exactly these values: the unit as read, made to own each value
        /// without being saved, on its stored connection. An owned value does not depend on any default, so this is the
        /// fetch the values give.
        /// </summary>
        public async Task<string> FetchWith(UnitPlan unit, IReadOnlyDictionary<SharedSetting, string?> values)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var connection = services.GetRequiredService<IConnectionReader>().Find(ConnectionId(unit.Connection))!;
            var ids = connection.AdditionalFieldDefinitions.ToDictionary(field => field.DisplayName, field => field.Id);
            var owning = unit with { Choices = values.ToDictionary(value => value.Key, value => SettingChoice.Own(value.Value)) };
            var units = services.GetRequiredService<IUnitReader>();
            var settings = services.GetRequiredService<IUnitSettings>();
            if (unit.Level == 1)
            {
                var team = ((TeamSettingsView.Found)await settings.ReadTeamSettings(units.AllTeams().Single(candidate => candidate.Name == unit.Name).Id, CancellationToken.None)).Team;
                TakeTheChoices(team, owning, ids);
                return FetchFingerprint.For(new TeamOnItsConnection(team, connection));
            }

            var portfolio = ((PortfolioSettingsView.Found)await settings.ReadPortfolioSettings(units.AllPortfolios().Single(candidate => candidate.Name == unit.Name).Id, CancellationToken.None)).Portfolio;
            TakeTheChoices(portfolio, owning, ids);
            return FetchFingerprint.For(new PortfolioOnItsConnection(portfolio, connection));
        }

        public int ConnectionId(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IConnectionReader>().All().Single(connection => connection.Name == name).Id;
        }

        public static string ParentSourcesText(string? field) => field is null ? TheTrackersOwnParent : $"{field}, {TheTrackersOwnParent}";

        private async Task StartThePreviousRelease()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>().Where(seeder => seeder is not LevelDefaultsSeeder))
            {
                await seeder.Seed();
            }
        }

        private async Task StoreTheConnectionAsThePreviousReleaseDid(PreviousShapeConnection shape, IEnumerable<string> fields)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(shape.Tracker);
            connection.Name = shape.Name;
            connection.AdditionalFieldDefinitions.Clear();
            foreach (var field in fields.Distinct(StringComparer.Ordinal))
            {
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = field, Reference = $"customfield_{field.Replace(" ", string.Empty, StringComparison.Ordinal)}" });
            }

            var id = await OldSchemaRows.InsertConnectionAsync(context, connection);
            await WriteTheKindColumns(context, id, shape.Defaults, connection.AdditionalFieldDefinitions.ToDictionary(field => field.DisplayName, field => field.Id));
        }

        public async Task StoreUnits(IEnumerable<UnitPlan> plans)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            foreach (var plan in plans)
            {
                var connectionId = context.WorkTrackingSystemConnections.AsNoTracking().Single(connection => connection.Name == plan.Connection).Id;
                var ids = context.Set<AdditionalFieldDefinition>().AsNoTracking().Where(field => field.WorkTrackingSystemConnectionId == connectionId)
                    .ToDictionary(field => field.DisplayName, field => field.Id);
                switch (Build(plan, connectionId, ids))
                {
                    case Team team:
                        context.Teams.Add(team);
                        break;
                    case Portfolio portfolio:
                        context.Portfolios.Add(portfolio);
                        break;
                }

                await context.SaveChangesAsync();
            }
        }

        private static Unit Build(UnitPlan plan, int connectionId, Dictionary<string, int> fieldIds)
        {
            Unit unit = plan.Level == 1
                ? new Team { ThroughputHistory = 30 }
                : new Portfolio();
            unit.Name = plan.Name;
            unit.WorkTrackingSystemConnectionId = connectionId;
            unit.DataRetrievalValue = $"project = {plan.Name.ToUpperInvariant()}";
            unit.WorkItemTypes = plan.Level == 1 ? ["Story", "Bug"] : ["Epic"];
            unit.ToDoStates = [.. ToDo];
            unit.DoingStates = [.. Doing];
            unit.DoneStates = [.. Done];
            if (unit is Portfolio upper && plan.Level > 2)
            {
                upper.PlaceOnUpperLevel(LevelId.FromNumber(plan.Level));
            }

            TakeTheChoices(unit, plan, fieldIds);
            return unit;
        }

        private static void TakeTheChoices(Unit unit, UnitPlan plan, Dictionary<string, int> fieldIds)
        {
            int? Id(string? field) => field is null ? null : fieldIds[field];
            var parentSources = plan.ChoiceFor(SharedSetting.ParentSources);
            if (!parentSources.Follows)
            {
                unit.OwnParentSources(ParentSourcesOf(Id(parentSources.OwnField)) ?? ParentSources.OnlyTheTrackersOwnParent);
            }

            var estimation = plan.ChoiceFor(SharedSetting.Estimation);
            if (!estimation.Follows)
            {
                unit.OwnEstimation(Estimations.Of(estimation.OwnField, Id(estimation.OwnField)));
            }

            if (unit is Portfolio portfolio)
            {
                var dependency = plan.ChoiceFor(SharedSetting.DependencyField);
                if (!dependency.Follows)
                {
                    portfolio.OwnDependencyField(Id(dependency.OwnField));
                }

                var size = plan.ChoiceFor(SharedSetting.SizeEstimateField);
                if (!size.Follows)
                {
                    portfolio.OwnSizeEstimateField(Id(size.OwnField));
                }

                var owner = plan.ChoiceFor(SharedSetting.FeatureOwnerField);
                if (!owner.Follows)
                {
                    portfolio.OwnFeatureOwnerField(Id(owner.OwnField));
                }
            }
        }

        private static ParentSources? ParentSourcesOf(int? fieldId) => fieldId is null ? null : ParentSources.FromTheLegacyField(fieldId);

        // The columns are written as a row of the previous release, by the storage's own conversions, so that nothing of
        // this release takes part in writing them.
        private static async Task WriteTheKindColumns(LighthouseAppContext context, int connectionId, KindDefaults defaults, Dictionary<string, int> fieldIds)
        {
            int? Id(string? field) => field is null ? null : fieldIds[field];
            var shape = new WorkTrackingSystemConnection();
            shape.SetParentSourcesDefaultForTeams(ParentSourcesOf(Id(defaults.TeamParentSources)));
            shape.EstimationForTeams = Estimations.Of(defaults.TeamEstimation, Id(defaults.TeamEstimation));
            shape.SetParentSourcesDefaultForPortfolios(ParentSourcesOf(Id(defaults.PortfolioParentSources)));
            shape.EstimationForPortfolios = Estimations.Of(defaults.PortfolioEstimation, Id(defaults.PortfolioEstimation));
            shape.DependencyFieldForPortfolios = Id(defaults.DependencyField);
            shape.SizeEstimateFieldForPortfolios = Id(defaults.SizeEstimateField);
            shape.FeatureOwnerFieldForPortfolios = Id(defaults.FeatureOwnerField);

            string[] kindColumns =
            [
                nameof(WorkTrackingSystemConnection.ParentSourcesForTeams), nameof(WorkTrackingSystemConnection.ParentOverrideForTeams),
                nameof(WorkTrackingSystemConnection.EstimationFieldForTeams), nameof(WorkTrackingSystemConnection.EstimationUnitForTeams),
                nameof(WorkTrackingSystemConnection.UseNonNumericEstimationForTeams), nameof(WorkTrackingSystemConnection.EstimationCategoryValuesForTeams),
                nameof(WorkTrackingSystemConnection.ParentSourcesForPortfolios), nameof(WorkTrackingSystemConnection.ParentOverrideForPortfolios),
                nameof(WorkTrackingSystemConnection.EstimationFieldForPortfolios), nameof(WorkTrackingSystemConnection.EstimationUnitForPortfolios),
                nameof(WorkTrackingSystemConnection.UseNonNumericEstimationForPortfolios), nameof(WorkTrackingSystemConnection.EstimationCategoryValuesForPortfolios),
                nameof(WorkTrackingSystemConnection.DependencyFieldForPortfolios), nameof(WorkTrackingSystemConnection.SizeEstimateFieldForPortfolios),
                nameof(WorkTrackingSystemConnection.FeatureOwnerFieldForPortfolios),
            ];

            var entityType = context.Model.FindEntityType(typeof(WorkTrackingSystemConnection))!;
            var values = new List<(string Column, object? Value)>();
            foreach (var name in kindColumns)
            {
                var property = entityType.FindProperty(name)!;
                var value = property.PropertyInfo!.GetValue(shape);
                var converter = property.GetTypeMapping().Converter;
                values.Add((property.GetColumnName(), value switch
                {
                    null => null,
                    _ when converter is not null => converter.ConvertToProvider(value),
                    IEnumerable<string> list => JsonSerializer.Serialize(list),
                    _ => value,
                }));
            }

            await context.Database.OpenConnectionAsync();
            try
            {
                await using var command = context.Database.GetDbConnection().CreateCommand();
                command.CommandText = $"UPDATE \"WorkTrackingSystemConnections\" SET {string.Join(", ", values.Select((value, index) => $"\"{value.Column}\" = @p{index}"))} WHERE \"Id\" = @id";
                foreach (var (value, index) in values.Select((value, index) => (value, index)))
                {
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = $"@p{index}";
                    parameter.Value = value.Value ?? DBNull.Value;
                    command.Parameters.Add(parameter);
                }

                var idParameter = command.CreateParameter();
                idParameter.ParameterName = "@id";
                idParameter.Value = connectionId;
                command.Parameters.Add(idParameter);
                await command.ExecuteNonQueryAsync();
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }

        private Dictionary<int, string> FieldNames(string connection)
        {
            using var scope = harness.NewScope();
            var id = ConnectionId(connection);
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<AdditionalFieldDefinition>().AsNoTracking()
                .Where(field => field.WorkTrackingSystemConnectionId == id).ToDictionary(field => field.Id, field => field.DisplayName);
        }

        private static UnitReading ReadingOf(UnitOnItsConnection unit)
        {
            var names = unit.Connection.AdditionalFieldDefinitions.ToDictionary(field => field.Id, field => field.DisplayName);
            string Field(int? id) => id is { } known ? names.GetValueOrDefault(known, $"field {known}") : "none";
            var sources = new List<string>
            {
                $"{SharedSetting.ParentSources} {unit.Unit.ParentOverrideSource}",
                $"{SharedSetting.Estimation} {unit.Unit.EstimationSource}",
            };
            var values = new List<string>
            {
                $"{SharedSetting.ParentSources} {ListText(unit.TheEffectiveParentSources(), Field)}",
                $"{SharedSetting.Estimation} {EstimationText(unit.EffectiveEstimation, Field)}",
            };
            if (unit is PortfolioOnItsConnection portfolio)
            {
                sources.Add($"{SharedSetting.DependencyField} {portfolio.Portfolio.DependencyFieldSource}");
                sources.Add($"{SharedSetting.SizeEstimateField} {portfolio.Portfolio.SizeEstimateFieldSource}");
                sources.Add($"{SharedSetting.FeatureOwnerField} {portfolio.Portfolio.FeatureOwnerFieldSource}");
                values.Add($"{SharedSetting.DependencyField} {Field(portfolio.DependencyOverrideAdditionalFieldDefinitionId)}");
                values.Add($"{SharedSetting.SizeEstimateField} {Field(portfolio.SizeEstimateAdditionalFieldDefinitionId)}");
                values.Add($"{SharedSetting.FeatureOwnerField} {Field(portfolio.FeatureOwnerAdditionalFieldDefinitionId)}");
            }

            return new UnitReading(unit.Unit.Name, sources, values, FetchFingerprint.For(unit));
        }

        private static string ListText(ParentSources list, Func<int?, string> field)
            => string.Join(", ", list.Entries.Select(entry => entry.Kind == ParentSourceKind.TrackerParent ? TheTrackersOwnParent : field(entry.AdditionalFieldDefinitionId)));

        private static string EstimationText(EstimationBundle bundle, Func<int?, string> field)
        {
            if (!bundle.IsSet)
            {
                return "none";
            }

            var name = field(bundle.AdditionalFieldDefinitionId);
            return bundle.UseNonNumericEstimation
                ? $"{name} as {string.Join("/", bundle.CategoryValues)}"
                : $"{name} in {bundle.Unit}";
        }

        /// <summary>The database as it refuses every write that touches a connection it was told to refuse; any other write is stored.</summary>
        private sealed class StoreThatRefusesSomeConnections(IConnectionStore stored, LighthouseAppContext context, IReadOnlySet<int> refused) : IConnectionStore
        {
            public void Add(WorkTrackingSystemConnection connection) => stored.Add(connection);

            public void Update(WorkTrackingSystemConnection connection) => stored.Update(connection);

            public void Remove(int connectionId) => stored.Remove(connectionId);

            public void SignOut(int connectionId) => stored.SignOut(connectionId);

            public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity connection, Guid clientToken) => stored.ApplyConcurrencyTokenForEdit(connection, clientToken);

            public Task SaveChanges()
            {
                var refusedWrite = context.ChangeTracker.Entries()
                    .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                    .FirstOrDefault(entry => refused.Any(id => Concerns(entry, id)));
                return refusedWrite is null
                    ? stored.SaveChanges()
                    : throw new DbUpdateException($"The database refused to store {refusedWrite.Metadata.DisplayName()} of a connection it was told to refuse.");
            }

            private static bool Concerns(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry, int connectionId)
            {
                if (entry.Entity is WorkTrackingSystemConnection connection)
                {
                    return connection.Id == connectionId;
                }

                var ownership = entry.Metadata.FindOwnership();
                return ownership is not null
                    && ownership.PrincipalEntityType.ClrType == typeof(WorkTrackingSystemConnection)
                    && ownership.Properties.Any(property => Equals(entry.Property(property.Name).CurrentValue, connectionId));
            }
        }

        /// <summary>Every warning the installation logs, by its message.</summary>
        private sealed class WarningsSeen : ILoggerProvider
        {
            private readonly List<string> messages = [];

            private readonly Lock gate = new();

            public IReadOnlyList<string> Messages
            {
                get
                {
                    lock (gate)
                    {
                        return [.. messages];
                    }
                }
            }

            public ILogger CreateLogger(string categoryName) => new Seen(this);

            public void Dispose()
            {
                // Nothing to release: the messages are kept for the scenario that reads them.
            }

            private void Note(string message)
            {
                lock (gate)
                {
                    messages.Add(message);
                }
            }

            private sealed class Seen(WarningsSeen warnings) : ILogger
            {
                public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

                public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                {
                    if (IsEnabled(logLevel))
                    {
                        warnings.Note(formatter(state, exception));
                    }
                }
            }
        }
    }
}
