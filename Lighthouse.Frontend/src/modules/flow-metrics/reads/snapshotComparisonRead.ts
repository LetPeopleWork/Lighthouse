import { graphql } from "../../../generated";
import { metricRead } from "./metricRead";
import { trendOf } from "./metricTotal";

export const wipComparisonRead = metricRead({
	name: "wipComparison",
	document: graphql(`
		query WipComparison($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					wipComparison {
						count
						comparison {
							...MetricComparisonFields
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ wipComparison }) => trendOf(wipComparison.comparison),
	failureMessage: "Error fetching WIP overview info:",
});

export const totalWorkItemAgeComparisonRead = metricRead({
	name: "totalWorkItemAgeComparison",
	document: graphql(`
		query TotalWorkItemAgeComparison($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					totalWorkItemAgeComparison {
						count
						comparison {
							...MetricComparisonFields
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ totalWorkItemAgeComparison }) =>
		trendOf(totalWorkItemAgeComparison.comparison),
	failureMessage: "Error fetching total work item age info:",
});
