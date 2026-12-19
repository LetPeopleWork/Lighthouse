using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Licensing.Adapters.Http;

public class LicenseGuardAttributeTest
{
    private Mock<ILicenseService> licenseServiceMock = null!;
    private Mock<IUnitReader> unitReaderMock = null!;
    private AuthorizationFilterContext context = null!;

    [SetUp]
    public void Setup()
    {
        licenseServiceMock = new Mock<ILicenseService>();
        unitReaderMock = new Mock<IUnitReader>();

        var services = new ServiceCollection();
        services.AddSingleton(licenseServiceMock.Object);
        services.AddSingleton(unitReaderMock.Object);
        services.AddSingleton(TheOrganisationCallsItsUnits(unitReaderMock.Object));

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider()
        };

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor());

        context = new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
    }

    [Test]
    public async Task LicenseGuard_RequirePremium_UserIsPremium_AllowsExecution()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);

        var attribute = new LicenseGuardAttribute { RequirePremium = true };

        await attribute.OnAuthorizationAsync(context);

        Assert.That(context.Result, Is.Null);
    }

    [Test]
    public async Task LicenseGuard_RequirePremium_UserIsNotPremium_ReturnsForbid()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);

        var attribute = new LicenseGuardAttribute { RequirePremium = true };

        await attribute.OnAuthorizationAsync(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Result, Is.InstanceOf<ObjectResult>());
            Assert.That(((ObjectResult)context.Result).Value?.ToString(), Does.Contain("Access Denied: Premium Features Required"));
            Assert.That(((ObjectResult)context.Result).StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }
    }

    [Test]
    public async Task LicenseGuard_TeamLimitExceeded_ReturnsForbid()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.TeamCount()).Returns(5); // more than allowed

        var attribute = new LicenseGuardAttribute { CheckTeamConstraint = true };

        await attribute.OnAuthorizationAsync(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Result, Is.InstanceOf<ObjectResult>());
            Assert.That(((ObjectResult)context.Result).Value?.ToString(), Is.EqualTo("Free users can use up to 3 Squads."));
            Assert.That(((ObjectResult)context.Result).StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }
    }

    [Test]
    public async Task LicenseGuard_TeamLimitNotExceeded_AllowsExecution()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.TeamCount()).Returns(2);

        var attribute = new LicenseGuardAttribute { CheckTeamConstraint = true };

        await attribute.OnAuthorizationAsync(context);

        Assert.That(context.Result, Is.Null);
    }

    [Test]
    public async Task LicenseGuard_ProjectLimitExceeded_ReturnsBadRequest()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.PortfolioCount()).Returns(2);

        var attribute = new LicenseGuardAttribute { CheckUpperUnitConstraint = true };

        await attribute.OnAuthorizationAsync(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Result, Is.InstanceOf<ObjectResult>());
            Assert.That(((ObjectResult)context.Result).Value?.ToString(), Is.EqualTo("Free users can use up to 1 Initiative."));
            Assert.That(((ObjectResult)context.Result).StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
        }
    }

    [Test]
    public async Task LicenseGuard_WithoutLimitFlags_AllowsExecutionWhateverTheCounts()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.TeamCount()).Returns(50);
        unitReaderMock.Setup(r => r.PortfolioCount()).Returns(50);

        await new LicenseGuardAttribute().OnAuthorizationAsync(context);

        Assert.That(context.Result, Is.Null);
    }

    [Test]
    public async Task LicenseGuard_TeamCountExactlyAtTheLimit_AllowsExecution()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.TeamCount()).Returns(3);

        await new LicenseGuardAttribute { CheckTeamConstraint = true }.OnAuthorizationAsync(context);

        Assert.That(context.Result, Is.Null);
    }

    [Test]
    public async Task LicenseGuard_PortfolioCountExactlyAtTheLimit_AllowsExecution()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.PortfolioCount()).Returns(1);

        await new LicenseGuardAttribute { CheckUpperUnitConstraint = true }.OnAuthorizationAsync(context);

        Assert.That(context.Result, Is.Null);
    }

    [Test]
    public async Task LicenseGuard_RepositoryNotRegistered_ReturnsServerError()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        var services = new ServiceCollection();
        services.AddSingleton(licenseServiceMock.Object);
        context.HttpContext.RequestServices = services.BuildServiceProvider();

        await new LicenseGuardAttribute { CheckTeamConstraint = true }.OnAuthorizationAsync(context);

        Assert.That(((StatusCodeResult)context.Result!).StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
    }

    [Test]
    public async Task LicenseGuard_BeforeTheLevelsAreBuilt_RefusesWithAServerErrorInsteadOfGuessing()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        unitReaderMock.Setup(r => r.TeamCount()).Returns(4);
        var structure = new Mock<IOrganisationStructureQuery>();
        structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.NotMigrated());
        var services = new ServiceCollection();
        services.AddSingleton(licenseServiceMock.Object);
        services.AddSingleton(unitReaderMock.Object);
        services.AddSingleton(structure.Object);
        context.HttpContext.RequestServices = services.BuildServiceProvider();

        await new LicenseGuardAttribute { CheckTeamConstraint = true }.OnAuthorizationAsync(context);

        Assert.That((context.Result as StatusCodeResult)?.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError), "WHAT: before the levels are built the guard still counted the units. WHY: only the structure says which level a route changes and how many units it holds, and a guess can let a change through. HOW: answer 500 when the structure cannot say.");
    }

    [Test]
    public async Task LicenseGuard_ChangeOfAnUpperUnitOnAHigherLevelThroughTheLegacyRoute_IsJudgedOnThatLevelAndRefused()
    {
        TheLegacyRouteNames(upperUnitId: 31, unitsOnLevel: (LevelId.FromNumber(3), 31));

        await new LicenseGuardAttribute { CheckUpperUnitConstraint = true, UnitIdRouteKey = "portfolioId" }.OnAuthorizationAsync(context);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((ObjectResult)context.Result!).StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden), "WHAT: a change of a level-3 unit through the legacy route was let through. WHY: the guard judged it as a level-2 unit, and level 2 holds one unit. HOW: read the stored unit's own level and judge on its place.");
            Assert.That(((ObjectResult)context.Result).Value, Is.EqualTo("Free users cannot add or change Programs."));
        }
    }

    [Test]
    public async Task LicenseGuard_ChangeOfAnUpperUnitRightAboveTheTeamsThroughTheLegacyRoute_PassesWhileTheLevelHoldsOneUnit()
    {
        TheLegacyRouteNames(upperUnitId: 21, unitsOnLevel: (LevelId.FromNumber(3), 31));

        await new LicenseGuardAttribute { CheckUpperUnitConstraint = true, UnitIdRouteKey = "portfolioId" }.OnAuthorizationAsync(context);

        Assert.That(context.Result, Is.Null);
    }

    [Test]
    public async Task LicenseGuard_ChangeOfAnUpperUnitWhoseLevelTheStructureDoesNotHold_RefusesWithAServerError()
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        var onAMissingLevel = new Portfolio { Id = 51 };
        onAMissingLevel.PlaceOnUpperLevel(LevelId.FromNumber(5));
        unitReaderMock.Setup(r => r.FindUpperUnit(51)).Returns(onAMissingLevel);
        var structure = new Mock<IOrganisationStructureQuery>();
        structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView(
        [
            new LevelView(LevelId.Team, 1, "Squad", "Squads", "Work Item", "Work Items") { UnitCount = 2 },
            new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Feature", "Features") { UnitCount = 1 },
        ])));
        var services = new ServiceCollection();
        services.AddSingleton(licenseServiceMock.Object);
        services.AddSingleton(unitReaderMock.Object);
        services.AddSingleton(structure.Object);
        context.HttpContext.RequestServices = services.BuildServiceProvider();
        context.RouteData.Values["portfolioId"] = "51";

        await new LicenseGuardAttribute { CheckUpperUnitConstraint = true, UnitIdRouteKey = "portfolioId" }.OnAuthorizationAsync(context);

        Assert.That((context.Result as StatusCodeResult)?.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError), "WHAT: a stored unit on a level the structure does not hold was let through. WHY: the guard cannot judge a place it cannot find, and a guess can let a change through. HOW: answer 500 when the structure cannot say.");
    }

    private void TheLegacyRouteNames(int upperUnitId, (LevelId Level, int Id) unitsOnLevel)
    {
        licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(false);
        var levelTwo = new Portfolio { Id = 21 };
        var levelThree = new Portfolio { Id = unitsOnLevel.Id };
        levelThree.PlaceOnUpperLevel(unitsOnLevel.Level);
        unitReaderMock.Setup(r => r.FindUpperUnit(21)).Returns(levelTwo);
        unitReaderMock.Setup(r => r.FindUpperUnit(unitsOnLevel.Id)).Returns(levelThree);
        var structure = new Mock<IOrganisationStructureQuery>();
        structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView(
        [
            new LevelView(LevelId.Team, 1, "Squad", "Squads", "Work Item", "Work Items") { UnitCount = 2 },
            new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Feature", "Features") { UnitCount = 1 },
            new LevelView(unitsOnLevel.Level, 3, "Program", "Programs", "Initiative", "Initiatives") { UnitCount = 1 },
        ])));
        var services = new ServiceCollection();
        services.AddSingleton(licenseServiceMock.Object);
        services.AddSingleton(unitReaderMock.Object);
        services.AddSingleton(structure.Object);
        context.HttpContext.RequestServices = services.BuildServiceProvider();
        context.RouteData.Values["portfolioId"] = upperUnitId.ToString();
    }

    private static IOrganisationStructureQuery TheOrganisationCallsItsUnits(IUnitReader units)
    {
        var structure = new Mock<IOrganisationStructureQuery>();
        structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(() => new StructureRead.Migrated(new OrganisationStructureView(
        [
            new LevelView(LevelId.Team, 1, "Squad", "Squads", "Work Item", "Work Items") { UnitCount = units.TeamCount() },
            new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Feature", "Features") { UnitCount = units.PortfolioCount() },
        ])));
        return structure.Object;
    }
}
