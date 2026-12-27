import { graphql } from "../../../generated";
import { metricRead } from "./metricRead";
import { metricTotalOf } from "./metricTotal";

export const throughputComparisonRead = metricRead({
	name: "throughputComparison",
	document: graphql(`
		query ThroughputComparison(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					throughputComparison {
						...MetricTotalFields
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ throughputComparison }) => metricTotalOf(throughputComparison),
	failureMessage: "Error fetching throughput info:",
});
