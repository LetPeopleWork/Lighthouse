import { graphql } from "../../../generated";
import { itemsPerDayOf } from "./itemsPerDay";
import { metricRead } from "./metricRead";

export const workInProgressRead = metricRead({
	name: "workInProgress",
	document: graphql(`
		query WorkInProgress($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					workInProgress {
						...ItemsPerDayFields
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ workInProgress }) => itemsPerDayOf(workInProgress),
	failureMessage: "Error getting work in progress over time:",
});
