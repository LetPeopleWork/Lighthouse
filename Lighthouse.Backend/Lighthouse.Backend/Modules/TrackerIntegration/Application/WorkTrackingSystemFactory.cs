using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public class WorkTrackingSystemFactory(ILogger<WorkTrackingSystemFactory> logger) : IWorkTrackingSystemFactory
    {
        private const int DemoConnectionId = 1886;

        // Where the demo files are written differently from what a new CSV connection expects.
        private static readonly Dictionary<string, string> HowTheDemoFilesAreWritten = new()
        {
            [CsvWorkTrackingOptionNames.DateTimeFormat] = "yyyy-MM-dd",
            [CsvWorkTrackingOptionNames.TagSeparator] = "|",
            [CsvWorkTrackingOptionNames.ParentReferenceIdHeader] = "Parent",
            [CsvWorkTrackingOptionNames.StartedDateHeader] = "StartedDate",
            [CsvWorkTrackingOptionNames.ClosedDateHeader] = "ClosedDate",
            [CsvWorkTrackingOptionNames.StateEnteredDateHeader] = "StateEnteredDate",
            [CsvWorkTrackingOptionNames.DependsOnHeader] = "DependsOn",
            [CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo] = bool.TrueString,
        };

        public WorkTrackingSystemConnection CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems workTrackingSystem)
        {
            var newConnection = new WorkTrackingSystemConnection
            {
                Name = $"New {NameOf(workTrackingSystem)} Connection",
                WorkTrackingSystem = workTrackingSystem,
                AuthenticationMethodKey = AuthenticationMethodKeys.GetDefaultForSystem(workTrackingSystem),
            };

            var defaultOptions = CreateOptionsForWorkTrackingSystem(workTrackingSystem);
            newConnection.Options.AddRange(defaultOptions);

            return newConnection;
        }

        private static string NameOf(WorkTrackingSystems tracker)
            => tracker == WorkTrackingSystems.KanbanAsCode ? "Kanban as Code (Folder or git)" : tracker.ToString();

        public WorkTrackingSystemConnection CreateDemoConnection(AdditionalFieldDefinition estimationField)
        {
            var connection = CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
            connection.Id = DemoConnectionId;
            connection.Name = "Demo Data CSV Connector";

            foreach (var (key, value) in HowTheDemoFilesAreWritten)
            {
                connection.Options.Single(option => option.Key == key).Value = value;
            }

            connection.AdditionalFieldDefinitions.Add(estimationField);
            return connection;
        }

        private List<WorkTrackingSystemConnectionOption> CreateOptionsForWorkTrackingSystem(WorkTrackingSystems workTrackingSystem)
        {
            logger.LogDebug("Getting Default WorkTrackingSystemConnectionOption for {WorkTrackingSystem}", workTrackingSystem);

            switch (workTrackingSystem)
            {
                case WorkTrackingSystems.AzureDevOps:
                    return GetOptionsForAzureDevOps();
                case WorkTrackingSystems.Jira:
                    return GetOptionsForJira();
                case WorkTrackingSystems.Linear:
                    return GetOptionsForLinear();
                case WorkTrackingSystems.Csv:
                    return GetOptionsForCsv();
                case WorkTrackingSystems.ServiceNow:
                    return GetOptionsForServiceNow();
                case WorkTrackingSystems.KanbanAsCode:
                    return GetOptionsForKanbanAsCode();
                default:
                    throw new NotSupportedException("Selected Work Tracking System is Not Supported");
            }
        }

        private static List<WorkTrackingSystemConnectionOption> GetOptionsForCsv()
        {
            return
            [
                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.Delimiter,
                    Value = ",",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.DateTimeFormat,
                    Value = "yyyy-MM-dd HH:mm:ss",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.TagSeparator,
                    Value = ";",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.IdHeader,
                    Value = "ID",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.NameHeader,
                    Value = "Name",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.StateHeader,
                    Value = "State",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.TypeHeader,
                    Value = "Type",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.StartedDateHeader,
                    Value = "Started Date",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.ClosedDateHeader,
                    Value = "Closed Date",
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.CreatedDateHeader,
                    Value = "Created Date",
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.StateEnteredDateHeader,
                    Value = string.Empty,
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo,
                    Value = bool.FalseString,
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.ParentReferenceIdHeader,
                    Value = "Parent Reference Id",
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.TagsHeader,
                    Value = "Tags",
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.UrlHeader,
                    Value = "Url",
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.OwningTeamHeader,
                    Value = "Owning Team",
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.EstimatedSizeHeader,
                    Value = "Estimated Size",
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.DependsOnHeader,
                    Value = "Depends On",
                    IsOptional = true,
                }
            ];
        }

        private static List<WorkTrackingSystemConnectionOption> GetOptionsForJira()
        {
            return
            [
                new WorkTrackingSystemConnectionOption
                {
                    Key = JiraWorkTrackingOptionNames.Url,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = JiraWorkTrackingOptionNames.Username,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = true,
                },


                new WorkTrackingSystemConnectionOption
                {
                    Key = JiraWorkTrackingOptionNames.ApiToken,
                    Value = string.Empty,
                    IsSecret = true,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = JiraWorkTrackingOptionNames.RequestTimeoutInSeconds,
                    Value = "100",
                    IsSecret = false,
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = JiraWorkTrackingOptionNames.IssuesPerRequest,
                    Value = "1000",
                    IsSecret = false,
                    IsOptional = true,
                }
            ];
        }

        private static List<WorkTrackingSystemConnectionOption> GetOptionsForAzureDevOps()
        {
            return
            [
                new WorkTrackingSystemConnectionOption
                {
                    Key = AzureDevOpsWorkTrackingOptionNames.Url,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken,
                    Value = string.Empty,
                    IsSecret = true,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = AzureDevOpsWorkTrackingOptionNames.RequestTimeoutInSeconds,
                    Value = "100",
                    IsSecret = false,
                    IsOptional = true,
                }
            ];
        }

        private static List<WorkTrackingSystemConnectionOption> GetOptionsForServiceNow()
        {
            return
            [
                new WorkTrackingSystemConnectionOption
                {
                    Key = ServiceNowWorkTrackingOptionNames.InstanceUrl,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = ServiceNowWorkTrackingOptionNames.Username,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = ServiceNowWorkTrackingOptionNames.Password,
                    Value = string.Empty,
                    IsSecret = true,
                    IsOptional = false,
                }
            ];
        }

        private static List<WorkTrackingSystemConnectionOption> GetOptionsForKanbanAsCode()
        {
            return
            [
                new WorkTrackingSystemConnectionOption
                {
                    Key = CardRepositoryOptionNames.Address,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CardRepositoryOptionNames.Branch,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = true,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CardRepositoryOptionNames.AccessToken,
                    Value = string.Empty,
                    IsSecret = true,
                    IsOptional = false,
                },

                new WorkTrackingSystemConnectionOption
                {
                    Key = CardRepositoryOptionNames.Folder,
                    Value = string.Empty,
                    IsSecret = false,
                    IsOptional = false,
                }
            ];
        }

        private static List<WorkTrackingSystemConnectionOption> GetOptionsForLinear()
        {
            return
            [
                new WorkTrackingSystemConnectionOption
                {
                    Key = LinearWorkTrackingOptionNames.ApiKey,
                    Value = string.Empty,
                    IsSecret = true,
                    IsOptional = false,
                }
            ];
        }
    }
}
