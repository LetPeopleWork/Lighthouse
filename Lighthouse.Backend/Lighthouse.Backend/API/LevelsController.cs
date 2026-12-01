using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [Authorize]
    public class LevelsController(IOrganisationStructureQuery structureQuery) : ControllerBase
    {
        internal const string NotBuiltCode = "levels-not-built";

        private readonly IOrganisationStructureQuery structureQuery = structureQuery ?? throw new ArgumentNullException(nameof(structureQuery));

        [SignedInOnly("The levels of the organisation's structure in its own words, the same for everybody and not specific to any Team or Portfolio.")]
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<LevelView>>> GetLevels(CancellationToken cancellationToken)
        {
            var read = await structureQuery.Structure(cancellationToken);
            return read switch
            {
                StructureRead.Migrated migrated => Ok(migrated.Structure.Levels),
                _ => this.RefusedWithCode(
                    StatusCodes.Status503ServiceUnavailable,
                    NotBuiltCode,
                    "The levels are not built yet.",
                    "The levels are built by a start-up step that has not run yet. Restart Lighthouse and let it start up completely; the levels are there once it has."),
            };
        }
    }
}
