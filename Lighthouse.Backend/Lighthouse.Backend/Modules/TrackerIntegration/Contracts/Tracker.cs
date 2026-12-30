using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>A tracker as the schema names it, in what is asked and in what is answered.</summary>
    public enum Tracker
    {
        AzureDevOps,
        Jira,
        Linear,
        Csv,
        ServiceNow,
    }

    public static class TrackerNames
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

        public static WorkTrackingSystems ToModel(this Tracker tracker) => tracker switch
        {
            Tracker.AzureDevOps => WorkTrackingSystems.AzureDevOps,
            Tracker.Jira => WorkTrackingSystems.Jira,
            Tracker.Linear => WorkTrackingSystems.Linear,
            Tracker.Csv => WorkTrackingSystems.Csv,
            Tracker.ServiceNow => WorkTrackingSystems.ServiceNow,
        };
#pragma warning restore CS8524
    }
}
