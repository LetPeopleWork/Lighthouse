using Lighthouse.Backend.API;
using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.DeliverySources
{
    /// <summary>
    /// What a scenario at the port needs to run the Delivery routes with no web host: the services the Deliveries use,
    /// rights that always allow, a tracker that offers one Release source, and the controllers built the way the host
    /// builds them. The tracker is the only double of the installation.
    /// </summary>
    public static class DeliveryRoutesAtThePort
    {
        public static void Register(IServiceCollection services, Mock<ILicenseService> licence, Func<IWorkTrackingConnectorFactory> connectors)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddForecasting();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 12, 1));
            services.AddPromises();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped(_ => Mock.Of<IBlockedItemService>());
            services.AddScoped(_ => licence.Object);
            services.AddScoped(_ => TheRights());
            services.AddScoped(_ => connectors());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero)));
        }

        /// <summary>A tracker that offers the one Release source and answers a Release reference with what <paramref name="releaseFor"/> says it holds now.</summary>
        public static IWorkTrackingConnectorFactory ConnectorsOffering(string sourceKey, string displayName, Func<string, DeliverySourceSnapshot> releaseFor, Action<Mock<IDeliverySourceProvider>>? alsoSetUp = null)
        {
            var connector = new Mock<IWorkTrackingConnector>();
            var releases = connector.As<IDeliverySourceProvider>();
            releases.Setup(provider => provider.AvailableSources(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns([new DeliverySourceDescriptor(sourceKey, displayName)]);
            releases.Setup(provider => provider.ResolveMany(It.IsAny<WorkTrackingSystemConnection>(), sourceKey, It.IsAny<IReadOnlyList<string>>(), It.IsAny<DeliverySourceSweepPurpose>()))
                .ReturnsAsync((WorkTrackingSystemConnection _, string _, IReadOnlyList<string> references, DeliverySourceSweepPurpose _) =>
                    (IReadOnlyDictionary<string, DeliverySourceResolution>)references.ToDictionary(
                        reference => reference,
                        reference => (DeliverySourceResolution)new DeliverySourceResolution.Resolved(releaseFor(reference))));

            alsoSetUp?.Invoke(releases);

            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(factoryOfConnectors => factoryOfConnectors.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);
            return factory.Object;
        }

        public static T BuiltAsTheHostBuildsIt<T>(IServiceProvider services)
        {
            var constructor = typeof(T).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => parameter.ParameterType == typeof(UnitsOpenToReaderLookup)
                    ? OpenToTheReader.EveryUnitOf(services)
                    : WhatTheContainerBuilds(services, parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType))
                .ToArray();

            return (T)constructor.Invoke(arguments);
        }

        private static IRbacAdministrationService TheRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            return rights.Object;
        }

        private static object? WhatTheContainerBuilds(IServiceProvider services, Type type)
        {
            try
            {
                return services.GetService(type);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static object ADoubleOf(Type type) => ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;
    }
}
