import { graphql } from "../../../generated";
import type { ForecastFilterChoice } from "../../../generated/graphql";
import { HowManyForecast } from "../../../models/Forecasts/HowManyForecast";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { formatLocalDate, parseLocalDate } from "../../../utils/date/localDate";
import type { BacktestResult } from "../backtest/BacktestResult";
import { backtestRefusalSentence } from "../backtest/backtestRefusalSentence";
import { answeredBy, type ForecastedUnit } from "./forecastedUnit";

const document = graphql(`
	query Backtest($level: Int!, $number: Int!, $input: BacktestInput!) {
		unit(level: $level, number: $number) {
			backtest(input: $input) {
				backtest {
					startDate
					endDate
					historicalStartDate
					historicalEndDate
					percentiles {
						percentile
						count
					}
					actualThroughput
					filterApplied
					excludedSummary
				}
				refusal {
					reason
				}
			}
		}
	}
`);

export type BacktestAsked = {
	readonly startDate: Date;
	readonly endDate: Date;
	readonly historicalStartDate: Date;
	readonly historicalEndDate: Date;
	readonly filter: ForecastFilterChoice;
};

const dayOf = (day: string): Date => parseLocalDate(day) as Date;

/** A refusal is thrown with its sentence, so it is told like any other failure of the question. */
export async function askBacktest(
	{ level, number }: ForecastedUnit,
	asked: BacktestAsked,
): Promise<BacktestResult> {
	const { unit } = await askGraphQl(document, {
		level,
		number,
		input: {
			startDate: formatLocalDate(asked.startDate),
			endDate: formatLocalDate(asked.endDate),
			historicalStartDate: formatLocalDate(asked.historicalStartDate),
			historicalEndDate: formatLocalDate(asked.historicalEndDate),
			filter: asked.filter,
		},
	});
	const { backtest, refusal } = answeredBy({ level, number }, unit?.backtest);
	if (refusal) throw new Error(backtestRefusalSentence(refusal.reason));
	const answered = answeredBy({ level, number }, backtest);
	return {
		startDate: dayOf(answered.startDate),
		endDate: dayOf(answered.endDate),
		historicalStartDate: dayOf(answered.historicalStartDate),
		historicalEndDate: dayOf(answered.historicalEndDate),
		percentiles: answered.percentiles
			.map(({ percentile, count }) => new HowManyForecast(percentile, count))
			.sort((a, b) => a.probability - b.probability),
		actualThroughput: answered.actualThroughput,
		filterApplied: answered.filterApplied,
		excludedSummary: answered.excludedSummary ?? undefined,
	};
}
