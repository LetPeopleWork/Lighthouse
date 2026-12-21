namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>
    /// Where a level sits for the types a new connection starts with. The mapping's Domain reaches no published
    /// contract, so the application says which of these a level's position is.
    /// </summary>
    public enum ProposalPlace
    {
        Leaf,
        RightAboveTheLeaf,
        Higher,
    }
}
