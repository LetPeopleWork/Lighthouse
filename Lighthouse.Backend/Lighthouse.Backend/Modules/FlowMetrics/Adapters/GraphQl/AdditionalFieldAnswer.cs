namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What an item holds in one additional field. GraphQL knows no dictionary, so a field names its definition.</summary>
    public sealed record AdditionalFieldAnswer(int DefinitionId, string? Value);
}
