using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    public static class ApiHelpers
    {
        public static async Task<ActionResult<TResult>> GetEntityByIdAnExecuteAction<TResult>(this ControllerBase controller, IConnectionReader connections, int id, Func<WorkTrackingSystemConnection, Task<TResult>> action)
        {
            return await GetEntityByIdAndExecuteActionInternal(controller, connections.Find, id, action);
        }

        public static ActionResult<TResult> GetTeamByIdAnExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, int id, Func<Team, TResult> action)
        {
            return GetEntityByIdAndExecuteActionInternal(controller, units.FindTeam, id, team => Task.FromResult(action(team))).Result;
        }

        public static async Task<ActionResult<TResult>> GetTeamByIdAnExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, int id, Func<Team, Task<TResult>> action)
        {
            return await GetEntityByIdAndExecuteActionInternal(controller, units.FindTeam, id, action);
        }

        public static ActionResult<TResult> GetPortfolioByIdAnExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, int id, Func<Portfolio, TResult> action)
        {
            return GetEntityByIdAndExecuteActionInternal(controller, units.FindPortfolio, id, portfolio => Task.FromResult(action(portfolio))).Result;
        }

        public static async Task<ActionResult<TResult>> GetPortfolioByIdAnExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, int id, Func<Portfolio, Task<TResult>> action)
        {
            return await GetEntityByIdAndExecuteActionInternal(controller, units.FindPortfolio, id, action);
        }

        public static ActionResult<TResult> GetTeamOnItsConnectionAndExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, IConnectionReader connections, int id, Func<TeamOnItsConnection, TResult> action)
        {
            return GetEntityByIdAndExecuteActionInternal(controller, teamId => units.TeamOnItsConnection(connections, teamId), id, team => Task.FromResult(action(team))).Result;
        }

        public static ActionResult<TResult> GetPortfolioOnItsConnectionAndExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, IConnectionReader connections, int id, Func<PortfolioOnItsConnection, TResult> action)
        {
            return GetEntityByIdAndExecuteActionInternal(controller, portfolioId => units.PortfolioOnItsConnection(connections, portfolioId), id, portfolio => Task.FromResult(action(portfolio))).Result;
        }

        public static async Task<ActionResult<TResult>> GetPortfolioOnItsConnectionAndExecuteAction<TResult>(this ControllerBase controller, IUnitReader units, IConnectionReader connections, int id, Func<PortfolioOnItsConnection, Task<TResult>> action)
        {
            return await GetEntityByIdAndExecuteActionInternal(controller, portfolioId => units.PortfolioOnItsConnection(connections, portfolioId), id, action);
        }

        /// <summary>Null when the Team is gone, or its connection is, which takes the Team with it.</summary>
        public static TeamOnItsConnection? TeamOnItsConnection(this IUnitReader units, IConnectionReader connections, int teamId)
            => units.FindTeam(teamId) is { } team && connections.Find(team.WorkTrackingSystemConnectionId) is { } connection
                ? new TeamOnItsConnection(team, connection)
                : null;

        /// <summary>Null when the Portfolio is gone, or its connection is, which takes the Portfolio with it.</summary>
        public static PortfolioOnItsConnection? PortfolioOnItsConnection(this IUnitReader units, IConnectionReader connections, int portfolioId)
            => units.FindPortfolio(portfolioId) is { } portfolio && connections.Find(portfolio.WorkTrackingSystemConnectionId) is { } connection
                ? new PortfolioOnItsConnection(portfolio, connection)
                : null;

        /// <summary>Null when the Team is gone. Its connection is read only when the Team refines, because only then is it used.</summary>
        public static RefinementView? ForStoredTeam(this IRefinementViewQuery refinement, IUnitReader units, IConnectionReader connections, int teamId, string? presentedVoterKey)
        {
            if (units.FindTeam(teamId) is not { } team)
            {
                return null;
            }

            var connection = refinement.Refines(team.Id) ? connections.Find(team.WorkTrackingSystemConnectionId) : null;
            return refinement.ForTeam(team, connection, presentedVoterKey);
        }

        private static async Task<ActionResult<TResult>> GetEntityByIdAndExecuteActionInternal<TResult, TEntity>(ControllerBase controller, Func<int, TEntity?> find, int id, Func<TEntity, Task<TResult>> action) where TEntity : class
        {
            var entity = find(id);
            if (entity == null)
            {
                return controller.NotFound();
            }

            var result = await action(entity);

            return controller.Ok(result);
        }

        public static ObjectResult RefusedWithCode(this ControllerBase controller, int statusCode, string code, string title, string detail)
        {
            var problem = controller.ProblemDetailsFactory.CreateProblemDetails(controller.HttpContext, statusCode: statusCode, title: title, detail: detail);
            problem.Extensions["code"] = code;
            return new ObjectResult(problem) { StatusCode = statusCode };
        }
    }
}