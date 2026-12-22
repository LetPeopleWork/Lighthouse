#:project @BACKEND@/Lighthouse.Backend/Lighthouse.Backend.csproj
#:project @BACKEND@/Lighthouse.Migrations.Sqlite/Lighthouse.Migrations.Sqlite.csproj
#:project @BACKEND@/Lighthouse.Migrations.Postgres/Lighthouse.Migrations.Postgres.csproj
#:package Microsoft.AspNetCore.Mvc.Testing@11.0.0
#:property TreatWarningsAsErrors=false
#:property Nullable=enable
#:property PublishAot=false
#:property ValidateExecutableReferencesMatchSelfContained=false

// Shows, through the public API on a fresh database, that a connection moves to another address only with its secret:
// (1) a new name is saved without the secret, (2) a save of another address without the secret is answered 400, stores
// nothing and asks no address, (3) a check of another address without the secret is answered 400 and asks no address,
// (4) with the secret the check asks the new address, sending the secret typed for it, and (5) with the secret the save is
// accepted. Then for a connection that signs in at its tracker instead of holding a secret: (6) a save of another address
// is accepted and signs it out, which its health and the list of connections say, (7) a check of another address is answered 400 and asks no
// address, (8) neither testing it nor reading its boards asks the new address anything, and (9) after a new sign-in the
// test asks the new address. The sign-in service is the product's own stand-in for tests. All addresses are small servers
// in this process that count what they are asked; no real tracker is asked.
// Arguments: <work-folder> <result-file> [licence-file, not used]
// Writes one line per observation and a last VERDICT line to the result file; exit 0 only when all nine are observed.
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

const string Rerun = "Rerun with: bash Scripts/examine/bin/address-change-show (build it first with bash Scripts/examine/build-examine-commands).";
const string StoredSecret = "secret-of-the-first-address";
const string TypedSecret = "secret-of-the-second-address";
const string AddressKey = "Jira Url";
const string SecretKey = "Api Token";
const string SaveRefusal = "Enter the secret again to save this connection.";
const string CheckRefusal = "The address changed. Enter the Personal Access Token again.";
const string SignInRefusal = "The address changed. Sign in again.";
const string Api = "/api/v1/worktrackingsystemconnections";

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
Environment.SetEnvironmentVariable("Lighthouse__BaseUrl", "http://localhost");
Environment.SetEnvironmentVariable("Lighthouse__OAuth__UseStubProvider", "true");

using var first = new CountingServer();
using var second = new CountingServer();
await using var factory = new WebApplicationFactory<Lighthouse.Backend.Program>();
var client = factory.CreateClient();
client.Timeout = TimeSpan.FromMinutes(2);

