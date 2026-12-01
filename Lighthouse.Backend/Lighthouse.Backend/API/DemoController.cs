﻿using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [RbacGuard]
    public class DemoController : ControllerBase
    {
        private readonly IDemoDataService demoDataService;
        private readonly IUnitReader unitReader;
        private readonly ITeamUpdater teamUpdater;
        private readonly IPortfolioUpdater portfolioUpdater;

        public DemoController(
            IDemoDataService demoDataService, IUnitReader unitReader, ITeamUpdater teamUpdater, IPortfolioUpdater portfolioUpdater)
        {
            this.demoDataService = demoDataService;
            this.unitReader = unitReader;
            this.teamUpdater = teamUpdater;
            this.portfolioUpdater = portfolioUpdater;
        }

        [HttpGet("scenarios")]
        public ActionResult<List<DemoDataScenario>> GetScenarios()
        {
            var scenarios = demoDataService.GetAllScenarios();
            return Ok(scenarios);
        }

        [HttpPost("scenarios/{id}/load")]
        public async Task<ActionResult> LoadScenario(int id)
        {
            var scenarios = demoDataService.GetAllScenarios();

            var scenario = scenarios.SingleOrDefault(scenario => scenario.Id == id);

            if (scenario == null)
            {
                return NotFound();
            }

            await LoadScenarios(scenario);

            return Ok();
        }

        private async Task LoadScenarios(params DemoDataScenario[] scenarios)
        {
            await demoDataService.LoadScenarios(scenarios);
            UpdateTeams();
            UpdateProjects();
        }

        private void UpdateProjects()
        {
            var projects = unitReader.AllPortfolios();
            foreach (var project in projects)
            {
                portfolioUpdater.TriggerUpdate(project.Id);
            }
        }

        private void UpdateTeams()
        {
            var teams = unitReader.AllTeams();
            foreach (var team in teams)
            {
                teamUpdater.TriggerUpdate(team.Id);
            }
        }
    }
}
