#:project @BACKEND@/Lighthouse.Backend/Lighthouse.Backend.csproj
#:project @BACKEND@/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
#:project @BACKEND@/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
#:package Microsoft.AspNetCore.Mvc.Testing@11.0.0
#:package Testcontainers.PostgreSql@4.17.0
#:property TreatWarningsAsErrors=false
#:property Nullable=enable
#:property PublishAot=false
#:property ValidateExecutableReferencesMatchSelfContained=false

// Shows the data freshness a new installation holds, on a new SQLite database and on a new database of a throwaway
// Postgres server. For each it starts the checkout's backend in this process and prints what GET DataFreshness answers
// for the new installation, after a level is added on top, and after saving 90 on one level and 300 on another and
// starting again.
// Arguments: <work-folder> <result-file> [licence-file]
// Writes one line per observation and a last VERDICT line; exit 0 and "OBSERVED" only when on both databases every
// level of the new installation and the added level hold 240, and the restart keeps the 90 and the 300.
using System.Net.Http.Json;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

const int Expected = 240;
const int Saved = 90;
const int FormerDefault = 300;
const string DataFreshnessRoute = "/api/v1/appsettings/DataFreshness";
const string Rerun = "Rerun with: bash Scripts/examine/bin/new-installation-freshness-show (build it first with bash Scripts/examine/build-examine-commands).";

var workDir = args[0];
var report = new Report(args[1]);
var licence = args.Length > 2 && File.Exists(args[2]) ? args[2] : null;
Directory.CreateDirectory(workDir);

Environment.SetEnvironmentVariable("Encryption__StartEvenIfNothingStoredCanBeRead", "true");
Environment.SetEnvironmentVariable("Serilog__WriteTo__0__Args__path", Path.Combine(workDir, "logs", "log-.txt"));
Environment.SetEnvironmentVariable("RateLimits__Enabled", "false");
Environment.SetEnvironmentVariable("Lighthouse__TimeZone", "UTC");

if (licence is null)
{
    report.Line("VERDICT: NOT OBSERVED, no premium licence file was found, so no level can be added on top. "
        + "Copy valid_not_expired_license.json into Lighthouse.Backend.Tests/Modules/Licensing. " + Rerun);
    return 2;
}

var differences = new List<string>();
try
{
    await Observe("SQLite", "sqlite", $"Data Source={Path.Combine(workDir, "LighthouseAppContext.db")}");

    await using var server = new PostgreSqlBuilder("postgres:19-trixie").Build();
    await server.StartAsync();
    await Observe("Postgres", "postgres", server.GetConnectionString());
}
catch (Exception failure)
{
    report.Line($"VERDICT: NOT OBSERVED, the probe failed: {failure.Message} Check that Docker runs. {Rerun}");
    return 1;
}

report.Line(differences.Count == 0
    ? $"VERDICT: OBSERVED, on both databases a new installation and a level added later start at {Expected} minutes and a saved value stays"
    : $"VERDICT: NOT OBSERVED, {string.Join("; ", differences)}. {Rerun}");
return differences.Count == 0 ? 0 : 1;

async Task Observe(string database, string provider, string connectionString)
{
    Environment.SetEnvironmentVariable("Database__Provider", provider);
    Environment.SetEnvironmentVariable("Database__ConnectionString", connectionString);
    Environment.SetEnvironmentVariable("Encryption__KeyStorePath", Path.Combine(workDir, $"keys-{provider}"));

    var host = await Start();
    var ofTheNewInstallation = await ValuesOf(host);
    Print($"{database}, new installation", ofTheNewInstallation);
    Expect($"{database}: a new installation", ofTheNewInstallation, ofTheNewInstallation.ToDictionary(value => value.Key, _ => Expected));

    await ImportLicence(host, licence);
    await AddALevelOnTop(host);
    var withTheAddedLevel = await ValuesOf(host);
    var added = withTheAddedLevel.Keys.Except(ofTheNewInstallation.Keys).Single();
    Print($"{database}, level added on top", withTheAddedLevel);
    Expect($"{database}: after adding a level", withTheAddedLevel, new SortedDictionary<int, int>(ofTheNewInstallation) { [added] = Expected });

    var lowered = ofTheNewInstallation.Keys.First();
    var raised = ofTheNewInstallation.Keys.Last();
    await Save(host, lowered, Saved);
    await Save(host, raised, FormerDefault);
    await host.DisposeAsync();
    host = await Start();
    var storedValues = await ValuesOf(host);
    Print($"{database}, after saving {Saved} on level {lowered} and {FormerDefault} on level {raised} and starting again", storedValues);
    Expect($"{database}: after the restart", storedValues, new SortedDictionary<int, int>(withTheAddedLevel) { [lowered] = Saved, [raised] = FormerDefault });
    await host.DisposeAsync();
}

void Print(string what, SortedDictionary<int, int> values)
    => report.Line($"{what}: {Describe(values)}");

void Expect(string what, SortedDictionary<int, int> values, IDictionary<int, int> expected)
{
    if (values.Count == 0 || !values.SequenceEqual(expected))
    {
        differences.Add($"{what} answered {Describe(values)}");
    }
}

static string Describe(SortedDictionary<int, int> values)
    => string.Join(", ", values.Select(value => $"level {value.Key} = {value.Value} minutes"));

static async Task<WebApplicationFactory<Lighthouse.Backend.Program>> Start()
{
    var started = new WebApplicationFactory<Lighthouse.Backend.Program>();
    using var client = started.CreateClient();
    await client.GetAsync("/api/v1/update/status");
    return started;
}

static async Task<SortedDictionary<int, int>> ValuesOf(WebApplicationFactory<Lighthouse.Backend.Program> host)
{
    using var client = host.CreateClient();
    var values = await client.GetFromJsonAsync<List<Freshness>>(DataFreshnessRoute) ?? [];
    return new SortedDictionary<int, int>(values.ToDictionary(value => value.LevelId, value => value.MaxAgeMinutes));
}

static async Task Save(WebApplicationFactory<Lighthouse.Backend.Program> host, int level, int minutes)
{
    using var client = host.CreateClient();
    var saved = await client.PutAsJsonAsync(DataFreshnessRoute, new Freshness(level, minutes));
    saved.EnsureSuccessStatusCode();
}

async Task ImportLicence(WebApplicationFactory<Lighthouse.Backend.Program> host, string file)
{
    using var client = host.CreateClient();
    using var form = new MultipartFormDataContent();
    form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(file)), "file", "licence.json");
    var imported = await client.PostAsync("/api/v1/license/import", form);
    report.Line($"licence: premium licence imported ({(int)imported.StatusCode})");
}

static async Task AddALevelOnTop(WebApplicationFactory<Lighthouse.Backend.Program> host)
{
    using var scope = host.Services.CreateScope();
    var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Initiative", "Initiatives"));
    if (outcome is not LevelWriteOutcome.Done)
    {
        throw new InvalidOperationException($"adding a level on top answered {outcome}");
    }
}

public sealed record Freshness(int LevelId, int MaxAgeMinutes);

public sealed class Report(string path)
{
    public void Line(string text)
    {
        Console.WriteLine(text);
        File.AppendAllText(path, text + "\n");
    }
}
