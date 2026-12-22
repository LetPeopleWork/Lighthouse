#:project @BACKEND@/Lighthouse.Backend/Lighthouse.Backend.csproj
#:project @BACKEND@/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
#:project @BACKEND@/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
#:package Microsoft.AspNetCore.Mvc.Testing@11.0.0
#:property TreatWarningsAsErrors=false
#:property Nullable=enable
#:property PublishAot=false
#:property ValidateExecutableReferencesMatchSelfContained=false

// Shows, through the public API on a fresh database with no demo data and no licence, how an admin edits a connection's
// Additional Fields on their own: (1) a read answers the list and the version, (2) a save is answered 200 and shows
// afterwards, (3) a save on an outdated version is answered 409 and stores nothing, (4) a second field of the admin's own
// is refused for the free plan with 403, (5) fields a tracker does not accept are answered 400 and not stored, and
// (6) a connection that does not exist is answered 404. Then how one level's write-back mappings are edited on their own:
// (7) without a licence adding one is answered 403 and stores nothing, (8) with one, each level's save shows and keeps the
// other level's mappings, (9) a save on an outdated version is answered 409, (10) a field the connection does not hold is
// answered 400, (11) a connection save without the mapping list keeps the mappings, and (12) with the licence removed again
// a save that only removes is accepted. Last, on demo data with a licence, (13) a forecast is run for a unit on level 2 and
// one on level 3 that then holds the same items, with only the write to the tracker replaced by a recorder: level 2 sends values
// and level 3 sends none.
// Arguments: <work-folder> <result-file> <licence-file>
// Writes one line per observation and a last VERDICT line to the result file; exit 0 only when all thirteen are observed.
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var workDir = args[0];
var report = new Report(args[1]);
Directory.CreateDirectory(workDir);

Environment.SetEnvironmentVariable("Authentication__Enabled", "false");
Environment.SetEnvironmentVariable("Database__Provider", "sqlite");
Environment.SetEnvironmentVariable("Database__ConnectionString", $"Data Source={Path.Combine(workDir, "LighthouseAppContext.db")}");
Environment.SetEnvironmentVariable("Encryption__KeyStorePath", Path.Combine(workDir, "keys"));
Environment.SetEnvironmentVariable("Encryption__StartEvenIfNothingStoredCanBeRead", "true");
Environment.SetEnvironmentVariable("Serilog__WriteTo__0__Args__path", Path.Combine(workDir, "logs", "log-.txt"));
Environment.SetEnvironmentVariable("RateLimits__Enabled", "false");
Environment.SetEnvironmentVariable("Lighthouse__TimeZone", "UTC");

const string Rerun = "Rerun with: bash Scripts/examine/bin/additional-fields-edit-show (build it first with bash Scripts/examine/build-examine-commands).";

var sent = new SentToTheTracker();
await using var factory = new WebApplicationFactory<Lighthouse.Backend.Program>()
    .WithWebHostBuilder(host => host.ConfigureTestServices(services => services.AddSingleton<IWriteBackService>(sent)));
var client = factory.CreateClient();
client.Timeout = TimeSpan.FromMinutes(2);

