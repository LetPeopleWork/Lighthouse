#:project @BACKEND@/Lighthouse.Backend/Lighthouse.Backend.csproj
#:project @BACKEND@/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
#:project @BACKEND@/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
#:package Microsoft.AspNetCore.Mvc.Testing@11.0.0
#:property TreatWarningsAsErrors=false
#:property Nullable=enable
#:property PublishAot=false
#:property ValidateExecutableReferencesMatchSelfContained=false

// Shows what a new connection starts with, read through the public API on a fresh database with no demo data:
// (1) the types proposed for each tracker on each level it fills,
// (2) that the lists an admin chose for a new connection are what Connection mapping shows afterwards, and
// (3) that a second write over stored lists is refused and changes nothing.
// Arguments: <work-folder> <result-file> [licence-file, unused]
// Writes one line per observation and a last VERDICT line to the result file; exit 0 only when all three are observed.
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

const string Rerun = "Rerun with: bash Scripts/examine/bin/starting-types-show (build it first with bash Scripts/examine/build-examine-commands).";

await using var factory = new WebApplicationFactory<Lighthouse.Backend.Program>();
var client = factory.CreateClient();
client.Timeout = TimeSpan.FromMinutes(2);

try
{
    await client.GetStringAsync("/api/v1/update/status");

    var expected = new Dictionary<string, string>
    {
        ["ServiceNow"] = "1:Incident",
        ["Jira"] = "1:Story,Bug|2:Epic",
        ["AzureDevOps"] = "1:User Story,Bug|2:Feature",
        ["Linear"] = "1:|2:",
        ["Csv"] = "1:|2:",
    };
    var proposalsSeen = true;
    foreach (var (tracker, want) in expected)
    {
        var got = Describe(JsonNode.Parse(await client.GetStringAsync($"/api/v1/connection-mappings/proposals?tracker={tracker}"))!);
        // A level a tracker fills higher up than the two named here would show as a further empty list.
        var matches = got.StartsWith(want, StringComparison.Ordinal);
        proposalsSeen &= matches;
        report.Line($"(1) proposal for {tracker}: {got} {(matches ? "as expected" : $"EXPECTED {want}")}");
    }

    var chosenSeen = await ObserveTheChosenListsAreShown();
    var refusedSeen = await ObserveTheSecondWriteIsRefused();

    var observed = proposalsSeen && chosenSeen && refusedSeen;
    report.Verdict(observed, observed
        ? "every tracker proposes its own types, the chosen lists are what Connection mapping shows, and a second write is refused"
        : "at least one observation failed; the lines above say which. " + Rerun);
    return observed ? 0 : 1;
}
catch (Exception failure)
{
    report.Verdict(false, $"the run stopped: {failure.Message}. Nothing after this point was observed, so no observation can be trusted. " +
        "Check that the backend starts from the checkout; " + Rerun);
    return 1;
}

async Task<bool> ObserveTheChosenListsAreShown()
{
    var id = await AddConnection("Jira", "starting types: Jira");
    var status = await Put(id, new JsonObject
    {
        ["levels"] = new JsonArray(
            new JsonObject { ["level"] = 1, ["types"] = new JsonArray("Story") },
            new JsonObject { ["level"] = 2, ["types"] = new JsonArray("Epic", "Spike") }),
    });
    var shown = Describe(JsonNode.Parse(await client.GetStringAsync($"/api/v1/connection-mappings/{id}"))!, "levels", "types", "name");
    const string Chosen = "1:Story|2:Epic,Spike";
    var seen = status == HttpStatusCode.NoContent && shown.StartsWith(Chosen, StringComparison.Ordinal);
    report.Line($"(2) chosen lists: wrote Story on level 1 and Epic, Spike on level 2 (answer {(int)status}); Connection mapping shows {shown} {(seen ? "as chosen" : $"EXPECTED {Chosen}")}");
    return seen;
}

async Task<bool> ObserveTheSecondWriteIsRefused()
{
    var id = await AddConnection("ServiceNow", "starting types: ServiceNow");
    var first = await Put(id, new JsonObject { ["levels"] = new JsonArray(new JsonObject { ["level"] = 1, ["types"] = new JsonArray("Incident") }) });
    var second = await Put(id, new JsonObject { ["levels"] = new JsonArray(new JsonObject { ["level"] = 1, ["types"] = new JsonArray("Change") }) });
    var shown = Describe(JsonNode.Parse(await client.GetStringAsync($"/api/v1/connection-mappings/{id}"))!, "levels", "types", "name");
    var seen = first == HttpStatusCode.NoContent && second == HttpStatusCode.Conflict && shown.StartsWith("1:Incident", StringComparison.Ordinal);
    report.Line($"(3) second write: first answered {(int)first}, a second over the stored list answered {(int)second}; Connection mapping still shows {shown} " +
        (seen ? "(the first write stands)" : "EXPECTED 204, 409 and 1:Incident"));
    return seen;
}

async Task<int> AddConnection(string tracker, string name)
{
    var supported = JsonNode.Parse(await client.GetStringAsync("/api/v1/worktrackingsystemconnections/supported"))!.AsArray();
    var template = supported.First(each => each!["workTrackingSystem"]!.GetValue<string>() == tracker)!.AsObject();
    template["name"] = name;
    using var body = new StringContent(template.ToJsonString(), Encoding.UTF8, "application/json");
    var answer = await client.PostAsync("/api/v1/worktrackingsystemconnections", body);
    var text = await answer.Content.ReadAsStringAsync();
    if (!answer.IsSuccessStatusCode)
    {
        throw new InvalidOperationException($"creating the {tracker} connection answered {(int)answer.StatusCode} {text}");
    }
    return JsonNode.Parse(text)!["id"]!.GetValue<int>();
}

async Task<HttpStatusCode> Put(int id, JsonObject body)
{
    using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    return (await client.PutAsync($"/api/v1/connection-mappings/{id}/starting-types", content)).StatusCode;
}

// Levels as "number:type,type|number:type", read either from a proposal (level, types) or a mapping (levels[].types[].name).
static string Describe(JsonNode answer, string? levelsMember = null, string typesMember = "types", string? typeNameMember = null)
{
    var levels = levelsMember is null ? answer.AsArray() : answer[levelsMember]!.AsArray();
    return string.Join("|", levels.Select(level =>
        $"{level!["level"]}:{string.Join(",", level[typesMember]!.AsArray().Select(type => typeNameMember is null ? type!.GetValue<string>() : type![typeNameMember]!.GetValue<string>()))}"));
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
