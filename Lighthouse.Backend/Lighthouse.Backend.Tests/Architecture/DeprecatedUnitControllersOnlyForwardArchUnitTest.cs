using System.Reflection;
using Lighthouse.Backend.API;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The old leaf unit and upper unit controllers are kept only so that their deprecated routes still answer: each takes
    /// nothing but the unit controller of its kind and hands every request to it. A deprecated controller that reaches
    /// an application service itself can answer differently from the unit route, so none may.
    /// Read from the compiled production assembly, over every constructor of each old controller.
    /// </summary>
    [TestFixture]
    public class DeprecatedUnitControllersOnlyForwardArchUnitTest
    {
        private const string UnitController = "Lighthouse.Backend.API.UnitController";

        private const string UnitsController = "Lighthouse.Backend.API.UnitsController";

        private static readonly Assembly Product = typeof(TeamController).Assembly;

        [TestCase(typeof(TeamController), UnitController)]
        [TestCase(typeof(PortfolioController), UnitController)]
        [TestCase(typeof(FeatureListController), UnitController)]
        [TestCase(typeof(TeamsController), UnitsController)]
        [TestCase(typeof(PortfoliosController), UnitsController)]
        public void An_old_unit_controller_takes_nothing_but_the_unit_controller_that_serves_its_routes(Type oldController, string forwardsTo)
        {
            var target = Product.GetType(forwardsTo);
            var taken = oldController.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType).Distinct().ToList();

            var fromServices = oldController.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .SelectMany(action => action.GetParameters().Where(parameter => parameter.GetCustomAttribute<FromServicesAttribute>() is not null).Select(parameter => $"{action.Name}({parameter.Name})")).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(taken, Does.Contain(target),
                    $"WHAT: {oldController.Name} does not take {forwardsTo}. WHY: a controller that forwards must hold the one it forwards to. HOW: take {forwardsTo} in the constructor and call it from each action.");
                Assert.That(fromServices, Is.Empty,
                    $"WHAT: these actions of {oldController.Name} take a service from the container: {string.Join(", ", fromServices)}. WHY: that reaches a service without the unit controller. HOW: forward to {forwardsTo} and read nothing else.");
                Assert.That(target, Is.Not.Null,
                    $"WHAT: {forwardsTo} does not exist. WHY: {oldController.Name} can only forward to the controller that serves the unit routes. HOW: add it in the API folder.");
                Assert.That(taken.Where(type => type != target).Select(type => type.Name), Is.Empty,
                    $"WHAT: {oldController.Name} takes these besides {forwardsTo}. WHY: a deprecated controller that reaches a service itself can answer differently from the unit route. HOW: remove them and forward each request to {forwardsTo}.");
            }
        }
    }
}
