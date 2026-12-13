namespace Lighthouse.Backend.Services.Interfaces
{
    /// <summary>The Features, by reference id, a leaf unit has work in progress under today.</summary>
    public sealed record LeafUnitAtWork(int LeafUnitId, IReadOnlyList<string> FeatureReferenceIds);
}
