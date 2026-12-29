import { graphql } from "../../../generated";
import { HowManyForecast } from "../../../models/Forecasts/HowManyForecast";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { answeredBy, type ForecastedUnit } from "./forecastedUnit";

const document = graphql(`
	query NewItemForecast(
		$level: Int!
		$number: Int!
		$historyFrom: LocalDate!
		$historyTo: LocalDate!
		$targetDate: LocalDate!
		$itemTypes: [String!]!
	) {
		unit(level: $level, number: $number) {
			newItemForecast(
				historyFrom: $historyFrom
				historyTo: $historyTo
				targetDate: $targetDate
				itemTypes: $itemTypes
			) {
				itemCounts {
					percentile
					count
				}
			}
		}
	}
`);

/** The first and the last day of the history both count. Days are yyyy-MM-dd. */
export type NewItemForecastAsked = {
	readonly historyFrom: string;
	readonly historyTo: string;
	readonly targetDate: string;
	readonly itemTypes: readonly string[];
};

export async function askNewItemForecast(
	{ level, number }: ForecastedUnit,
	{ historyFrom, historyTo, targetDate, itemTypes }: NewItemForecastAsked,
): Promise<HowManyForecast[]> {
	const { unit } = await askGraphQl(document, {
		level,
		number,
		historyFrom,
		historyTo,
		targetDate,
		itemTypes: [...itemTypes],
	});
	const { itemCounts } = answeredBy({ level, number }, unit?.newItemForecast);
	return itemCounts.map(
		({ percentile, count }) => new HowManyForecast(percentile, count),
	);
}
