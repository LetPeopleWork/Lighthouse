using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    public enum Tracker
    {
        AzureDevOps,
        Jira,
        Linear,
        Csv,
        ServiceNow,
    }

    internal static class TrackerNames
    {
#pragma warning disable CS8524 // Every named tracker has an arm, so a new one stops the build; an int cast outside the enum is no tracker.
        public static Tracker ToSchema(this WorkTrackingSystems tracker) => tracker switch
        {
            WorkTrackingSystems.AzureDevOps => Tracker.AzureDevOps,
            WorkTrackingSystems.Jira => Tracker.Jira,
            WorkTrackingSystems.Linear => Tracker.Linear,
            WorkTrackingSystems.Csv => Tracker.Csv,
            WorkTrackingSystems.ServiceNow => Tracker.ServiceNow,
        };
#pragma warning restore CS8524
    }
}