try
{
    var id = await StoreAConnectionAtTheFirstAddress();

    var renamed = await Read(id);
    renamed["name"] = "Payments live";
    var rename = await Save(id, renamed);
    var renameSeen = rename.Status == HttpStatusCode.OK && (await Read(id))["name"]!.GetValue<string>() == "Payments live";
    report.Line($"(1) a new name without the secret answered {(int)rename.Status}; the connection is now called {(await Read(id))["name"]}");

    second.Forget();
    var moved = await Read(id);
    Set(moved, AddressKey, second.Address);
    var refusedSave = await Save(id, moved);
    var kept = AddressOf(await Read(id)) == first.Address;
    var saveSeen = refusedSave.Status == HttpStatusCode.BadRequest && Text(refusedSave.Body, "code") == "secret-required-for-address-change"
        && Text(refusedSave.Body, "detail") == SaveRefusal && kept && second.Requests == 0;
    report.Line($"(2) saving another address without the secret answered {(int)refusedSave.Status} {Text(refusedSave.Body, "code")} \"{Text(refusedSave.Body, "detail")}\"; "
        + $"the stored address {(kept ? "is unchanged" : "CHANGED")}; the new address was asked {second.Requests} time(s)");

    first.Forget();
    var refusedCheck = await Check(moved);
    var checkSeen = refusedCheck.Status == HttpStatusCode.BadRequest && Text(refusedCheck.Body, "code") == "secret_required"
        && Text(refusedCheck.Body, "message") == CheckRefusal && first.Requests == 0 && second.Requests == 0;
    report.Line($"(3) checking another address without the secret answered {(int)refusedCheck.Status} {Text(refusedCheck.Body, "code")} \"{Text(refusedCheck.Body, "message")}\"; "
        + $"the stored address was asked {first.Requests} time(s) and the new one {second.Requests} time(s)");

    Set(moved, SecretKey, TypedSecret);
    var check = await Check(moved);
    var checkedWithTheTypedOne = second.Requests > 0 && second.WasSent(TypedSecret) && !second.WasSent(StoredSecret);
    report.Line($"(4) checking it with the secret asked the new address {second.Requests} time(s), sending "
        + $"{(second.WasSent(TypedSecret) ? "the secret typed for it" : "NOT the secret typed for it")}{(second.WasSent(StoredSecret) ? " AND THE STORED ONE" : " and not the stored one")}; "
        + $"the check answered {(int)check.Status} {Text(check.Body, "code")}");

    var accepted = await Save(id, moved);
    var acceptedSeen = accepted.Status == HttpStatusCode.OK && AddressOf(await Read(id)) == second.Address;
    report.Line($"(5) saving it with the secret answered {(int)accepted.Status}; the stored address {(AddressOf(await Read(id)) == second.Address ? "is the new one" : "IS NOT the new one")}");

    var signingIn = await StoreAConnectionThatSignsInAtTheFirstAddress();
    await SignIn(signingIn);
    first.Forget();
    await Test(signingIn);
    var askedWhileSignedIn = first.Requests;

    second.Forget();
    var elsewhere = await Read(signingIn);
    Set(elsewhere, AddressKey, second.Address);
    var signedOut = await Save(signingIn, elsewhere);
    var asksForASignIn = await ListAsksForASignIn(signingIn);
    var state = await HealthOf(signingIn);
    var signedOutSeen = askedWhileSignedIn > 0 && signedOut.Status == HttpStatusCode.OK && AddressOf(await Read(signingIn)) == second.Address
        && asksForASignIn && state == "AuthenticationFailed";
    report.Line($"(6) signed in, its test asked the stored address {askedWhileSignedIn} time(s); saving another address answered {(int)signedOut.Status}; "
        + $"the list {(asksForASignIn ? "asks" : "DOES NOT ASK")} for a sign-in and the health shows {state}");

    first.Forget();
    var elsewhereAgain = await Read(signingIn);
    Set(elsewhereAgain, AddressKey, first.Address);
    var signInCheck = await Check(elsewhereAgain);
    var signInCheckSeen = signInCheck.Status == HttpStatusCode.BadRequest && Text(signInCheck.Body, "code") == "sign_in_required"
        && Text(signInCheck.Body, "message") == SignInRefusal && first.Requests == 0 && second.Requests == 0;
    report.Line($"(7) checking another address answered {(int)signInCheck.Status} {Text(signInCheck.Body, "code")} \"{Text(signInCheck.Body, "message")}\"; "
        + $"the stored address was asked {second.Requests} time(s) and the other one {first.Requests} time(s)");

    await Test(signingIn);
    var boards = await client.GetAsync($"/api/v1/wizards/{signingIn}/boards");
    var silentSeen = !boards.IsSuccessStatusCode && second.Requests == 0;
    report.Line($"(8) before a new sign-in, reading its boards answered {(int)boards.StatusCode}; that and the test asked the new address {second.Requests} time(s)");

    await SignIn(signingIn);
    await Test(signingIn);
    var signedInAgainSeen = second.Requests > 0 && !await ListAsksForASignIn(signingIn);
    report.Line($"(9) after a new sign-in the test asked the new address {second.Requests} time(s)");

    var observed = renameSeen && saveSeen && checkSeen && checkedWithTheTypedOne && acceptedSeen
        && signedOutSeen && signInCheckSeen && silentSeen && signedInAgainSeen;
    report.Verdict(observed, observed
        ? "a connection keeps its secret while its address stays, and moves to another address only when the secret comes with it; one that signs in is signed out by the move and asks nothing until someone signs in again"
        : "at least one observation failed; the lines above say which. " + Rerun);
    return observed ? 0 : 1;
}
catch (Exception failure)
{
    report.Verdict(false, $"the run stopped: {failure.GetBaseException().Message}. Nothing after this point was observed, so no observation can be trusted. "
        + "Check that the backend starts from the checkout; " + Rerun);
    return 1;
}

Task<int> StoreAConnectionAtTheFirstAddress() => StoreAConnection("Payments", "jira.datacenter", connection => Set(connection, SecretKey, StoredSecret));

Task<int> StoreAConnectionThatSignsInAtTheFirstAddress() => StoreAConnection("Billing", "jira.oauth", connection => connection["options"] = new JsonArray(
    new JsonObject { ["key"] = AddressKey, ["value"] = "", ["isSecret"] = false, ["isOptional"] = false },
    new JsonObject { ["key"] = OAuthWorkTrackingOptionNames.ClientId, ["value"] = "lighthouse-app", ["isSecret"] = false, ["isOptional"] = false },
    new JsonObject { ["key"] = OAuthWorkTrackingOptionNames.ClientSecret, ["value"] = "secret-of-the-app", ["isSecret"] = true, ["isOptional"] = false }));

