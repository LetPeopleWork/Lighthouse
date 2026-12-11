using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public class PortfolioSettingDto : SettingsOwnerDtoBase
    {
        public PortfolioSettingDto() : base()
        {            
        }

        public PortfolioSettingDto(PortfolioOnItsConnection portfolioOnItsConnection, DefaultSizeGuessValues sizeGuess, IEnumerable<int> leafUnitIds, UnitNames unitNames, ISet<int>? readableTeamIds = null) : base(portfolioOnItsConnection)
        {
            var portfolio = portfolioOnItsConnection.Portfolio;
            UsePercentileToCalculateDefaultAmountOfWorkItems = sizeGuess.UsePercentileToCalculateDefaultAmountOfWorkItems;
            DefaultAmountOfWorkItemsPerFeature = sizeGuess.DefaultAmountOfWorkItemsPerFeature;
            InfersDefaultFeatureSize = sizeGuess.InfersDefaultFeatureSize;
            DefaultWorkItemPercentile = sizeGuess.DefaultWorkItemPercentile;
            PercentileHistoryInDays = sizeGuess.PercentileHistoryInDays;
            OverrideRealChildCountStates = [.. sizeGuess.OverrideRealChildCountStates];
            DoneItemsCutoffDays = portfolio.DoneItemsCutoffDays;
            ConcurrencyToken = portfolio.ConcurrencyToken;

            InvolvedTeams.AddRange(DtoExtensions.CreateInvolvedTeamDtos(leafUnitIds, unitNames, readableTeamIds));

            if (portfolio.OwningTeam != null
                && (readableTeamIds is null || readableTeamIds.Contains(portfolio.OwningTeam.Id)))
            {
                var owningTeam = portfolio.OwningTeam;
                OwningTeam = new EntityReferenceDto(owningTeam.Id, owningTeam.Name);
            }

            SizeEstimateAdditionalFieldDefinitionId = portfolioOnItsConnection.SizeEstimateAdditionalFieldDefinitionId;
            SizeEstimateSource = portfolio.SizeEstimateFieldSource;
            SizeEstimateDefaultName = portfolioOnItsConnection.SizeEstimateFieldDefaultName;
            FeatureOwnerAdditionalFieldDefinitionId = portfolioOnItsConnection.FeatureOwnerAdditionalFieldDefinitionId;
            FeatureOwnerSource = portfolio.FeatureOwnerFieldSource;
            FeatureOwnerDefaultName = portfolioOnItsConnection.FeatureOwnerFieldDefaultName;
            DependencyOverrideAdditionalFieldDefinitionId = portfolioOnItsConnection.DependencyOverrideAdditionalFieldDefinitionId;
            DependencyFieldSource = portfolio.DependencyFieldSource;
            DependencyFieldDefaultName = portfolioOnItsConnection.DependencyFieldDefaultName;
            IgnoreDependencies = portfolio.IgnoreDependencies;
            DataRetrievalSchema = DataRetrievalSchemaDto.ForPortfolio(portfolioOnItsConnection.Connection.WorkTrackingSystem);
        }

        public List<string> OverrideRealChildCountStates { get; set; } = [];

        [JsonRequired]
        public bool UsePercentileToCalculateDefaultAmountOfWorkItems { get; set; }

        [JsonRequired]
        public int DefaultWorkItemPercentile { get; set; }

        [JsonRequired]
        public int? PercentileHistoryInDays { get; set; }

        [JsonRequired]
        public int DefaultAmountOfWorkItemsPerFeature { get; set; }

        public int? SizeEstimateAdditionalFieldDefinitionId { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter<SettingSource>))]
        public SettingSource? SizeEstimateSource { get; set; }

        public string? SizeEstimateDefaultName { get; private set; }

        public int DoneItemsCutoffDays { get; set; } = 365;

        public List<EntityReferenceDto> InvolvedTeams { get; set; } = new List<EntityReferenceDto>();

        public EntityReferenceDto? OwningTeam { get; set; }

        public int? FeatureOwnerAdditionalFieldDefinitionId { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter<SettingSource>))]
        public SettingSource? FeatureOwnerSource { get; set; }

        public string? FeatureOwnerDefaultName { get; private set; }

        public int? DependencyOverrideAdditionalFieldDefinitionId { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter<SettingSource>))]
        public SettingSource? DependencyFieldSource { get; set; }

        public string? DependencyFieldDefaultName { get; private set; }

        // Nullable rather than required, because every payload written before this setting existed omits
        // it - our own end-to-end helpers, the command line client, and whatever anyone has scripted.
        // Absent keeps what the Portfolio holds, so a script that does not know the switch cannot turn it
        // off; a new Portfolio holds "acts on its dependencies", which is what one did before the setting
        // was there. Demanding the field instead turns every saved payload into a 400.
        public bool? IgnoreDependencies { get; set; }

        // Absent keeps what the Portfolio holds, so an older payload cannot switch inferred sizing off.
        public bool? InfersDefaultFeatureSize { get; set; }
    }
}
