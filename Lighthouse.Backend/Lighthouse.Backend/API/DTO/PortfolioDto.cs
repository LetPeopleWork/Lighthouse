using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;

namespace Lighthouse.Backend.API.DTO
{
    public class PortfolioDto : WorkTrackingSystemOptionsOwnerDtoBase
    {
        public PortfolioDto() : base()
        {
        }

        public PortfolioDto(Portfolio portfolio, IReadOnlyList<Feature> features, IFeatureOrdering featureOrdering, UnitNames unitNames, ISet<int>? readableTeamIds = null) : base(portfolio)
        {
            InvolvedTeams.AddRange(DtoExtensions.CreateInvolvedTeamDtos(Feature.LeafUnitIdsOf(features), unitNames, readableTeamIds));

            foreach (var feature in featureOrdering.Order(features))
            {
                Features.Add(new EntityReferenceDto(feature.Id, feature.Name));
            }

            if (portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems)
            {
                FeatureSizeTargetProbability = portfolio.DefaultWorkItemPercentile;
                FeatureSizeTargetRange = portfolio.PercentileHistoryInDays ?? 0;
            }
        }

        public List<EntityReferenceDto> Features { get; } = [];

        public List<EntityReferenceDto> InvolvedTeams { get; } = [];

        public int FeatureSizeTargetProbability { get; }

        public int FeatureSizeTargetRange { get; }
    }
}
