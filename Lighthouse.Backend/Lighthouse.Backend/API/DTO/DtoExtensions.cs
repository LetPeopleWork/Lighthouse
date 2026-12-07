using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.Forecast;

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

        public static IEnumerable<EntityReferenceDto> CreateInvolvedTeamDtos(this Portfolio portfolio, UnitNames unitNames, ISet<int>? readableTeamIds = null)
        {
            foreach (var teamId in portfolio.LeafUnitIds)
            {
                var name = unitNames.NameOf(teamId);
                if (name is null || (readableTeamIds is not null && !readableTeamIds.Contains(teamId)))
                {
                    continue;
                }

                yield return new EntityReferenceDto(teamId, name);
            }
        }
    }
}
