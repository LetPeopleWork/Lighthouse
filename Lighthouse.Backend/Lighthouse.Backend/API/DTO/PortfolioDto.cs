using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.API.DTO
{
    public class PortfolioDto : WorkTrackingSystemOptionsOwnerDtoBase
    {
        public PortfolioDto() : base()
        {
        }

        public PortfolioDto(Portfolio portfolio, IReadOnlyList<Feature> features, IFeatureOrdering featureOrdering, UnitNames unitNames, DefaultSizeGuessValues sizeGuess, ISet<int>? readableTeamIds = null) : base(portfolio)
        {
            InvolvedTeams.AddRange(DtoExtensions.CreateInvolvedTeamDtos(Feature.LeafUnitIdsOf(features), unitNames, readableTeamIds));

            foreach (var feature in featureOrdering.Order(features))
            {
                Features.Add(new EntityReferenceDto(feature.Id, feature.Name));
            }

            if (sizeGuess.UsePercentileToCalculateDefaultAmountOfWorkItems)
            {
                FeatureSizeTargetProbability = sizeGuess.DefaultWorkItemPercentile;
                FeatureSizeTargetRange = sizeGuess.PercentileHistoryInDays ?? 0;
            }
        }

        public List<EntityReferenceDto> Features { get; } = [];

        public List<EntityReferenceDto> InvolvedTeams { get; } = [];

        public int FeatureSizeTargetProbability { get; }

        public int FeatureSizeTargetRange { get; }
    }
}
