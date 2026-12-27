using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public class ItemsPerDayType : ObjectType<ItemsPerDay>
    {
        protected override void Configure(IObjectTypeDescriptor<ItemsPerDay> descriptor)
        {
            descriptor.Name("ItemsPerDay").BindFieldsExplicitly();
            descriptor.Field(answer => answer.Total).Description("Every item of every day, so an item on two days counts twice.");
            descriptor.Field("days").ResolveWith<ItemsPerDayType>(_ => DaysOf(default!)).Cost(0);
            descriptor.Field(answer => answer.Items).Description("Each item once, however many days it is on.");
            descriptor.Field(answer => answer.BlackoutDays).Description("The days that are blackout days, counted from 0 for the first day of the range.");
        }

        [SafeToCompress]
        public static IEnumerable<DayOfItems> DaysOf([Parent] ItemsPerDay answer) => answer.IdsPerDay.Select(ids => new DayOfItems(ids));
    }
}