try
{
    await client.GetStringAsync("/api/v1/update/status");
    var csv = await AddConnection("Csv", "additional fields: CSV");

    var first = await Fields(csv);
    var readSeen = Names(first) == "" && Version(first) != null;
    report.Line($"(1) the read answered fields [{Names(first)}] and version {Version(first) ?? "none"} {(readSeen ? "as expected" : "EXPECTED an empty list and a version")}");

    var saved = await Put(csv, Save(Version(first), Field(0, "Story Points", "points")));
    var after = await Fields(csv);
    var saveSeen = saved.Status == HttpStatusCode.OK && Names(after) == "Story Points";
    report.Line($"(2) adding a field answered {(int)saved.Status}; the connection now holds [{Names(after)}] {(saveSeen ? "as saved" : $"EXPECTED 200 and Story Points, got {saved.Body}")}");

    var stale = await Put(csv, Save(Guid.NewGuid().ToString()));
    var staleSeen = stale.Status == HttpStatusCode.Conflict && Names(await Fields(csv)) == "Story Points";
    report.Line($"(3) a save on an outdated version answered {(int)stale.Status} {stale.Body}; the list is [{Names(await Fields(csv))}]");

    var kept = after["fields"]![0]!.DeepClone();
    var second = await Put(csv, Save(Version(after), kept, Field(0, "Team", "team")));
    var licenceSeen = second.Status == HttpStatusCode.Forbidden && Names(await Fields(csv)) == "Story Points";
    report.Line($"(4) adding a second field on the free plan answered {(int)second.Status}; the list is [{Names(await Fields(csv))}]");

    var jira = await AddConnection("Jira", "additional fields: Jira with no server");
    var untracked = await Fields(jira);
    var before = Names(untracked);
    var fields = untracked["fields"]!.AsArray().Select(each => each!.DeepClone()).Append(Field(0, "Caused by", "causedby")).ToArray();
    var refused = await Put(jira, Save(Version(untracked), fields));
    var refusedSeen = refused.Status == HttpStatusCode.BadRequest && refused.Body.Contains("additional-fields-not-accepted", StringComparison.Ordinal) && Names(await Fields(jira)) == before;
    report.Line($"(5) a field the tracker cannot confirm answered {(int)refused.Status} {refused.Body}; the list {(Names(await Fields(jira)) == before ? "is unchanged" : "CHANGED")}");

    var missing = await client.GetAsync("/api/v1/worktrackingsystemconnections/987654/additional-fields");
    var missingSeen = missing.StatusCode == HttpStatusCode.NotFound;
    report.Line($"(6) a read of connection 987654 answered {(int)missing.StatusCode}");

    var writeBackSeen = await ObserveWriteBack(csv);

    var levelsSeen = await ObserveWhichLevelWritesBack();

    var observed = readSeen && saveSeen && staleSeen && licenceSeen && refusedSeen && missingSeen && writeBackSeen && levelsSeen;
    report.Verdict(observed, observed
        ? "the fields and each level's write-back are read and saved on their own, every refused save stores nothing, and a unit on level 3 sends nothing to the tracker while one on level 2 does"
        : "at least one observation failed; the lines above say which. " + Rerun);
    return observed ? 0 : 1;
}
catch (Exception failure)
{
    report.Verdict(false, $"the run stopped: {failure.GetBaseException().Message}. Nothing after this point was observed, so no observation can be trusted. " +
        "Check that the backend starts from the checkout; " + Rerun);
    return 1;
}

