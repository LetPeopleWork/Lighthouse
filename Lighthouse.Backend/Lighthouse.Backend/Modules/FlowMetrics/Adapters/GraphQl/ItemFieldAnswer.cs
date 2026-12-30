using HotChocolate;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    [GraphQLName("ItemField")]
    public sealed record ItemFieldAnswer(int Id, string Name);
}
