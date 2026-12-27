using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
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

        /// <param name="leafUnitIds">The Teams working on the unit's items, found through the items below them on a unit above the level right above the Teams.</param>
        public PortfolioDto(Portfolio portfolio, IReadOnlyList<Feature> features, IReadOnlyCollection<int> leafUnitIds, IFeatureOrdering featureOrdering, UnitsOpenToReader openToReader, DefaultSizeGuessValues sizeGuess) : base(portfolio)
        {
            InvolvedTeams.AddRange(DtoExtensions.CreateInvolvedTeamDtos(leafUnitIds, openToReader));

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
