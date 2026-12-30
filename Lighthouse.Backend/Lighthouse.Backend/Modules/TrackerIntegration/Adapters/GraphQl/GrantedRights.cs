using Lighthouse.Backend.Models.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>What a sign-in may do with the items in the tracker.</summary>
    public enum GrantedRights
    {
        Read,
        ReadAndWrite,
    }

    internal static class GrantedRightsNames
    {
#pragma warning disable CS8524 // Every named right has an arm, so a new one stops the build; an int cast outside the enum is no right.
        public static GrantedRights ToSchema(this WorkItemRights rights) => rights switch
        {
            WorkItemRights.Read => GrantedRights.Read,
            WorkItemRights.ReadAndWrite => GrantedRights.ReadAndWrite,
        };
#pragma warning restore CS8524
    }
}
