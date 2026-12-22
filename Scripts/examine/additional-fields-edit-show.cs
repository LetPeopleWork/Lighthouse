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
// a save that only removes is accepted.
// Arguments: <work-folder> <result-file> <licence-file>
// Writes one line per observation and a last VERDICT line to the result file; exit 0 only when all twelve are observed.
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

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

await using var factory = new WebApplicationFactory<Lighthouse.Backend.Program>();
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

    var observed = readSeen && saveSeen && staleSeen && licenceSeen && refusedSeen && missingSeen && writeBackSeen;
    report.Verdict(observed, observed
        ? "the fields and each level's write-back are read and saved on their own, and every refused save stores nothing"
        : "at least one observation failed; the lines above say which. " + Rerun);
    return observed ? 0 : 1;
}
catch (Exception failure)
{
    report.Verdict(false, $"the run stopped: {failure.Message}. Nothing after this point was observed, so no observation can be trusted. " +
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
