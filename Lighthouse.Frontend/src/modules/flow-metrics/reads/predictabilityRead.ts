import { graphql } from "../../../generated";
import type { ThroughputView } from "../../../generated/graphql";
import { ForecastPredictabilityScore } from "../../../models/Forecasts/ForecastPredictabilityScore";
import { metricRead } from "./metricRead";

const document = graphql(`
	query Predictability($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!, $view: ThroughputView!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					predictability(view: $view) {
						score
						percentiles {
							percentile
							value
						}
						results {
							value
							count
						}
					}
				}
			}
		}
`);

const readOfView = (view: ThroughputView, failureMessage: string) =>
	metricRead({
		name: "predictability",
		document,
		choices: { view },
		answerOf: ({ predictability: { score, percentiles, results } }) =>
			new ForecastPredictabilityScore(
				[...percentiles],
				score,
				new Map(results.map(({ value, count }) => [value, count])),
			),
		failureMessage,
	});

export const predictabilityRead = readOfView(
	"UNFILTERED",
	"Error fetching predictability data:",
);

/** Scored on what the forecast filter of the unit lets through. */
export const filteredPredictabilityRead = readOfView(
	"FILTERED",
	"Error fetching filtered predictability score:",
);
