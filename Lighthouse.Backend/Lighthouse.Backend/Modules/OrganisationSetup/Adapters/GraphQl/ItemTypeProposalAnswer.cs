using HotChocolate;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The item types a new connection starts with on one level, possibly none.</summary>
    [GraphQLName("ItemTypeProposal")]
    public sealed record ItemTypeProposalAnswer(int Level, IReadOnlyList<string> Types)
    {
        internal static ItemTypeProposalAnswer Of(ProposedLevel proposed) => new(proposed.Level.ToNumber(), proposed.Types);
    }
}
