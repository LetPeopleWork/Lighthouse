using System.Reflection;
using Lighthouse.Backend.API;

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
        [TestCase(typeof(TeamsController), UnitsController)]
        [TestCase(typeof(PortfoliosController), UnitsController)]
        public void An_old_unit_controller_takes_nothing_but_the_unit_controller_that_serves_its_routes(Type oldController, string forwardsTo)
        {
            var target = Product.GetType(forwardsTo);
            var taken = oldController.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType).Distinct().ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(target, Is.Not.Null,
                    $"WHAT: {forwardsTo} does not exist. WHY: {oldController.Name} can only forward to the controller that serves the unit routes. HOW: add it in the API folder.");
                Assert.That(taken.Where(type => type != target).Select(type => type.Name), Is.Empty,
                    $"WHAT: {oldController.Name} takes these besides {forwardsTo}. WHY: a deprecated controller that reaches a service itself can answer differently from the unit route. HOW: remove them and forward each request to {forwardsTo}.");
            }
        }
    }
}
