using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Reflection;

namespace Lighthouse.Backend.Tests.API
{
    public class AppSettingsControllerTest
    {
        private Mock<IAppSettingService> appSettingServiceMock;

        private Mock<ILevelFreshnessSettings> levelFreshnessSettingsMock;

        [SetUp]
        public void Setup()
        {
            appSettingServiceMock = new Mock<IAppSettingService>();
            levelFreshnessSettingsMock = new Mock<ILevelFreshnessSettings>();
        }

        [Test]
        public async Task A_freshness_value_the_level_refuses_is_answered_with_400_and_the_reason()
        {
            levelFreshnessSettingsMock
                .Setup(x => x.Save(LevelId.Team, 0, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FreshnessSaveOutcome.ValueRefused("At least 1 minute"));
            var subject = CreateSubject();

            var result = await subject.UpdateDataFreshness(new DataFreshnessDto { LevelId = 1, MaxAgeMinutes = 0 }, CancellationToken.None);

            var refusal = result as BadRequestObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.Not.Null,
                    $"Saving 0 minutes for Teams answered {result.GetType().Name}, expected 400 Bad Request. A client told its impossible value was stored reads the old value back with no reason. Answer a refused save with 400.");
                Assert.That(refusal?.StatusCode, Is.EqualTo(400),
                    $"Saving 0 minutes for Teams answered status {refusal?.StatusCode}, expected 400. Answer a refused save with 400.");
                Assert.That(refusal?.Value, Is.EqualTo("At least 1 minute"),
                    $"The refusal carried '{refusal?.Value}', expected 'At least 1 minute'. The client shows this reason to the admin. Pass the reason the level gave on unchanged.");
            }
        }

        [Test]
        public async Task A_freshness_value_for_a_missing_level_is_answered_with_400_and_where_the_levels_are_listed()
        {
            levelFreshnessSettingsMock
                .Setup(x => x.Save(LevelId.FromNumber(3), 60, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FreshnessSaveOutcome.LevelNotFound(LevelId.FromNumber(3)));
            var subject = CreateSubject();

            var result = await subject.UpdateDataFreshness(new DataFreshnessDto { LevelId = 3, MaxAgeMinutes = 60 }, CancellationToken.None);

            Assert.That((result as BadRequestObjectResult)?.Value, Is.EqualTo("There is no level 3. Save the value for one of the levels the organisation has, as GET api/latest/appsettings/DataFreshness lists them."),
                "REST names the address that lists the levels. A client needs it to send a level that exists.");
        }

        [Test]
        public async Task A_freshness_value_the_level_stores_is_answered_with_200()
        {
            levelFreshnessSettingsMock
                .Setup(x => x.Save(LevelId.Team, 90, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FreshnessSaveOutcome.Saved());
            var subject = CreateSubject();

            var result = await subject.UpdateDataFreshness(new DataFreshnessDto { LevelId = 1, MaxAgeMinutes = 90 }, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<OkResult>(),
                $"Saving 90 minutes for Teams answered {result.GetType().Name}, expected 200 with no body. A stored value reported as refused leaves the admin retrying a save that worked. Answer a stored value with 200.");
        }

        [Test]
        public async Task UpdateFeatureOrdering_TheSettingWasWritten_ReturnsOk()
        {
            appSettingServiceMock
                .Setup(x => x.SetFeatureOrderingPolicy(FeatureOrderingPolicy.ManualOrder))
                .ReturnsAsync(true);

            var subject = CreateSubject();

            var result = await subject.UpdateFeatureOrdering(new FeatureOrderingDto { Policy = FeatureOrderingPolicy.ManualOrder });

            Assert.That(result, Is.InstanceOf<OkResult>());
        }

        // The same switch is also reachable per setting key, and that route answers 404 when the setting
        // is not in the table. Answering 200 here would leave a caller told the change was stored while
        // the next read still reports the old answer, with nothing on either side saying why.
        [Test]
        public async Task UpdateFeatureOrdering_TheSettingIsNotInTheTable_ReturnsNotFound()
        {
            appSettingServiceMock
                .Setup(x => x.SetFeatureOrderingPolicy(It.IsAny<FeatureOrderingPolicy>()))
                .ReturnsAsync(false);

            var subject = CreateSubject();

            var result = await subject.UpdateFeatureOrdering(new FeatureOrderingDto { Policy = FeatureOrderingPolicy.ManualOrder });

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        private AppSettingsController CreateSubject()
        {
            return new AppSettingsController(appSettingServiceMock.Object, levelFreshnessSettingsMock.Object);
        }

        /// <summary>
        /// Epic 5375 moved the guard from the class onto each route, because the ordering-policy read is
        /// deliberately open — every feature list asks it to name its position column, so guarding it
        /// would leave everyone but an instance administrator reading the wrong heading. Every other
        /// route on this controller still requires SystemAdmin, and that is what this pins: a future
        /// route added without a guard fails here rather than shipping open.
        /// </summary>
        [Test]
        public void EverySettingsRouteExceptTheOrderingPolicyReadRequiresSystemAdmin()
        {
            var guardedRoutes = typeof(AppSettingsController)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.Name != nameof(AppSettingsController.GetFeatureOrdering));

            using (Assert.EnterMultipleScope())
            {
                foreach (var route in guardedRoutes)
                {
                    var guard = route
                        .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                        .Cast<RbacGuardAttribute>()
                        .SingleOrDefault();

                    Assert.That(guard, Is.Not.Null, $"{route.Name} must be guarded.");
                    Assert.That(guard!.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin), $"{route.Name} must require SystemAdmin.");
                }

                Assert.That(
                    typeof(AppSettingsController).GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true),
                    Is.Empty,
                    "A class-level guard would silently re-close the ordering-policy read.");

                Assert.That(
                    typeof(AppSettingsController)
                        .GetMethod(nameof(AppSettingsController.GetFeatureOrdering))!
                        .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true),
                    Is.Empty,
                    "Reading which ordering the instance uses is open to every viewer.");
            }
        }
    }
}
