namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// The contexts that can own a table. The names of the first ten equal the folder names under Modules, because the ownership
    /// check compares the two. Platform is the lane of composition-root infrastructure that is no context.
    /// </summary>
    public enum OwningContext
    {
        Access,
        FlowMetrics,
        Forecasting,
        Licensing,
        OrganisationSetup,
        Promises,
        Refinement,
        Reports,
        TrackerIntegration,
        WorkItems,
        Platform,
    }
}
