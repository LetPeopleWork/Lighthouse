using System.Reflection;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

using Lighthouse.Backend.Modules.Licensing.Contracts;

using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    /// <summary>
    /// Loading demo data over demo data: everything the earlier load left goes first, and only then is anything added,
    /// from the connection over the units, lowest level first, to the deliveries and the sizing votes. The writes are
    /// written down in the order the stores receive them.
    /// </summary>
    [TestFixture]
    public class DemoDataLoadsInItsOrderTest
    {
        // Together they bring units on three levels, both deliveries and the sizing votes.
        private static readonly string[] ScenariosLoaded = ["Three Levels", "Dependencies"];

        private static readonly string[] TopLevelUnitNames = ["Program Artemis", "Program Odyssey"];

        private static readonly string[] TheOrderOfALoad =
        [
            "removes an upper unit",
            "saves the units",
            "removes a leaf unit",
            "saves the units",
            "keeps only the levels a demo starts from",
            "removes a connection",
            "saves the connections",
            "adds a connection",
            "saves the connections",
            "adds a leaf unit",
            "saves the units",
            "adds a unit right above the leaf units",
            "saves the units",
            "asks for the level on top",
            "adds a unit of the top level",
            "saves the units",
            "adds the delivery Apollo Release",
            "saves the deliveries",
            "adds the delivery Ocean Explorer Milestone",
            "saves the deliveries",
            "appends a sizing vote",
        ];

        private readonly List<string> writes = [];

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task StartTheApplicationWithPremium()
        {
            harness = UnitPorts.NewHarness(AddWhatTheDemoNeeds);
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task Loading_demo_data_over_demo_data_removes_everything_old_before_it_adds_anything_lowest_level_first()
        {
            await WhenTheScenariosAreLoaded();
            writes.Clear();

            await WhenTheScenariosAreLoaded();

            Assert.That(WithoutRepeats(writes), Is.EqualTo(TheOrderOfALoad), "WHAT: the stores were written in another order than a demo load has. WHY: whatever an earlier load left must be gone before anything is added, and a unit needs the levels and units below it to be there. HOW: remove upper units, leaf units, emptied levels and connections, then add the connection, the units from the lowest level up, the deliveries and the votes.");
        }

        private async Task WhenTheScenariosAreLoaded()
        {
            using var scope = harness.NewScope();
            var demoData = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
            var all = demoData.GetAllScenarios().ToList();
            await demoData.LoadScenarios([.. ScenariosLoaded.Select(title => all.Single(scenario => scenario.Title == title))]);
        }

        private static string[] WithoutRepeats(List<string> entries)
            => [.. entries.Where((entry, index) => index == 0 || entries[index - 1] != entry)];

        private void AddWhatTheDemoNeeds(IServiceCollection services)
        {
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();
            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<TerminologySeeder>();
            services.AddScoped<ITerminologyService, TerminologyService>();
            services.AddScoped<SetUpLicence>();
            services.TryAddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            services.AddOrganisationStructure();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddSingleton(PortDoubles.PremiumLicence());
            AddEveryClassThatLoadsDemoData(services);

            WriteDownTheCallsTo<IUnitStore>(services);
            WriteDownTheCallsTo<IDemoLevels>(services);
            WriteDownTheCallsTo<IConnectionStore>(services);
            WriteDownTheCallsTo<IDeliveryRepository>(services);
            WriteDownTheCallsTo<ISizingLogRepository>(services);
        }

        // Found by looking at the namespace, so that the test does not depend on how loading is divided into classes.
        private static void AddEveryClassThatLoadsDemoData(IServiceCollection services)
        {
            var demoData = typeof(IDemoDataService).Namespace;
            var classes = typeof(IDemoDataService).Assembly.GetTypes()
                .Where(type => type.Namespace == demoData && type is { IsClass: true, IsAbstract: false, IsNested: false });

            foreach (var type in classes)
            {
                services.AddScoped(type);
                foreach (var port in type.GetInterfaces().Where(port => port.Namespace == demoData))
                {
                    services.AddScoped(port, provider => provider.GetRequiredService(type));
                }
            }
        }

        private void WriteDownTheCallsTo<TPort>(IServiceCollection services)
            where TPort : class
        {
            var registered = services.Last(service => service.ServiceType == typeof(TPort));
            services.AddScoped(provider =>
            {
                var recording = DispatchProxy.Create<TPort, CallRecorder>();
                var recorder = (CallRecorder)(object)recording;
                recorder.Inner = registered.ImplementationFactory?.Invoke(provider)
                    ?? ActivatorUtilities.CreateInstance(provider, registered.ImplementationType!);
                recorder.WriteDown = (method, arguments) =>
                {
                    if (WhatIsWritten(typeof(TPort), method, arguments) is { } entry)
                    {
                        writes.Add(entry);
                    }
                };
                return recording;
            });
        }

        private static string? WhatIsWritten(Type port, string method, object?[] arguments) => (method, arguments) switch
        {
            (nameof(IUnitStore.Add), [Team]) when port == typeof(IUnitStore) => "adds a leaf unit",
            (nameof(IUnitStore.Add), [Portfolio unit]) => TopLevelUnitNames.Contains(unit.Name) ? "adds a unit of the top level" : "adds a unit right above the leaf units",
            (nameof(IUnitStore.Remove), [UnitId unit]) => unit.IsTeam ? "removes a leaf unit" : "removes an upper unit",
            (nameof(IUnitStore.SaveChanges), _) when port == typeof(IUnitStore) => "saves the units",
            (nameof(IDemoLevels.KeepOnlyTheTeamsAndTheLevelRightAboveThem), _) => "keeps only the levels a demo starts from",
            (nameof(IDemoLevels.ALevelAboveTheOneRightAboveTheTeams), _) => "asks for the level on top",
            (nameof(IConnectionStore.Add), [WorkTrackingSystemConnection]) => "adds a connection",
            (nameof(IConnectionStore.Remove), [int]) when port == typeof(IConnectionStore) => "removes a connection",
            (nameof(IConnectionStore.SaveChanges), _) when port == typeof(IConnectionStore) => "saves the connections",
            (nameof(IDeliveryRepository.Add), [Delivery delivery]) => $"adds the delivery {delivery.Name}",
            (nameof(IDeliveryRepository.Save), _) when port == typeof(IDeliveryRepository) => "saves the deliveries",
            (nameof(ISizingLogRepository.Append), _) => "appends a sizing vote",
            _ => null,
        };

        /// <summary>Stands in front of a store, notes each call and passes it on unchanged.</summary>
        public class CallRecorder : DispatchProxy
        {
            public object Inner { get; set; } = null!;

            public Action<string, object?[]> WriteDown { get; set; } = null!;

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                ArgumentNullException.ThrowIfNull(targetMethod);
                WriteDown(targetMethod.Name, args ?? []);
                return targetMethod.Invoke(Inner, BindingFlags.DoNotWrapExceptions, null, args, null);
            }
        }
    }
}
