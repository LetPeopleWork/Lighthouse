#:project @BACKEND@/Lighthouse.Backend/Lighthouse.Backend.csproj
#:project @BACKEND@/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
#:project @BACKEND@/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
#:package Microsoft.AspNetCore.Mvc.Testing@11.0.0
#:property TreatWarningsAsErrors=false
#:property Nullable=enable
#:property PublishAot=false
#:property ValidateExecutableReferencesMatchSelfContained=false

// Shows that the upgrade to defaults per level changes nothing a unit reads. It starts the checkout's backend in this
// process on a database of its own, stores a connection the way the previous release kept it (one default per kind of
// unit, no default per level) with units on levels 1 to 3 that follow or own every setting, and prints what each unit
// read by the previous rule. It restarts the backend, so the start-up steps run, prints each level's defaults and what
// each unit reads now, adds a level on top, restarts again and prints that level's defaults.
// Arguments: <work-folder> <result-file> [licence-file]
// Writes one line per observation and a last VERDICT line; exit 0 and "UNCHANGED" only when every unit reads what it
// read before (a follower on level 3 reads no dependency, size estimate or feature owner field, because level 3 does not
// offer them) and the level added later holds no defaults.
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var workDir = args[0];
var report = new Report(args[1]);
var licence = args.Length > 2 && File.Exists(args[2]) ? args[2] : null;
Directory.CreateDirectory(workDir);

Environment.SetEnvironmentVariable("Database__Provider", "sqlite");
Environment.SetEnvironmentVariable("Database__ConnectionString", $"Data Source={Path.Combine(workDir, "LighthouseAppContext.db")}");
Environment.SetEnvironmentVariable("Encryption__KeyStorePath", Path.Combine(workDir, "keys"));
Environment.SetEnvironmentVariable("Encryption__StartEvenIfNothingStoredCanBeRead", "true");
Environment.SetEnvironmentVariable("Serilog__WriteTo__0__Args__path", Path.Combine(workDir, "logs", "log-.txt"));
Environment.SetEnvironmentVariable("RateLimits__Enabled", "false");
Environment.SetEnvironmentVariable("Lighthouse__TimeZone", "UTC");

const string Rerun = "Rerun with: bash Scripts/examine/bin/level-defaults-upgrade-show (build it first with bash Scripts/examine/build-examine-commands).";

if (licence is null)
{
    report.Verdict(false, "no premium licence file was found, so no level can be added on top and levels 3 and up cannot be shown. "
        + "Copy valid_not_expired_license.json into Lighthouse.Backend.Tests/Modules/Licensing. " + Rerun);
    return 2;
}

var factory = await Start();
await ImportLicence(factory, licence);
var connectionId = await StoreThePreviousRelease(factory);
var before = await ReadByThePreviousRule(factory, connectionId);
foreach (var unit in before)
{
    report.Line($"before the upgrade: {unit}");
}

await factory.DisposeAsync();
factory = await Start();
report.Line("restarted: the start-up steps ran");

var levels = await LevelsOf(factory, connectionId);
foreach (var level in levels.Levels)
{
    report.Line($"level defaults: {Describe(level)}");
}

var differences = new List<string>();
foreach (var expected in before)
{
    var now = await ReadNow(factory, connectionId, expected.Name);
    report.Line($"after the upgrade: {now}");
    var kept = expected.AsTheUpgradeKeepsIt();
    if (now != kept)
    {
        differences.Add($"{expected.Name} reads {now}, expected {kept}");
    }
}

await AddALevelOnTop(factory);
await factory.DisposeAsync();
factory = await Start();
var added = (await LevelsOf(factory, connectionId)).Levels[^1];
report.Line($"level added after the upgrade, after another restart: {Describe(added)}");
if (added.Version is not null || !added.Values.Equals(LevelDefaults.Empty))
{
    differences.Add($"the level added after the upgrade holds defaults: {Describe(added)}");
}

await factory.DisposeAsync();
report.Line(differences.Count == 0
    ? "VERDICT: UNCHANGED, every unit reads what it read before the upgrade and the level added later holds no defaults"
    : $"VERDICT: CHANGED, {string.Join("; ", differences)}. {Rerun}");
return differences.Count == 0 ? 0 : 1;

static async Task<WebApplicationFactory<Lighthouse.Backend.Program>> Start()
{
    var started = new WebApplicationFactory<Lighthouse.Backend.Program>();
    using var client = started.CreateClient();
    await client.GetAsync("/api/v1/update/status");
    return started;
}

async Task ImportLicence(WebApplicationFactory<Lighthouse.Backend.Program> host, string file)
{
    using var client = host.CreateClient();
    using var form = new MultipartFormDataContent();
    form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(file)), "file", "licence.json");
    var imported = await client.PostAsync("/api/v1/license/import", form);
    report.Line($"licence: premium licence imported ({(int)imported.StatusCode})");
}

