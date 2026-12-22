using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.API.DTO
{
    public class WorkTrackingSystemConnectionDto
    {
        public WorkTrackingSystemConnectionDto()
        {
        }


        public WorkTrackingSystemConnectionDto(WorkTrackingSystemConnection workTrackingSystemConnection)
            : this(workTrackingSystemConnection, workTrackingSystemConnection.AdditionalFieldDefinitions)
        {
        }

        public WorkTrackingSystemConnectionDto(
            WorkTrackingSystemConnection workTrackingSystemConnection,
            OAuthCredential? oAuthCredential)
            : this(workTrackingSystemConnection, oAuthCredential, secretReader: null)
        {
        }

        /// <summary>A connection shown with the additional fields a reader is meant to see, instead of the stored ones.</summary>
        public WorkTrackingSystemConnectionDto(
            WorkTrackingSystemConnection workTrackingSystemConnection,
            IEnumerable<AdditionalFieldDefinition> additionalFieldsAsServed)
            : this(workTrackingSystemConnection, secretReader: null, additionalFieldsAsServed)
        {
        }

        /// <summary>A connection whose sign-in was looked up; null says that none is stored. The other answers did not look and say nothing about it.</summary>
        public WorkTrackingSystemConnectionDto(
            WorkTrackingSystemConnection workTrackingSystemConnection,
            OAuthCredential? oAuthCredential,
            ICryptoService? secretReader)
            : this(workTrackingSystemConnection, secretReader, workTrackingSystemConnection.AdditionalFieldDefinitions)
        {
            var signsIn = AuthenticationMethodSchema.SignsInAtTheTracker(workTrackingSystemConnection);
            if (oAuthCredential is null)
            {
                RequiresReconnect = signsIn;
                return;
            }

            RequiresReconnect = oAuthCredential.Status is OAuthCredentialStatus.RefreshFailed or OAuthCredentialStatus.Disconnected;
            if (signsIn)
            {
                GrantedRights = oAuthCredential.ConsentedRightsOn(workTrackingSystemConnection);
                NeedsWriteConsent = oAuthCredential.LacksRightsFor(workTrackingSystemConnection);
            }
        }

        private WorkTrackingSystemConnectionDto(
            WorkTrackingSystemConnection workTrackingSystemConnection,
            ICryptoService? secretReader,
            IEnumerable<AdditionalFieldDefinition> additionalFields)
        {
            Id = workTrackingSystemConnection.Id;
            Name = workTrackingSystemConnection.Name;
            WorkTrackingSystem = workTrackingSystemConnection.WorkTrackingSystem;
            AuthenticationMethodKey = workTrackingSystemConnection.AuthenticationMethodKey;
            AuthenticationMethodDisplayName = AuthenticationMethodSchema.GetDisplayName(
                workTrackingSystemConnection.WorkTrackingSystem,
                workTrackingSystemConnection.AuthenticationMethodKey);
            AvailableAuthenticationMethods = AuthenticationMethodSchema
                .GetMethodsForSystem(workTrackingSystemConnection.WorkTrackingSystem)
                .Select(AuthenticationMethodDto.FromSchema)
                .ToList();
            Options.AddRange(workTrackingSystemConnection.Options.Select(o => new WorkTrackingSystemConnectionOptionDto(o, secretReader)));
            AdditionalFieldDefinitions = [.. additionalFields.Select(f => new AdditionalFieldDefinitionDto(f))];
            WriteBackMappingDefinitions = [.. workTrackingSystemConnection.WriteBackMappingDefinitions.Select(m => new WriteBackMappingDefinitionDto(m))];

            RequiresReconnect = false;
            ConcurrencyToken = workTrackingSystemConnection.ConcurrencyToken;
            Defaults = new ConnectionDefaultsDto(workTrackingSystemConnection);
            SupportedDefaults = [.. SupportedConnectionDefaults.For(workTrackingSystemConnection.WorkTrackingSystem).Select(NameOf)];
            HighestFillablePlace = HighestFillablePlaceOf(workTrackingSystemConnection.WorkTrackingSystem);
        }

        [JsonRequired]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        [JsonRequired]
        public WorkTrackingSystems WorkTrackingSystem { get; set; }

        [JsonRequired]
        public string AuthenticationMethodKey { get; set; } = string.Empty;

        public string AuthenticationMethodDisplayName { get; set; } = string.Empty;

        public List<AuthenticationMethodDto> AvailableAuthenticationMethods { get; set; } = [];

        public List<WorkTrackingSystemConnectionOptionDto> Options
        {
            get;
            set
            {
                field = value;
                optionsWereSent = true;
            }
        } = [];

        private bool optionsWereSent;

        /// <summary>The body did not mention its options at all, which is not the same as sending an empty list.</summary>
        [JsonIgnore]
        public bool LeavesTheOptionsOut => !optionsWereSent && Options.Count == 0;

        /// <summary>Absent or null on a save leaves every field as stored; a present list, empty included, is merged. An answer always carries it.</summary>
        public List<AdditionalFieldDefinitionDto>? AdditionalFieldDefinitions { get; set; }

        /// <summary>Absent or null on a save leaves every mapping as stored; a present list, empty included, is merged. An answer always carries it.</summary>
        public List<WriteBackMappingDefinitionDto>? WriteBackMappingDefinitions { get; set; }

        public bool? RequiresReconnect { get; set; }

        // Only an Azure DevOps or Jira OAuth sign-in records its rights. The setters are private so a saved body cannot
        // claim rights its sign-in was not granted.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public WorkItemRights? GrantedRights { get; private set; }

        public bool NeedsWriteConsent { get; private set; }

        public Guid? ConcurrencyToken { get; set; }

        // Nested so that a save leaving it out keeps every default, while a null inside it clears one.
        public ConnectionDefaultsDto? Defaults { get; set; }

        // The setter is private so a saved body cannot claim what its tracker offers.
        public List<string> SupportedDefaults { get; private set; } = [];

        // The place of the highest level the tracker can fill, or null when it fills every level. The setter is private
        // so a saved body cannot claim what its tracker fills.
        public int? HighestFillablePlace { get; private set; }

        public static int? HighestFillablePlaceOf(WorkTrackingSystems tracker)
            => LevelReach.For(tracker) is LevelReach.UpTo upTo ? upTo.Highest.Place : null;

        public static string NameOf(ConnectionDefaultSetting setting) => JsonNamingPolicy.CamelCase.ConvertName(setting.ToString());

        // Only the list of connections says who uses each one. The setter is private so a saved body that
        // still carries the counts it was read with cannot bind them back.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ConnectionUsageDto? UsedBy { get; private set; }

        public WorkTrackingSystemConnectionDto WithUsage(ConnectionUsage usage, IReadOnlyList<FollowerGroup> followerGroups)
        {
            UsedBy = new ConnectionUsageDto(usage.Teams, usage.Portfolios, ConnectionFollowers.CountedFrom(followerGroups), [.. followerGroups.Select(FollowerGroupDto.From)]);
            return this;
        }
    }
}