async Task<bool> ObserveWriteBack(int connection)
{
    var field = (await Fields(connection))["fields"]!.AsArray().First(each => each!["isPredefined"]?.GetValue<bool>() != true)!["id"]!.GetValue<int>();

    var unlicensed = await PutMappings(connection, "Team", Version(await Mappings(connection)), Mapping(field));
    var unlicensedSeen = unlicensed.Status == HttpStatusCode.Forbidden && Held(await Mappings(connection)) == "";
    report.Line($"(7) adding a write-back mapping without a licence answered {(int)unlicensed.Status}; the connection holds [{Held(await Mappings(connection))}]");

    using (var form = new MultipartFormDataContent())
    {
        form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(args[2])), "file", "licence.json");
        var imported = await client.PostAsync("/api/v1/license/import", form);
        report.Line($"licence: premium licence imported ({(int)imported.StatusCode})");
    }

    var teams = await PutMappings(connection, "Team", Version(await Mappings(connection)), Mapping(field));
    var portfolios = await PutMappings(connection, "Portfolio", Version(await Mappings(connection)), Mapping(field));
    const string both = "Portfolio,Team";
    var bothSeen = teams.Status == HttpStatusCode.OK && portfolios.Status == HttpStatusCode.OK && Held(await Mappings(connection)) == both;
    report.Line($"(8) saving the Team level answered {(int)teams.Status} and the level above {(int)portfolios.Status}; mappings are held for [{Held(await Mappings(connection))}]");

    var stale = await PutMappings(connection, "Team", Guid.NewGuid().ToString());
    var staleSeen = stale.Status == HttpStatusCode.Conflict && Held(await Mappings(connection)) == both;
    report.Line($"(9) a write-back save on an outdated version answered {(int)stale.Status}; mappings are held for [{Held(await Mappings(connection))}]");

    var unknown = await PutMappings(connection, "Team", Version(await Mappings(connection)), Mapping(987654));
    var unknownSeen = unknown.Status == HttpStatusCode.BadRequest && Held(await Mappings(connection)) == both;
    report.Line($"(10) a mapping onto field 987654 answered {(int)unknown.Status} {unknown.Body}");

    var whole = JsonNode.Parse(await client.GetStringAsync($"/api/v1/worktrackingsystemconnections/{connection}"))!.AsObject();
    whole.Remove("writeBackMappingDefinitions");
    whole.Remove("additionalFieldDefinitions");
    using var wholeBody = new StringContent(whole.ToJsonString(), Encoding.UTF8, "application/json");
    var renamed = await client.PutAsync($"/api/v1/worktrackingsystemconnections/{connection}?startUpdates=false", wholeBody);
    var keptSeen = renamed.StatusCode == HttpStatusCode.OK && Held(await Mappings(connection)) == both;
    report.Line($"(11) a connection save without the mapping list answered {(int)renamed.StatusCode}; mappings are held for [{Held(await Mappings(connection))}]");

    await client.DeleteAsync("/api/v1/license");
    var removed = await PutMappings(connection, "Team", Version(await Mappings(connection)));
    var removedSeen = removed.Status == HttpStatusCode.OK && Held(await Mappings(connection)) == "Portfolio";
    report.Line($"(12) removing the Team mapping with the licence removed answered {(int)removed.Status}; mappings are held for [{Held(await Mappings(connection))}]");

    return unlicensedSeen && bothSeen && staleSeen && unknownSeen && keptSeen && removedSeen;
}

async Task ImportLicence()
{
    using var form = new MultipartFormDataContent();
    form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(args[2])), "file", "licence.json");
    var imported = await client.PostAsync("/api/v1/license/import", form);
    report.Line($"licence: premium licence imported ({(int)imported.StatusCode})");
}

async Task<bool> ObserveWhichLevelWritesBack()
{
    await ImportLicence();
    var scenario = JsonNode.Parse(await client.GetStringAsync("/api/v1/demo/scenarios"))!.AsArray()
        .First(each => each!["numberOfPortfolios"]?.GetValue<int>() != 0)!["id"]!.ToString();
    var loaded = await client.PostAsync($"/api/v1/demo/scenarios/{scenario}/load", null);
    report.Line($"demo data: scenario {scenario} loaded ({(int)loaded.StatusCode})");
    await UntilQuiet();

    int levelTwo, connection;
    using (var scope = factory.Services.CreateScope())
    {
        var demo = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios
            .Where(unit => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Any(item => item.HolderUnitId == unit.Id))
            .OrderBy(unit => unit.Id).FirstAsync();
        (levelTwo, connection) = (demo.Id, demo.WorkTrackingSystemConnectionId);
    }

    var fields = await Fields(connection);
    var withTarget = fields["fields"]!.AsArray().Select(each => each!.DeepClone()).Append(Field(0, "Forecast Date", "forecastdate")).ToArray();
    var added = await Put(connection, Save(Version(fields), withTarget));
    var field = (await Fields(connection))["fields"]!.AsArray().First(each => each!["displayName"]!.GetValue<string>() == "Forecast Date")!["id"]!.GetValue<int>();
    var mapping = new JsonObject { ["id"] = 0, ["valueSource"] = "ForecastPercentile85", ["additionalFieldDefinitionId"] = field, ["targetValueType"] = "Date" };
    var mapped = await PutMappings(connection, "Portfolio", Version(await Mappings(connection)), mapping);
    report.Line($"set-up: target field added ({(int)added.Status}), forecast mapping saved under the Portfolio level ({(int)mapped.Status})");

    var fromTwo = await ForecastAndRecord(levelTwo);
    var levelThree = await HandTheItemsToANewUnitOnLevelThree(levelTwo);
    await UntilQuiet();
    var fromThree = await ForecastAndRecord(levelThree);
    report.Line($"(13) a forecast of the unit on level 2 would send {fromTwo.Count} value(s): [{string.Join("; ", fromTwo.Take(3))}{(fromTwo.Count > 3 ? "; ..." : "")}]; "
        + $"a forecast of a unit on level 3 holding the same items would send {fromThree.Count}: [{string.Join("; ", fromThree.Take(3))}]");

    return fromTwo.Count > 0 && fromThree.Count == 0;
}

