using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>The container of a test: the real repositories and the two unit ports as the module registers them.</summary>
    internal static class UnitPorts
    {
        public static ServicePortHarness NewHarness() => new(Register);

        public static IUnitReader Reader(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUnitReader>();

        public static IUnitStore Store(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IUnitStore>();

        public static Team ATeam(int number, string name, int connectionId)
            => new() { Id = number, Name = name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };

        public static Portfolio APortfolio(int number, string name, int connectionId)
            => new() { Id = number, Name = name, WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };

        public static Feature AFeature(int number, string name)
            => new() { Id = number, Name = name, ReferenceId = $"F-{number}", Order = "1" };

        public static async Task<int> AConnection(ServicePortHarness harness, params string[] additionalFields)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.AdditionalFieldDefinitions.AddRange(additionalFields.Select(field => new AdditionalFieldDefinition { DisplayName = field, Reference = field }));
            await Stored(harness, context => context.WorkTrackingSystemConnections.Add(connection));

            return connection.Id;
        }

        public static async Task AUnitsStoredOn(ServicePortHarness harness, int connectionId, int teams, int portfolios)
        {
            var other = await AConnection(harness);
            await Stored(harness, context =>
            {
                context.Teams.AddRange(Enumerable.Range(1, teams).Select(number => ATeam(number, $"Crew {number}", connectionId)));
                context.Portfolios.AddRange(Enumerable.Range(1, portfolios).Select(number => APortfolio(number, $"Portfolio {number}", connectionId)));
                context.Teams.Add(ATeam(50, "Elsewhere Crew", other));
                context.Portfolios.Add(APortfolio(50, "Elsewhere Portfolio", other));
            });
        }

        public static async Task Stored(ServicePortHarness harness, Action<LighthouseAppContext> add)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            add(context);
            await context.SaveChangesAsync();
        }

        private static void Register(IServiceCollection services)
        {
            services.AddScoped<TeamRepository>();
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddSingleton(new Moq.Mock<ILicenseService>().Object);
            services.AddSingleton(new Moq.Mock<IWorkTrackingConnectorFactory>().Object);
            services.AddSingleton(new Moq.Mock<IConnectionSaveService>().Object);

            services.AddScoped<IUnitReader, UnitReader>();
            services.AddScoped<IUnitStore, UnitStore>();
        }
    }
}
