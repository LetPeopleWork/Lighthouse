using System.Globalization;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// An installation of the previous release as its refresh settings page left it: the six refresh rows, and one
    /// Team and one Portfolio on one Jira connection to refresh.
    /// </summary>
    public static class PreviousReleaseRefreshSettings
    {
        private static readonly string[] ToDo = ["To Do"];

        private static readonly string[] Doing = ["In Progress"];

        private static readonly string[] Done = ["Done"];

        private static readonly string[] RefreshSettingKeys =
        [
            AppSettingKeys.TeamDataRefreshInterval,
            AppSettingKeys.TeamDataRefreshAfter,
            AppSettingKeys.TeamDataRefreshStartDelay,
            AppSettingKeys.FeaturesRefreshInterval,
            AppSettingKeys.FeaturesRefreshAfter,
            AppSettingKeys.FeaturesRefreshStartDelay,
        ];

        /// <summary>The six refresh rows of the previous release, as its settings page stored them, in place of any the database already has.</summary>
        public static void WriteTheRefreshSettingsOfThePreviousRelease(IServiceProvider services, RefreshSettings teams, RefreshSettings features)
        {
            RemoveTheRefreshSettingsOfThePreviousRelease(services);

            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            dbContext.AppSettings.AddRange(
                new AppSetting { Id = 0, Key = AppSettingKeys.TeamDataRefreshInterval, Value = teams.Interval.ToString(CultureInfo.InvariantCulture) },
                new AppSetting { Id = 1, Key = AppSettingKeys.TeamDataRefreshAfter, Value = teams.RefreshAfter.ToString(CultureInfo.InvariantCulture) },
                new AppSetting { Id = 2, Key = AppSettingKeys.TeamDataRefreshStartDelay, Value = teams.StartDelay.ToString(CultureInfo.InvariantCulture) },
                new AppSetting { Id = 3, Key = AppSettingKeys.FeaturesRefreshInterval, Value = features.Interval.ToString(CultureInfo.InvariantCulture) },
                new AppSetting { Id = 4, Key = AppSettingKeys.FeaturesRefreshAfter, Value = features.RefreshAfter.ToString(CultureInfo.InvariantCulture) },
                new AppSetting { Id = 5, Key = AppSettingKeys.FeaturesRefreshStartDelay, Value = features.StartDelay.ToString(CultureInfo.InvariantCulture) });
            dbContext.SaveChanges();
        }

        /// <summary>None of the six refresh rows, as a new Postgres database starts.</summary>
        public static void RemoveTheRefreshSettingsOfThePreviousRelease(IServiceProvider services)
        {
            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            dbContext.AppSettings.RemoveRange(dbContext.AppSettings.Where(setting => RefreshSettingKeys.Contains(setting.Key)));
            dbContext.SaveChanges();
        }

        /// <summary>One Team and one Portfolio on one Jira connection, as the previous release stored them.</summary>
        public static void WriteOneTeamAndOnePortfolio(IServiceProvider services)
        {
            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            var jira = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            jira.Name = "letpeoplework.atlassian.net";
            dbContext.WorkTrackingSystemConnections.Add(jira);
            dbContext.SaveChanges();

            dbContext.Teams.Add(new Team
            {
                Name = "Payments",
                WorkTrackingSystemConnectionId = jira.Id,
                DataRetrievalValue = TrackerRecords.PaymentsQuery,
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = [.. ToDo],
                DoingStates = [.. Doing],
                DoneStates = [.. Done],
                ThroughputHistory = 30,
            });
            dbContext.Portfolios.Add(new Portfolio
            {
                Name = "Checkout",
                WorkTrackingSystemConnectionId = jira.Id,
                DataRetrievalValue = TrackerRecords.CheckoutQuery,
                WorkItemTypes = ["Epic"],
                ToDoStates = [.. ToDo],
                DoingStates = [.. Doing],
                DoneStates = [.. Done],
            });
            dbContext.SaveChanges();
        }
    }
}
