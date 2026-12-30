import { graphql } from "../../../generated";
import { cycleTimeRead } from "./cycleTimeRead";
import { closedItemOf } from "./flowItemFields";

/** The items that finished in the range by the Cycle Time asked for, which for the default one are the closed ones. */
export const closedItemsRead = cycleTimeRead({
	name: "closedItems",
	document: graphql(`
		query ClosedItems(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
			$definitionId: Int
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					cycleTimes(definitionId: $definitionId) {
						items {
							...FlowItemClosedFields
							...FlowItemListedFields
						}
					}
				}
			}
		}
	`),
	answerOf: ({ cycleTimes }) => cycleTimes.items.map(closedItemOf),
	failureMessage: "Error fetching the closed items:",
});
