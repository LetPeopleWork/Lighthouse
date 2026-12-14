using System.Text;
using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    public class UnitSettingBinderTest
    {
        private ServiceProvider provider = null!;
        private UnitSettingBinder subject = null!;

        [SetUp]
        public void Setup()
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView([
                new LevelView(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks"),
                new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Feature", "Features"),
                new LevelView(LevelId.FromNumber(3), 3, "Program", "Programs", "Change", "Changes"),
                new LevelView(LevelId.FromNumber(10), 4, "Goal", "Goals", "Outcome", "Outcomes"),
            ])));
            provider = new ServiceCollection().AddLogging().AddSingleton(structureQuery.Object).AddControllers().Services.BuildServiceProvider();
            subject = new UnitSettingBinder(provider.GetRequiredService<IModelMetadataProvider>(), provider.GetRequiredService<IModelBinderFactory>());
        }

        [TearDown]
        public void TearDown() => provider.Dispose();

        [Test]
        public async Task ALeafUnitBodyIsHandedOnAsTheJsonItWasSentWithTheStreamRewound()
        {
            var context = ContextAt(LevelId.Team.ToNumber(), JsonSerializer.Serialize(new TeamSettingDto { Name = "Leaf" }, JsonSerializerOptions.Web));

            await subject.BindModelAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result.IsModelSet, Is.True);
                Assert.That(((JsonElement)context.Result.Model!).GetProperty("name").GetString(), Is.EqualTo("Leaf"));
                Assert.That(context.HttpContext.Request.Body.Position, Is.Zero);
                Assert.That(context.ModelState.IsValid, Is.True);
            }
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(10)]
        public async Task AnUpperUnitBodyIsHandedOnAsTheJsonItWasSent(int level)
        {
            var context = ContextAt(level, JsonSerializer.Serialize(new PortfolioSettingDto { Name = "Upper" }, JsonSerializerOptions.Web));

            await subject.BindModelAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result.IsModelSet, Is.True);
                Assert.That(((JsonElement)context.Result.Model!).GetProperty("name").GetString(), Is.EqualTo("Upper"));
            }
        }

        [TestCase(1, "teamSetting")]
        [TestCase(2, "portfolioSetting")]
        [TestCase(3, "portfolioSetting")]
        public async Task ABodyThatIsNoJsonIsRefusedUnderTheNameTheOldRouteBindsItUnder(int level, string parameterName)
        {
            var context = ContextAt(level, "{ this is not json");

            await subject.BindModelAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result.IsModelSet, Is.False);
                Assert.That(context.ModelState.IsValid, Is.False);
                Assert.That(context.ModelState.Keys, Has.Some.StartsWith(parameterName));
            }
        }

        [Test]
        public async Task AnEmptyBodyIsRefusedAsRequiredUnderTheNameOfTheSetting()
        {
            var context = ContextAt(LevelId.Team.ToNumber(), string.Empty);

            await subject.BindModelAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result.IsModelSet, Is.False);
                Assert.That(context.ModelState.IsValid, Is.False);
                Assert.That(context.ModelState.Keys, Has.Some.StartsWith("teamSetting"));
            }
        }

        [Test]
        public async Task ALevelBelowTheTeamsHasNoSettingsAndFailsTheBindingWithoutReadingTheBody()
        {
            var context = ContextAt(0, """{"name":"Leaf"}""");

            await subject.BindModelAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result.IsModelSet, Is.False);
                Assert.That(context.ModelState.IsValid, Is.True);
            }
        }

        [Test]
        public async Task AnUpperLevelTheOrganizationDoesNotHoldFailsTheBindingWithoutReadingTheBody()
        {
            var context = ContextAt(4, """{"name":"Upper"}""");

            await subject.BindModelAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result.IsModelSet, Is.False);
                Assert.That(context.ModelState.IsValid, Is.True);
            }
        }

        [Test]
        public async Task AnAddressWithoutALevelFailsTheBinding()
        {
            var context = ContextAt(null, """{"name":"Leaf"}""");

            await subject.BindModelAsync(context);

            Assert.That(context.Result.IsModelSet, Is.False);
        }

        private ModelBindingContext ContextAt(int? level, string body)
        {
            var http = new DefaultHttpContext { RequestServices = provider };
            http.Request.ContentType = "application/json";
            http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            var routeData = new RouteData();
            if (level is { } number)
            {
                routeData.Values["levelId"] = number.ToString();
            }

            var metadata = provider.GetRequiredService<IModelMetadataProvider>().GetMetadataForType(typeof(JsonElement));
            return DefaultModelBindingContext.CreateBindingContext(
                new ActionContext(http, routeData, new ActionDescriptor()),
                new CompositeValueProvider(),
                metadata,
                new BindingInfo { BindingSource = BindingSource.Body },
                "setting");
        }
    }
}
