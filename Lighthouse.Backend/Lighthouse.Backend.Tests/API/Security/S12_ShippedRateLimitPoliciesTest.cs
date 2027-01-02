using System.Reflection;
using System.Text.Json;
using Lighthouse.Backend.Configuration;

namespace Lighthouse.Backend.Tests.API.Security
{
    public class S12_ShippedRateLimitPoliciesTest
    {
        // Every other rate-limit test configures the policy it then exercises, so all of them pass
        // whether or not the shipped configuration defines one. An undefined policy does not fail
        // loudly: Program.cs falls through to GetNoLimiter, and the endpoint runs unthrottled forever.
        // This reads the file that ships, which is the only thing that can catch that.
        [Test]
        public void EveryDeclaredRateLimitPolicy_IsDefinedInTheShippedConfiguration()
        {
            var appsettingsPath = Path.Combine(
                TestContext.CurrentContext.TestDirectory, "appsettings.json");

            Assert.That(File.Exists(appsettingsPath), Is.True,
                $"appsettings.json is expected beside the test assembly, at {appsettingsPath}");

            using var document = JsonDocument.Parse(File.ReadAllText(appsettingsPath));
            var policies = document.RootElement
                .GetProperty(RateLimitingConfiguration.SectionName)
                .GetProperty("Policies");

            var declaredPolicies = typeof(RateLimitingConfiguration)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral && field.Name.EndsWith("Policy", StringComparison.Ordinal))
                .Select(field => (string)field.GetRawConstantValue()!)
                .ToList();

            Assert.That(declaredPolicies, Is.Not.Empty, "no policy was found, so nothing below is checked");

            using (Assert.EnterMultipleScope())
            {
                foreach (var policy in declaredPolicies)
                {
                    Assert.That(policies.TryGetProperty(policy, out _), Is.True,
                        $"policy '{policy}' is referenced by an endpoint but undefined in appsettings.json, "
                        + "so the limiter silently permits everything");
                }
            }
        }
    }
}
