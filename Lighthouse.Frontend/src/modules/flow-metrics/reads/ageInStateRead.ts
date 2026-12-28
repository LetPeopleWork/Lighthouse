import { graphql } from "../../../generated";
import type { IPerStatePercentileValues } from "../../../models/PerStatePercentileValues";
import { metricRead } from "./metricRead";

export const ageInStateRead = metricRead({
	name: "ageInStatePercentiles",
	document: graphql(`
		query AgeInStatePercentiles($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					ageInStatePercentiles {
						state
						percentiles {
							percentile
							value
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ ageInStatePercentiles }): IPerStatePercentileValues[] =>
		ageInStatePercentiles.map(({ state, percentiles }) => ({
			state,
			percentiles: [...percentiles],
		})),
	failureMessage: "Error fetching per-state percentiles:",
});
