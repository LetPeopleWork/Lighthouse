using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts.Authorization
{
    /// <summary>
    /// What a client reads and sends for API keys: the routes under both versions, the names on the wire and the status
    /// codes of create, list and delete. What each call does to the stored keys is asserted at the port.
    /// </summary>
    public class ApiKeysWireContractTest : WireContractTest
    {
        private const string SignedOutOwner = "lighthouse|auth-disabled";

        [TestCase("/api/latest/apikeys")]
        [TestCase("/api/v1/apikeys")]
        public async Task A_key_is_created_with_201_and_its_secret_listed_without_one_and_deleted_with_204(string route)
        {
            var keyName = $"wire-key-{Guid.NewGuid():N}";

            using var created = await Client.PostAsJsonAsync(route, new { name = keyName, description = "wire" });
            var createdBody = await created.Content.ReadAsStringAsync();
            var createdKey = JsonElement.Parse(createdBody);
            var id = createdKey.GetProperty("id").GetInt32();
            using var listed = await Client.GetAsync(route);
            var listedKeys = JsonElement.Parse(await listed.Content.ReadAsStringAsync());
            using var deleted = await Client.DeleteAsync($"{route}/{id}");
            using var listedAfterDelete = await Client.GetAsync(route);
            var keysAfterDelete = JsonElement.Parse(await listedAfterDelete.Content.ReadAsStringAsync());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"WHAT: POST {route} answered {(int)created.StatusCode} with {createdBody}. WHY: the settings page and the command-line client create keys here. HOW: add the POST route on the API key controller under both versions.");
                Assert.That(createdKey.GetProperty("plainTextKey").GetString(), Is.Not.Empty, $"WHAT: the created key came back as {createdBody}. WHY: clients read the secret from plainTextKey, shown once. HOW: serialise plainTextKey.");
                Assert.That(listed.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: GET {route} answered {(int)listed.StatusCode}. WHY: the settings page lists keys here. HOW: add the GET route under both versions.");
                Assert.That(listedKeys.EnumerateArray().Select(key => (key.GetProperty("id").GetInt32(), key.GetProperty("name").GetString())), Is.EqualTo(new[] { (id, keyName) }), "WHAT: the list does not name the new key by id and name. WHY: clients delete a key by the id the list shows. HOW: serialise id and name of each key.");
                Assert.That(listedKeys[0].TryGetProperty("keyStart", out var start) ? start.GetString() : "no keyStart", Is.EqualTo(createdKey.GetProperty("plainTextKey").GetString()![..11]), $"WHAT: the list does not carry the start of the new key in {listedKeys}. WHY: the settings page shows it, so a person recognises the key. HOW: serialise keyStart as lh_ and the first 8 characters of the ID.");
                Assert.That(listedKeys[0].TryGetProperty("plainTextKey", out _), Is.False, "WHAT: the list carries the key's secret. WHY: it is shown once, at creation. HOW: list ApiKeyInfo, never the creation result.");
                Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), $"WHAT: DELETE {route}/{id} answered {(int)deleted.StatusCode}. WHY: clients expect an empty 204. HOW: add the DELETE route under both versions and answer NoContent.");
                Assert.That(keysAfterDelete.GetArrayLength(), Is.Zero, "WHAT: the deleted key is still listed. WHY: the delete route must remove it. HOW: route DELETE to the key service.");
            }
        }

        [Test]
        public async Task A_key_header_means_nothing_when_authentication_is_off_so_a_limited_key_may_ask_for_no_limit()
        {
            using var limited = await Client.PostAsJsonAsync("/api/latest/apikeys", new
            {
                name = "limited",
                scope = new[] { new { role = nameof(UserRole.Viewer), scopeType = nameof(PermissionScopeType.Team), scopeId = 10 } },
            });
            var limitedKey = JsonElement.Parse(await limited.Content.ReadAsStringAsync()).GetProperty("plainTextKey").GetString()!;
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/latest/apikeys")
            {
                Content = JsonContent.Create(new { name = "a-new-key" }),
            };
            request.Headers.Add("X-Api-Key", limitedKey);

            using var answer = await Client.SendAsync(request);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(limited.StatusCode, Is.EqualTo(HttpStatusCode.Created), "WHAT: the limited key could not be created. WHY: the scenario needs one to present. HOW: create it with a scope.");
                Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"WHAT: POST with a limited key's header answered {(int)answer.StatusCode} while authentication is off. WHY: the key handler does not run, so the header is ignored. HOW: keep the key scheme out of the pipeline when authentication is off.");
            }
        }

        [Test]
        public async Task A_listed_key_names_its_limits_as_scopes_with_role_and_scope_type_and_never_the_creator()
        {
            const int portfolioScopeId = 7;
            using (var seedScope = NewScope())
            {
                var db = seedScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var seededKey = new ApiKey
                {
                    Name = "scopes-key",
                    Description = "scopes-fixture",
                    CreatedByUser = "Authentication Disabled",
                    OwnerSubject = SignedOutOwner,
                    CreatedAt = DateTime.UtcNow,
                    KeyHash = "irrelevant-hash",
                    Salt = "irrelevant-salt",
                };
                db.ApiKeys.Add(seededKey);
                await db.SaveChangesAsync();
                db.ApiKeyPermissions.Add(new ApiKeyPermission
                {
                    ApiKeyId = seededKey.Id,
                    Role = UserRole.PortfolioAdmin,
                    ScopeType = PermissionScopeType.Portfolio,
                    ScopeId = portfolioScopeId,
                    GrantedAt = DateTime.UtcNow,
                });
                await db.SaveChangesAsync();
            }

            using var response = await Client.GetAsync("/api/latest/apikeys");
            var body = await response.Content.ReadAsStringAsync();
            var keys = JsonElement.Parse(body);

            Assert.That(keys.GetArrayLength(), Is.EqualTo(1), $"WHAT: the list was {body}. WHY: the one stored key is the only one the caller owns. HOW: list the keys of the signed-in owner.");
            var key = keys[0];
            Assert.That(key.TryGetProperty("scopes", out var scopes), Is.True, $"WHAT: the key has no scopes member in {body}. WHY: clients read a key's limits from scopes. HOW: serialise ApiKeyInfo.Scopes.");
            var scope = scopes[0];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(key.TryGetProperty("keyStart", out var start) ? start.ValueKind : JsonValueKind.Undefined, Is.EqualTo(JsonValueKind.Null), $"WHAT: a key without an ID does not carry keyStart as null in {body}. WHY: the settings page shows a dash for it. HOW: serialise keyStart, null for a key without an ID.");
                Assert.That(key.TryGetProperty("createdByUser", out _), Is.False, $"WHAT: the key carries createdByUser in {body}. WHY: the creator's name is not part of the list. HOW: list ApiKeyInfo, which has no creator.");
                Assert.That(scopes.GetArrayLength(), Is.EqualTo(1), $"WHAT: scopes was {scopes}. WHY: one limit was stored. HOW: list each stored row once.");
                Assert.That(scope.GetProperty("role").GetString(), Is.EqualTo(nameof(UserRole.UnitAdmin)), $"WHAT: the role was written as {scope.GetProperty("role")}. WHY: clients read the role by its name. HOW: serialise enums as their names.");
                Assert.That(scope.GetProperty("scopeType").GetString(), Is.EqualTo(nameof(PermissionScopeType.Portfolio)), $"WHAT: the scope type was written as {scope.GetProperty("scopeType")}. WHY: clients read it by its name. HOW: serialise enums as their names.");
                Assert.That(scope.GetProperty("scopeId").GetInt32(), Is.EqualTo(portfolioScopeId), $"WHAT: the scope id was {scope.GetProperty("scopeId")}. WHY: clients name the unit by scopeId. HOW: serialise scopeId.");
            }
        }
    }
}
