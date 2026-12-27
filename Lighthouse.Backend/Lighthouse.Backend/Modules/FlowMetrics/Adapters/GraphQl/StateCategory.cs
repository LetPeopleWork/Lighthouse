using HotChocolate;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The kind of state an item is in, as the schema names it.</summary>
    public enum StateCategory
    {
        Unknown,
        [GraphQLName("TODO")]
        ToDo,
        Doing,
        Done,
    }

    internal static class StateCategoryNames
    {
#pragma warning disable CS8524 // Every named category has an arm, so a new one stops the build; an int cast outside the enum is no category.
        public static StateCategory ToSchema(this StateCategories category) => category switch
        {
            StateCategories.Unknown => StateCategory.Unknown,
            StateCategories.ToDo => StateCategory.ToDo,
            StateCategories.Doing => StateCategory.Doing,
            StateCategories.Done => StateCategory.Done,
        };
#pragma warning restore CS8524
    }
}