async Task<int> HandTheItemsToANewUnitOnLevelThree(int unitId)
{
    using var scope = factory.Services.CreateScope();
    var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
        .AddLevelOnTop(new LevelNames("Program", "Programs", "Initiative", "Initiatives"));

    var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
    var levelTwo = await context.Portfolios.SingleAsync(unit => unit.Id == unitId);
    var levelThree = new Portfolio { Name = "Unit on level 3", WorkTrackingSystemConnectionId = levelTwo.WorkTrackingSystemConnectionId };
    levelThree.PlaceOnUpperLevel(LevelId.FromNumber(3));
    context.Portfolios.Add(levelThree);
    await context.SaveChangesAsync();

    var items = await context.Features.Include(item => item.UpperUnits).Where(item => item.HolderUnitId == unitId).ToListAsync();
    foreach (var item in items)
    {
        item.IsNoLongerHeldBy(levelTwo);
        item.IsHeldBy(levelThree);
        context.Entry(item).Property(held => held.HolderUnitId).CurrentValue = levelThree.Id;
        context.Entry(item).Property("HolderLevelId").CurrentValue = levelThree.LevelId;
    }

    await context.SaveChangesAsync();
    report.Line($"set-up: a level added on top ({outcome.GetType().Name}); unit {levelThree.Id} on it now holds the {items.Count} items of unit {unitId}");

    return levelThree.Id;
}

async Task<List<string>> ForecastAndRecord(int unitId)
{
    sent.Updates.Clear();
    var asked = await client.PostAsync($"/api/v1/forecast/update/{unitId}", null);
    await UntilQuiet();
    var rows = JsonNode.Parse(await client.GetStringAsync("/api/v1/systeminfo/refreshlog"))!.AsArray()
        .Count(row => row!["entityId"]!.GetValue<int>() == unitId && row["type"]!.ToString().Contains("Forecast", StringComparison.OrdinalIgnoreCase));
    report.Line($"forecast of unit {unitId} requested ({(int)asked.StatusCode}); the refresh history holds {rows} forecast row(s) for it");
    if (rows == 0)
    {
        throw new InvalidOperationException($"no forecast ran for unit {unitId}, so what it would send cannot be observed");
    }

    return [.. sent.Updates.Select(update => $"{update.WorkItemId} {update.TargetFieldReference}={update.Value}")];
}

// A forecast held for its Teams joins the queue only once they are done, so one quiet answer is not enough.
async Task UntilQuiet()
{
    var quiet = 0;
    for (var attempt = 0; quiet < 5; attempt++)
    {
        if (attempt > 600)
        {
            throw new InvalidOperationException("the updates did not finish within five minutes");
        }

        await Task.Delay(500);
        var status = JsonNode.Parse(await client.GetStringAsync("/api/v1/update/status"))!;
        quiet = status["hasActiveUpdates"]!.GetValue<bool>() ? 0 : quiet + 1;
    }
}

