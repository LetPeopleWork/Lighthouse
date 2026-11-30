using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Licensing.Adapters.Http
{
    /// <summary>
    /// The guard's answer when something it needs is missing, when a premium refusal meets a limit check, and when the
    /// organisation's structure has no words for the level it counts.
    /// </summary>
    [TestFixture]
    public class LicenseGuardAttributeRefusalTest
    {
        [Test]
        public async Task Without_a_licence_service_the_guard_answers_500()
        {
            var context = ContextWith(new ServiceCollection());

            await new LicenseGuardAttribute { RequirePremium = true }.OnAuthorizationAsync(context);

            Assert.That((context.Result as StatusCodeResult)?.StatusCode, Is.EqualTo(500), "WHAT: the guard let a request through with no licence service. WHY: it cannot tell a free licence from a premium one. HOW: answer 500.");
        }

        [Test]
        public async Task A_premium_refusal_is_not_replaced_by_the_limit_message()
        {
            var services = FreeLicence();
            services.AddSingleton(TeamsCounted(10));
            services.AddSingleton(StructureOf(new StructureRead.NotMigrated()));
            var context = ContextWith(services);

            await new LicenseGuardAttribute { RequirePremium = true, CheckTeamConstraint = true }.OnAuthorizationAsync(context);

            Assert.That((context.Result as ObjectResult)?.Value, Is.EqualTo("Access Denied: Premium Features Required"), "WHAT: a premium route told a free user about the Team limit. WHY: the premium refusal is the answer and ends the check. HOW: return after the premium refusal.");
        }

        [Test]
        public async Task Without_the_structure_query_the_limit_check_answers_500()
        {
            var services = FreeLicence();
            services.AddSingleton(TeamsCounted(0));
            var context = ContextWith(services);

            await new LicenseGuardAttribute { CheckTeamConstraint = true }.OnAuthorizationAsync(context);

            Assert.That((context.Result as StatusCodeResult)?.StatusCode, Is.EqualTo(500), "WHAT: the limit check ran without the structure query. WHY: it cannot name the unit in a refusal. HOW: answer 500 when either the repository or the structure query is missing.");
        }

        [Test]
        public async Task A_structure_without_the_counted_level_names_the_unit_by_its_level_key()
        {
            var services = FreeLicence();
            services.AddSingleton(TeamsCounted(10));
            services.AddSingleton(StructureOf(new StructureRead.Migrated(new OrganisationStructureView(
            [
                new LevelView(UnitId.PortfolioLevel, 1, "Initiative", "Initiatives", "Feature", "Features"),
            ]))));
            var context = ContextWith(services);

            await new LicenseGuardAttribute { CheckTeamConstraint = true }.OnAuthorizationAsync(context);

            Assert.That((context.Result as ObjectResult)?.Value, Is.EqualTo("Free users can use up to 3 Teams."), "WHAT: the refusal failed when the structure had no Team level. WHY: the level key still names the unit. HOW: fall back to the level key when no level matches.");
        }

        private static ServiceCollection FreeLicence()
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
            var services = new ServiceCollection();
            services.AddSingleton(licence.Object);
            return services;
        }

        private static IRepository<Team> TeamsCounted(int count)
        {
            var teams = new Mock<IRepository<Team>>();
            teams.Setup(repository => repository.GetAll()).Returns(Enumerable.Range(1, count).Select(id => new Team { Id = id, Name = $"Team {id}" }).AsQueryable());
            return teams.Object;
        }

        private static IOrganisationStructureQuery StructureOf(StructureRead read)
        {
            var structure = new Mock<IOrganisationStructureQuery>();
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(read);
            return structure.Object;
        }

        private static AuthorizationFilterContext ContextWith(ServiceCollection services)
        {
            var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            return new AuthorizationFilterContext(new ActionContext(httpContext, new RouteData(), new ActionDescriptor()), []);
        }
    }
}
