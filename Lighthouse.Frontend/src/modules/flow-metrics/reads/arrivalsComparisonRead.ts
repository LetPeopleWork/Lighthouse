import { graphql } from "../../../generated";
import { metricRead } from "./metricRead";
import { metricTotalOf } from "./metricTotal";

export const arrivalsComparisonRead = metricRead({
	name: "arrivalsComparison",
	document: graphql(`
		query ArrivalsComparison(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					arrivalsComparison {
						...MetricTotalFields
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ arrivalsComparison }) => metricTotalOf(arrivalsComparison),
	failureMessage: "Error fetching arrivals info:",
});
