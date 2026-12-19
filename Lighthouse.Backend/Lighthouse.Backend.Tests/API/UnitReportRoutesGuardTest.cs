using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Microsoft.AspNetCore.Mvc.Routing;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The level routes of a unit's reports and notes check the same access as the unit itself: reading needs read access and
    /// changing needs write access, on the unit the route's level and number name.
    /// </summary>
    public class UnitReportRoutesGuardTest
    {
        [TestCase(typeof(UnitReportsController))]
        [TestCase(typeof(UnitReportNotesController))]
        public void Every_action_checks_read_or_write_access_on_the_unit_its_level_and_number_name(Type controller)
        {
            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any())
                .ToList();

            var guards = actions.Select(action => (
                    Action: action.Name,
                    Guard: action.GetCustomAttribute<RbacGuardAttribute>() ?? controller.GetCustomAttribute<RbacGuardAttribute>(),
                    Reads: action.GetCustomAttribute<HttpMethodAttribute>()!.HttpMethods.All(verb => verb == "GET")))
                .Select(found => (
                    found.Action,
                    Expected: (found.Reads ? RbacGuardRequirement.TeamRead : RbacGuardRequirement.TeamWrite, "levelId", "unitId"),
                    Actual: found.Guard is null ? ((RbacGuardRequirement, string?, string?)?)null : (found.Guard.Requirement, found.Guard.LevelRouteKey, found.Guard.ScopeIdRouteKey)))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(actions, Is.Not.Empty, $"WHAT: {controller.Name} has no actions. WHY: the guard check would pass on nothing. HOW: keep the report routes on this controller.");
                foreach (var (action, expected, actual) in guards)
                {
                    Assert.That(actual, Is.EqualTo(expected), $"WHAT: {controller.Name}.{action} is guarded by {actual?.ToString() ?? "nothing"}, not {expected}. WHY: a reader of a unit may read its reports and only a writer may change them, on the unit the route names. HOW: guard the controller with [RbacGuard(TeamRead, LevelRouteKey = \"levelId\", ScopeIdRouteKey = \"unitId\")] and each write action with TeamWrite and the same keys.");
                }
            }
        }
    }
}
