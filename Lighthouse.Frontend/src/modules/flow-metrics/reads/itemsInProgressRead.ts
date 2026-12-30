import { graphql } from "../../../generated";
import { itemInProgressOf } from "./flowItemFields";
import { dayRead } from "./metricRead";

export const itemsInProgressRead = dayRead({
	name: "itemsInProgress",
	document: graphql(`
		query ItemsInProgress($level: Int!, $number: Int!, $day: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetricsOn(day: $day) {
					itemsInProgress {
						...FlowItemProgressFields
						...FlowItemListedFields
					}
				}
			}
		}
	`),
	answerOf: ({ itemsInProgress }) => itemsInProgress.map(itemInProgressOf),
	failureMessage: "Error fetching in progress items:",
});
