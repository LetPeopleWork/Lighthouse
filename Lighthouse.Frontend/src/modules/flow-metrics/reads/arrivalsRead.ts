import { graphql } from "../../../generated";
import { itemsPerDayOf } from "./itemsPerDay";
import { metricRead } from "./metricRead";

export const arrivalsRead = metricRead({
	name: "arrivals",
	document: graphql(`
		query Arrivals(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					arrivals {
						...ItemsPerDayFields
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ arrivals }) => itemsPerDayOf(arrivals),
	failureMessage: "Error fetching arrivals data:",
});
