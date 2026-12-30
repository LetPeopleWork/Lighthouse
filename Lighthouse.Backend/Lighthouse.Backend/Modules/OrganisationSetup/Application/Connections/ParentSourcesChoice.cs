using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>What a save means for a default that holds a list of parent sources; Outcome is null when it clears the default.</summary>
    public sealed record ParentSourcesChoice(ParentSourcesOutcome? Outcome);
}
