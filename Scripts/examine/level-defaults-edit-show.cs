#:project @BACKEND@/Lighthouse.Backend/Lighthouse.Backend.csproj
#:project @BACKEND@/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
#:project @BACKEND@/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
#:package Microsoft.AspNetCore.Mvc.Testing@11.0.0
#:property TreatWarningsAsErrors=false
#:property Nullable=enable
#:property PublishAot=false
#:property ValidateExecutableReferencesMatchSelfContained=false

// Shows, through the public API on a fresh database with no demo data, how an admin edits one level's defaults on
// Connection mapping: (1) each level answers the defaults it holds and leaves out the ones it does not, (2) a save is
// answered 204 and shows afterwards, (3) a save on an outdated version is answered 409 and keeps the stored value,
// (4) a setting the level does not hold and a field the connection does not have are both refused in one 400 answer,
// and (5) a level the organisation does not hold is answered 404.
// Arguments: <work-folder> <result-file> [licence-file, unused]
// Writes one line per observation and a last VERDICT line to the result file; exit 0 only when all five are observed.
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

const string Rerun = "Rerun with: bash Scripts/examine/bin/level-defaults-edit-show (build it first with bash Scripts/examine/build-examine-commands).";

await using var factory = new WebApplicationFactory<Lighthouse.Backend.Program>();
var client = factory.CreateClient();
client.Timeout = TimeSpan.FromMinutes(2);

try
{
    await client.GetStringAsync("/api/v1/update/status");
    var id = await AddConnection("level defaults: Jira");

    var teams = await Level(id, 1);
    var portfolios = await Level(id, 2);
    var teamMembers = Members(teams);
    var portfolioMembers = Members(portfolios);
    var heldSeen = teamMembers == "estimation,parentSources" && portfolioMembers == "dependencyField,estimation,featureOwnerField,parentSources,sizeEstimateField";
    report.Line($"(1) level 1 holds [{teamMembers}], level 2 holds [{portfolioMembers}] {(heldSeen ? "as expected" : "EXPECTED [estimation,parentSources] and all five")}");

    var saved = await Put(id, 1, new JsonObject { ["parentSources"] = new JsonArray(new JsonObject { ["kind"] = "TrackerParent" }), ["version"] = Version(teams), ["startUpdates"] = false });
    var afterSave = await Level(id, 1);
    var shown = afterSave["defaults"]?["parentSources"]?.ToJsonString() ?? "nothing";
    var saveSeen = saved.Status == HttpStatusCode.NoContent && shown == "[{\"kind\":\"TrackerParent\"}]";
    report.Line($"(2) save of level 1's parent sources answered {(int)saved.Status}; level 1 now shows {shown} {(saveSeen ? "as saved" : "EXPECTED 204 and [{\"kind\":\"TrackerParent\"}]")}");

    var stale = await Put(id, 1, new JsonObject { ["estimation"] = null, ["version"] = Guid.NewGuid().ToString(), ["startUpdates"] = false });
    var afterStale = (await Level(id, 1))["defaults"]?.ToJsonString();
    var kept = afterStale == afterSave["defaults"]?.ToJsonString();
    var staleSeen = stale.Status == HttpStatusCode.Conflict && kept;
    report.Line($"(3) save on an outdated version answered {(int)stale.Status} {stale.Body}; level 1 {(kept ? "kept its value" : "CHANGED")}");

    var refused = await Put(id, 1, new JsonObject { ["dependencyField"] = 1, ["estimation"] = new JsonObject { ["additionalFieldDefinitionId"] = 987654 }, ["version"] = Version(afterSave), ["startUpdates"] = false });
    var refusedSeen = refused.Status == HttpStatusCode.BadRequest && refused.Body.Contains("has no Dependency Field", StringComparison.Ordinal) && refused.Body.Contains("does not have", StringComparison.Ordinal);
    report.Line($"(4) save of a dependency field and an unknown estimation field on level 1 answered {(int)refused.Status} {refused.Body} {(refusedSeen ? "naming both" : "EXPECTED 400 naming both")}");

    var missing = await Put(id, 9, new JsonObject { ["version"] = null, ["startUpdates"] = false });
    var missingSeen = missing.Status == HttpStatusCode.NotFound;
    report.Line($"(5) save on level 9 answered {(int)missing.Status} {missing.Body}");

    var observed = heldSeen && saveSeen && staleSeen && refusedSeen && missingSeen;
    report.Verdict(observed, observed
        ? "each level shows what it holds, a save shows, a stale save and an invalid save are refused with nothing changed, and a missing level is not found"
        : "at least one observation failed; the lines above say which. " + Rerun);
    return observed ? 0 : 1;
}
catch (Exception failure)
{
    report.Verdict(false, $"the run stopped: {failure.Message}. Nothing after this point was observed, so no observation can be trusted. " +
        "Check that the backend starts from the checkout; " + Rerun);
    return 1;
}

async Task<int> AddConnection(string name)
{
    var supported = JsonNode.Parse(await client.GetStringAsync("/api/v1/worktrackingsystemconnections/supported"))!.AsArray();
    var template = supported.First(each => each!["workTrackingSystem"]!.GetValue<string>() == "Jira")!.AsObject();
    template["name"] = name;
    using var body = new StringContent(template.ToJsonString(), Encoding.UTF8, "application/json");
    var answer = await client.PostAsync("/api/v1/worktrackingsystemconnections", body);
    var text = await answer.Content.ReadAsStringAsync();
    if (!answer.IsSuccessStatusCode)
    {
        throw new InvalidOperationException($"creating the Jira connection answered {(int)answer.StatusCode} {text}");
    }
    return JsonNode.Parse(text)!["id"]!.GetValue<int>();
}

async Task<JsonObject> Level(int id, int level)
    => JsonNode.Parse(await client.GetStringAsync($"/api/v1/connection-mappings/{id}"))!["levels"]!.AsArray()
        .First(each => each!["level"]!.GetValue<int>() == level)!.AsObject();

async Task<(HttpStatusCode Status, string Body)> Put(int id, int level, JsonObject body)
{
    using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    var answer = await client.PutAsync($"/api/v1/connection-mappings/{id}/levels/{level}/defaults", content);
    return (answer.StatusCode, await answer.Content.ReadAsStringAsync());
}

static string? Version(JsonObject level) => level["defaultsVersion"]?.GetValue<string>();

static string Members(JsonObject level)
    => string.Join(",", (level["defaults"]?.AsObject().Select(member => member.Key) ?? []).Order(StringComparer.Ordinal));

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
