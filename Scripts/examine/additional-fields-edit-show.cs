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
// (6) a connection that does not exist is answered 404.
// Arguments: <work-folder> <result-file> [licence-file, unused]
// Writes one line per observation and a last VERDICT line to the result file; exit 0 only when all six are observed.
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

    var observed = readSeen && saveSeen && staleSeen && licenceSeen && refusedSeen && missingSeen;
    report.Verdict(observed, observed
        ? "the fields are read and saved on their own, and a stale, an unlicensed and an unconfirmed save store nothing"
        : "at least one observation failed; the lines above say which. " + Rerun);
    return observed ? 0 : 1;
}
catch (Exception failure)
{
    report.Verdict(false, $"the run stopped: {failure.Message}. Nothing after this point was observed, so no observation can be trusted. " +
        "Check that the backend starts from the checkout; " + Rerun);
    return 1;
}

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
