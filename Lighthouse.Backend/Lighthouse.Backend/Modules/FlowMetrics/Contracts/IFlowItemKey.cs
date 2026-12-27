namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>What another context needs to add something of its own to a row of items.</summary>
    public interface IFlowItemKey
    {
        /// <summary>Null for a Work Item, whose number may also be the number of a Feature.</summary>
        int? FeatureId { get; }
    }
}
