using HotChocolate.Types;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>What may still be created for a unit.</summary>
    public class ReportCreationType : ObjectType<ReportCreation>
    {
        protected override void Configure(IObjectTypeDescriptor<ReportCreation> descriptor)
        {
            descriptor.Name("ReportCreation").BindFieldsExplicitly();
            descriptor.Field(creation => creation.BlockedByLimit);
            descriptor.Field(creation => creation.FreeLimit);
            descriptor.Field(creation => creation.BlockedTemplateKeys);
        }
    }
}
