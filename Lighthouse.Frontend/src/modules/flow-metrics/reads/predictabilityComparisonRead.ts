import { graphql } from "../../../generated";
import { metricRead } from "./metricRead";
import { trendOf } from "./metricTotal";

export const predictabilityComparisonRead = metricRead({
	name: "predictabilityComparison",
	document: graphql(`
	query PredictabilityComparison($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					predictabilityComparison {
						score
						comparison {
							...MetricComparisonFields
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ predictabilityComparison }) =>
		trendOf(predictabilityComparison.comparison),
	failureMessage: "Error fetching predictability score info:",
});