static async Task<int> StoreThePreviousRelease(WebApplicationFactory<Lighthouse.Backend.Program> host)
{
    using (var scope = host.Services.CreateScope())
    {
        var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Initiative", "Initiatives"));
        if (outcome is not LevelWriteOutcome.Done)
        {
            throw new InvalidOperationException($"adding level 3 answered {outcome}");
        }
    }

    using var storing = host.Services.CreateScope();
    var context = storing.ServiceProvider.GetRequiredService<LighthouseAppContext>();
    var connection = new WorkTrackingSystemConnection { Name = "Previous release", WorkTrackingSystem = WorkTrackingSystems.Jira };
    foreach (var name in new[] { "Parent Link", "Epic Link", "Story Points", "Size", "Depends On", "Feature Size", "Owning Team", "Own Field" })
    {
        connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = name, Reference = $"customfield_{name.Replace(" ", string.Empty)}" });
    }

    context.WorkTrackingSystemConnections.Add(connection);
    await context.SaveChangesAsync();
    int Field(string name) => connection.AdditionalFieldDefinitions.Single(field => field.DisplayName == name).Id;

    // The previous release kept one default per kind of unit and none per level, so the level rows this release writes
    // beside the kind defaults are dropped before the connection is stored.
    connection.SetParentSourcesDefaultForTeams(ParentSources.FromTheLegacyField(Field("Parent Link")));
    connection.EstimationForTeams = new EstimationBundle(Field("Story Points"), "points", false, []);
    connection.SetParentSourcesDefaultForPortfolios(ParentSources.FromTheLegacyField(Field("Epic Link")));
    connection.EstimationForPortfolios = new EstimationBundle(Field("Size"), null, true, ["S", "M", "L"]);
    connection.DependencyFieldForPortfolios = Field("Depends On");
    connection.SizeEstimateFieldForPortfolios = Field("Feature Size");
    connection.FeatureOwnerFieldForPortfolios = Field("Owning Team");
    connection.ForgetEveryLevelsDefaults();
    await context.SaveChangesAsync();

    foreach (var (name, level, owns) in new[] { ("Payments", 1, false), ("Platform", 1, true), ("Checkout", 2, false), ("Roadmap", 2, true), ("Digital", 3, false), ("Growth", 3, true) })
    {
        Unit unit = level == 1 ? new Team { ThroughputHistory = 30 } : new Portfolio();
        unit.Name = name;
        unit.WorkTrackingSystemConnectionId = connection.Id;
        unit.DataRetrievalValue = $"project = {name.ToUpperInvariant()}";
        unit.WorkItemTypes = level == 1 ? ["Story", "Bug"] : ["Epic"];
        unit.ToDoStates = ["To Do"];
        unit.DoingStates = ["In Progress"];
        unit.DoneStates = ["Done"];
        if (unit is Portfolio upper && level > 2)
        {
            upper.PlaceOnUpperLevel(LevelId.FromNumber(level));
        }

        if (owns)
        {
            unit.OwnParentSources(ParentSources.FromTheLegacyField(Field("Own Field")));
            unit.OwnEstimation(new EstimationBundle(Field("Own Field"), "days", false, []));
            if (unit is Portfolio owner)
            {
                owner.OwnDependencyField(Field("Own Field"));
                owner.OwnSizeEstimateField(Field("Own Field"));
                owner.OwnFeatureOwnerField(Field("Own Field"));
            }
        }

        context.Add(unit);
        await context.SaveChangesAsync();
    }

    return connection.Id;
}

// What a unit read before the upgrade: its own value, or the default its kind kept on the connection.
static async Task<List<Reading>> ReadByThePreviousRule(WebApplicationFactory<Lighthouse.Backend.Program> host, int connectionId)
{
    using var scope = host.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
    var connection = await context.WorkTrackingSystemConnections.Include(stored => stored.AdditionalFieldDefinitions).AsNoTracking().SingleAsync(stored => stored.Id == connectionId);
    var readings = new List<Reading>();
    foreach (var team in await context.Teams.AsNoTracking().Where(team => team.WorkTrackingSystemConnectionId == connectionId).OrderBy(team => team.Id).ToListAsync())
    {
        readings.Add(new Reading(team.Name, 1, team.ParentSourcesWith(connection.ParentSourcesForTeams).ToStoredText(), Text(team.EstimationWith(connection.EstimationForTeams)), null, null, null, connection));
    }

    foreach (var portfolio in await context.Portfolios.AsNoTracking().Where(portfolio => portfolio.WorkTrackingSystemConnectionId == connectionId).OrderBy(portfolio => portfolio.Id).ToListAsync())
    {
        readings.Add(new Reading(
            portfolio.Name,
            portfolio.LevelId,
            portfolio.ParentSourcesWith(connection.ParentSourcesForPortfolios).ToStoredText(),
            Text(portfolio.EstimationWith(connection.EstimationForPortfolios)),
            portfolio.DependencyFieldWith(connection.DependencyFieldForPortfolios),
            portfolio.SizeEstimateFieldWith(connection.SizeEstimateFieldForPortfolios),
            portfolio.FeatureOwnerFieldWith(connection.FeatureOwnerFieldForPortfolios),
            connection) { Follows = portfolio.DependencyFieldSource == SettingSource.ConnectionDefault });
    }

    return readings;
}

