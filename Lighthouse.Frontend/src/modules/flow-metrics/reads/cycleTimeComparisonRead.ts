import { graphql } from "../../../generated";
import { cycleTimeRead } from "./cycleTimeRead";
import { trendOf } from "./metricTotal";

/** The percentiles against those of the range before. */
export const cycleTimeComparisonRead = cycleTimeRead({
	name: "cycleTimeComparison",
	document: graphql(`
		query CycleTimeComparison(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
			$definitionId: Int
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					cycleTimes(definitionId: $definitionId) {
						comparison {
							comparison {
								...MetricComparisonFields
							}
						}
					}
				}
			}
		}
	`),
	answerOf: ({ cycleTimes }) => trendOf(cycleTimes.comparison.comparison),
	failureMessage: "Error fetching cycle time percentiles info:",
});
