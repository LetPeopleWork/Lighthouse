import { graphql } from "../../../generated";
import { dayRead } from "./metricRead";

export const totalWorkItemAgeRead = dayRead({
	name: "totalWorkItemAge",
	document: graphql(`
		query TotalWorkItemAge($level: Int!, $number: Int!, $day: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetricsOn(day: $day) {
					totalWorkItemAge
				}
			}
		}
	`),
	answerOf: ({ totalWorkItemAge }) => totalWorkItemAge,
	failureMessage: "Error fetching total work item age:",
});
