using HotChocolate;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportChartsByRole")]
    public sealed record ReportChartsByRoleDetails(IReadOnlyList<ReportTemplateChartDetails> Leaf, IReadOnlyList<ReportTemplateChartDetails> Upper)
    {
        public static ReportChartsByRoleDetails Of(Func<LevelRole, IReadOnlyList<string>> chartKeysOn)
            => new(
                ReportTemplateChartDetails.On(LevelRole.Leaf, chartKeysOn(LevelRole.Leaf)),
                ReportTemplateChartDetails.On(LevelRole.FeatureLevel, chartKeysOn(LevelRole.FeatureLevel)));
    }
}
