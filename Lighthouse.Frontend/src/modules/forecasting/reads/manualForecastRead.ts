import { graphql } from "../../../generated";
import type { ForecastFilterChoice } from "../../../generated/graphql";
import { HowManyForecast } from "../../../models/Forecasts/HowManyForecast";
import { WhenForecast } from "../../../models/Forecasts/WhenForecast";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { parseLocalDate } from "../../../utils/date/localDate";
import type { ManualForecastFigures } from "../ManualForecast";
import { answeredBy, type ForecastedUnit } from "./forecastedUnit";

const document = graphql(`
	query ManualForecast(
		$level: Int!
		$number: Int!
		$remainingItems: Int
		$targetDate: LocalDate
		$filter: ForecastFilterChoice!
	) {
		unit(level: $level, number: $number) {
			manualForecast(
				remainingItems: $remainingItems
				targetDate: $targetDate
				filter: $filter
			) {
				dates {
					percentile
					expectedDate
					beyondHorizon
					horizonYears
				}
				itemCounts {
					percentile
					count
				}
				likelihood
				filterApplied
				excludedSummary
				hasSufficientData
			}
		}
	}
`);

export type ManualForecastAsked = {
	readonly remainingItems: number | null;
	/** As yyyy-MM-dd. */
	readonly targetDate: string | null;
	readonly filter: ForecastFilterChoice;
};

export async function askManualForecast(
	{ level, number }: ForecastedUnit,
	{ remainingItems, targetDate, filter }: ManualForecastAsked,
): Promise<ManualForecastFigures> {
	const { unit } = await askGraphQl(document, {
		level,
		number,
		remainingItems,
		targetDate,
		filter,
	});
	const forecast = answeredBy({ level, number }, unit?.manualForecast);
	return {
		whenForecasts: forecast.dates.map(
			({ percentile, expectedDate, ...horizon }) =>
				WhenForecast.new(
					percentile,
					parseLocalDate(expectedDate) as Date,
					horizon,
				),
		),
		howManyForecasts: forecast.itemCounts.map(
			({ percentile, count }) => new HowManyForecast(percentile, count),
		),
		likelihood: forecast.likelihood ?? null,
		filterApplied: forecast.filterApplied,
		excludedSummary: forecast.excludedSummary ?? undefined,
		hasSufficientData: forecast.hasSufficientData,
	};
}
