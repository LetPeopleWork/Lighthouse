using System.Security.Claims;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>Controllers built over the services of the port harness, for a reader who may read every unit.</summary>
    public static class ControllersAtThePort
    {
        public static void Register(IServiceCollection services, DateOnly today)
        {
            services.AddForecasting();
            UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, today);
            services.AddSingleton<ReconstructionMemo>();
            services.AddScoped(_ => AReaderOfEverything());
        }

        // Some of these reads answer at once and some later, so what comes back is awaited only when it is on its way.
        public static async Task<object> Ask<TController>(this ServicePortHarness harness, Func<TController, object> question)
            where TController : ControllerBase
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var arguments = typeof(TController).GetConstructors().Single().GetParameters()
                .Select(parameter => services.GetService(parameter.ParameterType) ?? ActivatorUtilities.CreateInstance(services, parameter.ParameterType));
            var controller = (TController)Activator.CreateInstance(typeof(TController), [.. arguments])!;
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            var answer = question(controller);
            if (answer is Task onItsWay)
            {
                await onItsWay;
                answer = onItsWay.GetType().GetProperty(nameof(Task<>.Result))!.GetValue(onItsWay)!;
            }

            var result = ((IConvertToActionResult)answer).Convert() as ObjectResult;
            Assert.That(result?.StatusCode ?? StatusCodes.Status200OK, Is.EqualTo(StatusCodes.Status200OK));
            return result!.Value!;
        }

        private static IRbacAdministrationService AReaderOfEverything()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights
                .Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            rights
                .Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            return rights.Object;
        }
    }
}