// What a unit reads now, through the unit settings and its connection, as the unit pages and the refresh read it.
static async Task<Reading> ReadNow(WebApplicationFactory<Lighthouse.Backend.Program> host, int connectionId, string name)
{
    using var scope = host.Services.CreateScope();
    var services = scope.ServiceProvider;
    var settings = services.GetRequiredService<IUnitSettings>();
    var connection = services.GetRequiredService<IConnectionReader>().Find(connectionId)!;
    var context = services.GetRequiredService<LighthouseAppContext>();
    if (await context.Teams.AsNoTracking().SingleOrDefaultAsync(team => team.Name == name) is { } stored)
    {
        var team = ((TeamSettingsView.Found)await settings.ReadTeamSettings(stored.Id, CancellationToken.None)).Team;
        var onIt = new TeamOnItsConnection(team, connection);
        return new Reading(name, 1, onIt.TheEffectiveParentSources().ToStoredText(), Text(onIt.EffectiveEstimation), null, null, null, connection);
    }

    var id = await context.Portfolios.AsNoTracking().Where(portfolio => portfolio.Name == name).Select(portfolio => portfolio.Id).SingleAsync();
    var portfolio = ((PortfolioSettingsView.Found)await settings.ReadPortfolioSettings(id, CancellationToken.None)).Portfolio;
    var upper = new PortfolioOnItsConnection(portfolio, connection);
    return new Reading(name, portfolio.LevelId, upper.TheEffectiveParentSources().ToStoredText(), Text(upper.EffectiveEstimation),
        upper.DependencyOverrideAdditionalFieldDefinitionId, upper.SizeEstimateAdditionalFieldDefinitionId, upper.FeatureOwnerAdditionalFieldDefinitionId, connection)
    { Follows = portfolio.DependencyFieldSource == SettingSource.ConnectionDefault };
}

static async Task<LevelDefaultsRead.Found> LevelsOf(WebApplicationFactory<Lighthouse.Backend.Program> host, int connectionId)
{
    using var scope = host.Services.CreateScope();
    var read = await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Read(connectionId, CancellationToken.None);
    return read as LevelDefaultsRead.Found ?? throw new InvalidOperationException($"reading the level defaults of connection {connectionId} answered {read}");
}

static async Task AddALevelOnTop(WebApplicationFactory<Lighthouse.Backend.Program> host)
{
    using var scope = host.Services.CreateScope();
    var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Value Stream", "Value Streams", "Theme", "Themes"));
    if (outcome is not LevelWriteOutcome.Done)
    {
        throw new InvalidOperationException($"adding a level on top answered {outcome}");
    }
}

static string Describe(LevelDefaultsOnLevel level)
    => $"level {level.Level.ToNumber()} on {level.Position}: offers [{string.Join(", ", level.Offered.Order())}], parent sources {level.Values.ParentSources?.ToStoredText() ?? "none"}, "
        + $"estimation {Text(level.Values.Estimation)}, dependency {level.Values.DependencyFieldId?.ToString() ?? "none"}, size {level.Values.SizeEstimateFieldId?.ToString() ?? "none"}, "
        + $"owner {level.Values.FeatureOwnerFieldId?.ToString() ?? "none"}, {(level.Version is null ? "not stored" : "stored")}";

static string Text(EstimationBundle bundle)
    => bundle.IsSet ? $"field {bundle.AdditionalFieldDefinitionId} {(bundle.UseNonNumericEstimation ? string.Join("/", bundle.CategoryValues) : bundle.Unit)}" : "none";

public sealed record Reading(string Name, int Level, string ParentSources, string Estimation, int? DependencyField, int? SizeEstimateField, int? FeatureOwnerField, WorkTrackingSystemConnection Connection)
{
    public bool Follows { get; init; }

    // A follower above the level right above the leaf reads no field setting: its level does not offer one.
    public Reading AsTheUpgradeKeepsIt()
        => Level >= 3 && Follows ? this with { DependencyField = null, SizeEstimateField = null, FeatureOwnerField = null } : this;

    public bool Equals(Reading? other)
        => other is not null && (Name, Level, ParentSources, Estimation, DependencyField, SizeEstimateField, FeatureOwnerField) == (other.Name, other.Level, other.ParentSources, other.Estimation, other.DependencyField, other.SizeEstimateField, other.FeatureOwnerField);

    public override int GetHashCode() => HashCode.Combine(Name, Level, ParentSources, Estimation);

    public override string ToString()
        => $"{Name} on level {Level}: parent sources {ParentSources}, estimation {Estimation}, dependency {Named(DependencyField)}, size {Named(SizeEstimateField)}, owner {Named(FeatureOwnerField)}";

    private string Named(int? field) => field is { } id ? Connection.DisplayNameOfField(id) ?? $"field {id}" : "none";
}

public sealed class Report(string path)
{
    public void Line(string text)
    {
        Console.WriteLine(text);
        File.AppendAllText(path, text + "\n");
    }

    public void Verdict(bool observed, string why) =>
        Line($"VERDICT: {(observed ? "UNCHANGED" : "CHANGED")}, {why}");
}
