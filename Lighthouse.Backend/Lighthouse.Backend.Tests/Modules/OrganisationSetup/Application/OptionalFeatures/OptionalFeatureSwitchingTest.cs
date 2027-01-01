using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.OptionalFeatures
{
    [TestFixture]
    public class OptionalFeatureSwitchingTest
    {
        private const string Switched = "CompactLists";
        private const string Neighbour = "WideLists";

        private Mock<ILogger<OptionalFeatureSwitching>> log = null!;
        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task SetUp()
        {
            log = new Mock<ILogger<OptionalFeatureSwitching>>();
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Mock.Of<ILicenseService>(license => !license.CanUsePremiumFeatures()));
                services.AddSingleton(log.Object);
                services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
                services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
                services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
                services.AddScoped<DefaultOptionalFeatureApplier>();
                services.AddScoped<OptionalFeatureApplierRegistry>();
                services.AddScoped<SetUpLicence>();
                services.AddScoped<OptionalFeatureSwitching>();
            });

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.OptionalFeatures.RemoveRange(context.OptionalFeatures);
            await context.SaveChangesAsync();
            context.OptionalFeatures.AddRange(
                Row(Switched, enabled: false),
                Row(Neighbour, enabled: false),
                Row(OptionalFeatureKeys.FeatureOrderingKey, enabled: true, isPremium: true));
            await context.SaveChangesAsync();
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [TestCase(true, "from False to True")]
        [TestCase(false, "from False to False")]
        public async Task Switching_one_leaves_the_others_and_logs_which_way_it_went(bool enabled, string whichWay)
        {
            using var scope = harness.NewScope();

            await scope.ServiceProvider.GetRequiredService<OptionalFeatureSwitching>().Switch(Switched, enabled);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(IsOn(Switched), Is.EqualTo(enabled));
                Assert.That(IsOn(Neighbour), Is.False);
                Assert.That(InformationLines(), Is.EqualTo(new[] { $"Optional feature {Switched} switched {whichWay}" }));
            }
        }

        [Test]
        public async Task A_switch_nobody_knows_is_refused_naming_it_and_where_the_keys_are_listed()
        {
            using var scope = harness.NewScope();

            var answer = await new SetOptionalFeatureField().SetOptionalFeature("NarrowLists", true, scope.ServiceProvider.GetRequiredService<OptionalFeatureSwitching>());

            Assert.That(answer.Refusal?.Message, Does.Contain("NarrowLists").And.Contain("optionalFeatures"));
        }

        [Test]
        public void An_order_taken_over_stays_taken_over_when_the_licence_lapses()
        {
            using var scope = harness.NewScope();

            var policy = scope.ServiceProvider.GetRequiredService<IFeatureOrderingPolicyProvider>().GetPolicy();

            Assert.That(policy, Is.EqualTo(FeatureOrderingPolicy.ManualOrder));
        }

        private static OptionalFeature Row(string key, bool enabled, bool isPremium = false)
            => new() { Id = 0, Key = key, Name = key, Description = key, Enabled = enabled, IsPremium = isPremium };

        private bool IsOn(string key)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().OptionalFeatures.Single(row => row.Key == key).Enabled;
        }

        private List<string> InformationLines()
            => [.. log.Invocations
                .Where(call => call.Method.Name == nameof(ILogger.Log) && Equals(call.Arguments[0], LogLevel.Information))
                .Select(call => call.Arguments[2].ToString()!)];
    }
}
