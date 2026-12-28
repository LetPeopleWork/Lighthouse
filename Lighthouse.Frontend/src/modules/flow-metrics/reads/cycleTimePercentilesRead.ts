import { graphql } from "../../../generated";
import type { IPercentileValue } from "../../../models/PercentileValue";
import { cycleTimeRead } from "./cycleTimeRead";

export const cycleTimePercentilesRead = cycleTimeRead({
	name: "cycleTimePercentiles",
	document: graphql(`
		query CycleTimePercentiles(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
			$definitionId: Int
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					cycleTimes(definitionId: $definitionId) {
						percentiles {
							percentile
							value
						}
					}
				}
			}
		}
	`),
	answerOf: ({ cycleTimes }): IPercentileValue[] => [...cycleTimes.percentiles],
	failureMessage: "Error fetching cycle time percentiles:",
});
