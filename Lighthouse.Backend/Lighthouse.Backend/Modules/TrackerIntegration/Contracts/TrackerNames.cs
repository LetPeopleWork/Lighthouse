using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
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
            WorkTrackingSystems.KanbanAsCode => Tracker.KanbanAsCode,
        };

        public static WorkTrackingSystems ToModel(this Tracker tracker) => tracker switch
        {
            Tracker.AzureDevOps => WorkTrackingSystems.AzureDevOps,
            Tracker.Jira => WorkTrackingSystems.Jira,
            Tracker.Linear => WorkTrackingSystems.Linear,
            Tracker.Csv => WorkTrackingSystems.Csv,
            Tracker.ServiceNow => WorkTrackingSystems.ServiceNow,
            Tracker.KanbanAsCode => WorkTrackingSystems.KanbanAsCode,
        };
#pragma warning restore CS8524
    }
}
