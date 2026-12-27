using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    public static class DtoExtensions
    {
        public static IEnumerable<WhenForecastDto> CreateForecastDtos(this ForecastBase forecast, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, params int[] probabilities)
        {
            var forecastDtos = new List<WhenForecastDto>();
            foreach (var probability in probabilities)
            {
                forecastDtos.Add(
                        new WhenForecastDto(forecast, probability, today, blackoutPeriods)
                    );
            }

            return forecastDtos;
        }

        public static IEnumerable<ForecastDto> CreateForecastDtos(this HowManyForecast howManyForecast, params int[] probabilities)
        {
            var forecastDtos = new List<ForecastDto>();
            foreach (var probability in probabilities)
            {
                forecastDtos.Add(
                        new ForecastDto { Probability = probability, Value = howManyForecast.GetProbability(probability) }
                    );
            }

            return forecastDtos;
        }

        public static IEnumerable<EntityReferenceDto> CreateInvolvedTeamDtos(IEnumerable<int> leafUnitIds, UnitsOpenToReader openToReader)
            => leafUnitIds.Select(leafUnitId => ReferenceToLeafUnit(leafUnitId, openToReader)).OfType<EntityReferenceDto>();

        /// <summary>The leaf unit with its name, or null when the reader may not be told it.</summary>
        public static EntityReferenceDto? ReferenceToLeafUnit(int leafUnitId, UnitsOpenToReader openToReader)
            => openToReader.NameOfLeafUnit(leafUnitId) is { } name ? new EntityReferenceDto(leafUnitId, name) : null;
    }
}
