using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>An item in the schema. Its fields are named one by one, so what the row gains later is not published unseen.</summary>
    public class FlowItemType : ObjectType<FlowItem>
    {
        protected override void Configure(IObjectTypeDescriptor<FlowItem> descriptor)
        {
            descriptor.Name("FlowItem").BindFieldsExplicitly();
            descriptor.Field(item => item.Id);
            descriptor.Field(item => item.ReferenceId);
            descriptor.Field(item => item.Name);
            descriptor.Field(item => item.Type);
            descriptor.Field(item => item.State);
            descriptor.Field("stateCategory").ResolveWith<FlowItemType>(_ => StateCategoryOf(default!)).Cost(0);
            descriptor.Field(item => item.Url);
            descriptor.Field(item => item.ParentReferenceId);
            descriptor.Field(item => item.IsFeature);
            descriptor.Field(item => item.IsBlocked);
            descriptor.Field("blockedSince").ResolveWith<FlowItemType>(_ => BlockedSinceOf(default!)).Cost(0);
            descriptor.Field("staleness").ResolveWith<FlowItemType>(_ => StalenessOf(default!)).Cost(0);
            descriptor.Field("startedDate").ResolveWith<FlowItemType>(_ => StartedDateOf(default!)).Cost(0);
            descriptor.Field("closedDate").ResolveWith<FlowItemType>(_ => ClosedDateOf(default!)).Cost(0);
            descriptor.Field("currentStateEnteredAt").ResolveWith<FlowItemType>(_ => CurrentStateEnteredAtOf(default!)).Cost(0);
            descriptor.Field(item => item.StartedDay);
            descriptor.Field(item => item.ClosedDay);
            descriptor.Field(item => item.CurrentStateEnteredDay);
            descriptor.Field(item => item.CycleTime);
            descriptor.Field(item => item.WorkItemAge);
            descriptor.Field("namedCycleTimes").ResolveWith<FlowItemType>(_ => NamedCycleTimesOf(default!)).Cost(0)
                .Description("Only the items of cycleTimes carry them. Empty in every other list, and for an item that reached no end state of a named Cycle Time.");
            descriptor.Field(item => item.Estimate).Description("Null when the unit keeps no estimates.");
            descriptor.Field(item => item.Tags);
            descriptor.Field("additionalFieldValues").ResolveWith<FlowItemType>(_ => AdditionalFieldValuesOf(default!)).Cost(0);
            descriptor.Field(item => item.Size).Description("Null for an item that is not a Feature.");
            descriptor.Field(item => item.OwningUnitName).Description("Null for an item that is not a Feature.");
        }

        [SafeToCompress]
        public static StateCategory StateCategoryOf([Parent] FlowItem item) => item.StateCategory.ToSchema();

        [SafeToCompress]
        public static DateTimeOffset? BlockedSinceOf([Parent] FlowItem item) => InstantOf(item.BlockedSince);

        [SafeToCompress]
        public static FlowItemStaleness StalenessOf([Parent] FlowItem item) => FlowItemStaleness.Of(item.Staleness);

        [SafeToCompress]
        public static DateTimeOffset? StartedDateOf([Parent] FlowItem item) => InstantOf(item.StartedDate);

        [SafeToCompress]
        public static DateTimeOffset? ClosedDateOf([Parent] FlowItem item) => InstantOf(item.ClosedDate);

        [SafeToCompress]
        public static DateTimeOffset? CurrentStateEnteredAtOf([Parent] FlowItem item) => InstantOf(item.CurrentStateEnteredAt);

        [SafeToCompress]
        public static IEnumerable<AdditionalFieldAnswer> AdditionalFieldValuesOf([Parent] FlowItem item)
            => item.AdditionalFieldValues.Select(field => new AdditionalFieldAnswer(field.Key, field.Value));

        [SafeToCompress]
        public static IEnumerable<NamedCycleTimeAnswer> NamedCycleTimesOf([Parent] FlowItem item)
            => item.NamedCycleTimes.Select(named => new NamedCycleTimeAnswer(named.DefinitionId, named.Days, InstantOf(named.EndDate)));

        private static DateTimeOffset? InstantOf(DateTime? stored) => stored is { } moment ? InstantOf(moment) : null;

        // Stored instants are in UTC but do not always say so, and one that does not would be read as the server's local time.
        private static DateTimeOffset InstantOf(DateTime moment) => new(DateTime.SpecifyKind(moment, DateTimeKind.Utc));
    }
}