async Task<JsonObject> Mappings(int id)
    => JsonNode.Parse(await client.GetStringAsync($"/api/v1/worktrackingsystemconnections/{id}/write-back-mappings"))!.AsObject();

async Task<(HttpStatusCode Status, string Body)> PutMappings(int id, string level, string? version, params JsonNode[] mappings)
{
    var body = new JsonObject { ["mappings"] = new JsonArray(mappings), ["concurrencyToken"] = version };
    using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    var answer = await client.PutAsync($"/api/v1/worktrackingsystemconnections/{id}/write-back-mappings/{level}", content);
    return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
}

static JsonNode Mapping(int field)
    => new JsonObject { ["id"] = 0, ["valueSource"] = "WorkItemAgeCycleTime", ["additionalFieldDefinitionId"] = field, ["targetValueType"] = "Date" };

static string Held(JsonObject read)
    => string.Join(",", read["mappings"]!.AsArray().Select(each => each!["appliesTo"]!.GetValue<string>()).Order(StringComparer.Ordinal));

async Task<int> AddConnection(string system, string name)
{
    var supported = JsonNode.Parse(await client.GetStringAsync("/api/v1/worktrackingsystemconnections/supported"))!.AsArray();
    var template = supported.First(each => each!["workTrackingSystem"]!.GetValue<string>() == system)!.AsObject();
    template["name"] = name;
    using var body = new StringContent(template.ToJsonString(), Encoding.UTF8, "application/json");
    var answer = await client.PostAsync("/api/v1/worktrackingsystemconnections", body);
    var text = await answer.Content.ReadAsStringAsync();
    if (!answer.IsSuccessStatusCode)
    {
        throw new InvalidOperationException($"creating the {system} connection answered {(int)answer.StatusCode} {text}");
    }
    return JsonNode.Parse(text)!["id"]!.GetValue<int>();
}

async Task<JsonObject> Fields(int id)
    => JsonNode.Parse(await client.GetStringAsync($"/api/v1/worktrackingsystemconnections/{id}/additional-fields"))!.AsObject();

async Task<(HttpStatusCode Status, string Body)> Put(int id, JsonObject body)
{
    using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    var answer = await client.PutAsync($"/api/v1/worktrackingsystemconnections/{id}/additional-fields", content);
    return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
}

static JsonObject Save(string? version, params JsonNode[] fields)
    => new() { ["fields"] = new JsonArray(fields), ["concurrencyToken"] = version, ["startUpdates"] = false };

static JsonNode Field(int id, string name, string reference)
    => new JsonObject { ["id"] = id, ["displayName"] = name, ["reference"] = reference };

static string? Version(JsonObject read) => read["concurrencyToken"]?.GetValue<string>();

static string Names(JsonObject read)
    => string.Join(",", read["fields"]!.AsArray().Where(each => each!["isPredefined"]?.GetValue<bool>() != true).Select(each => each!["displayName"]!.GetValue<string>()));

// Stands in for the only thing that writes to a tracker, and keeps what it was handed.
public sealed class SentToTheTracker : IWriteBackService
{
    public System.Collections.Concurrent.ConcurrentQueue<WriteBackFieldUpdate> Updates { get; } = new();

    public Task<WriteBackResult> WriteFieldsToWorkItems(WorkTrackingSystemConnection connection, IReadOnlyList<WriteBackFieldUpdate> updates)
    {
        foreach (var update in updates)
        {
            Updates.Enqueue(update);
        }

        return Task.FromResult(new WriteBackResult());
    }
}

public sealed class Report(string path)
{
    public void Line(string text)
    {
        Console.WriteLine(text);
        File.AppendAllText(path, text + "\n");
    }

    public void Verdict(bool observed, string why) =>
        Line($"VERDICT: {(observed ? "OBSERVED" : "NOT OBSERVED")}, {why}");
}