async Task<int> StoreAConnection(string name, string method, Action<JsonObject> signInDetails)
{
    var supported = JsonNode.Parse(await client.GetStringAsync($"{Api}/supported"))!.AsArray();
    var connection = supported.First(each => each!["workTrackingSystem"]!.GetValue<string>() == "Jira")!.DeepClone().AsObject();
    connection["name"] = name;
    connection["authenticationMethodKey"] = method;
    signInDetails(connection);
    Set(connection, AddressKey, first.Address);
    var stored = await Send(HttpMethod.Post, Api, connection);
    if (stored.Status != HttpStatusCode.OK)
    {
        throw new InvalidOperationException($"storing the connection answered {(int)stored.Status}");
    }

    return stored.Body!["id"]!.GetValue<int>();
}

async Task<JsonObject> Read(int id) => JsonNode.Parse(await client.GetStringAsync($"{Api}/{id}"))!.AsObject();

Task<(HttpStatusCode Status, JsonObject? Body)> Save(int id, JsonObject connection) => Send(HttpMethod.Put, $"{Api}/{id}?startUpdates=false", connection);

// Starting a sign-in over HTTP needs a licence, so it is started on the service; it ends at the public callback.
async Task SignIn(int id)
{
    using var scope = factory.Services.CreateScope();
    var page = await scope.ServiceProvider.GetRequiredService<IOAuthService>().InitiateAsync(id, CancellationToken.None);
    using var ended = await client.GetAsync(page.PathAndQuery);
    if (await ListAsksForASignIn(id))
    {
        throw new InvalidOperationException($"the sign-in was not stored; its callback answered {(int)ended.StatusCode}");
    }
}

async Task Test(int id) => (await client.PostAsync($"/api/latest/connectionhealth/{id}/test", null)).EnsureSuccessStatusCode();

async Task<bool> ListAsksForASignIn(int id) => JsonNode.Parse(await client.GetStringAsync(Api))!.AsArray()
    .Single(each => each!["id"]!.GetValue<int>() == id)!["requiresReconnect"]!.GetValue<bool>();

async Task<string> HealthOf(int id) => JsonNode.Parse(await client.GetStringAsync("/api/latest/connectionhealth"))!.AsArray()
    .Single(each => each!["connectionId"]!.GetValue<int>() == id)!["state"]!.GetValue<string>();

Task<(HttpStatusCode Status, JsonObject? Body)> Check(JsonObject connection) => Send(HttpMethod.Post, $"{Api}/validate", connection);

async Task<(HttpStatusCode Status, JsonObject? Body)> Send(HttpMethod method, string route, JsonObject body)
{
    using var request = new HttpRequestMessage(method, route) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
    var answer = await client.SendAsync(request);
    var text = await answer.Content.ReadAsStringAsync();
    return (answer.StatusCode, text.StartsWith('{') ? JsonNode.Parse(text)!.AsObject() : null);
}

static JsonNode Option(JsonObject connection, string key) => connection["options"]!.AsArray().Single(option => option!["key"]!.GetValue<string>() == key)!;

static void Set(JsonObject connection, string key, string value) => Option(connection, key)["value"] = value;

static string AddressOf(JsonObject connection) => Option(connection, AddressKey)["value"]!.GetValue<string>();

static string Text(JsonObject? body, string name) => body?[name]?.GetValue<string>() ?? "none";

// Answers every request with an empty object and keeps what was sent to sign in.
public sealed class CountingServer : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly ConcurrentQueue<string> signIns = new();

    public CountingServer()
    {
        using (var free = new TcpListener(IPAddress.Loopback, 0))
        {
            free.Start();
            Address = $"http://127.0.0.1:{((IPEndPoint)free.LocalEndpoint).Port}";
        }

        listener.Prefixes.Add(Address + "/");
        listener.Start();
        _ = Task.Run(AnswerUntilClosed);
    }

    public string Address { get; }

    public int Requests => signIns.Count;

    public void Forget() => signIns.Clear();

    public bool WasSent(string secret) => signIns.Any(signIn => signIn.Contains(secret, StringComparison.Ordinal));

    public void Dispose() => listener.Close();

    private async Task AnswerUntilClosed()
    {
        while (listener.IsListening)
        {
            try
            {
                var context = await listener.GetContextAsync();
                signIns.Enqueue(context.Request.Headers["Authorization"] ?? "");
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("{}"));
                context.Response.Close();
            }
            catch (Exception closed) when (closed is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
        }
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
