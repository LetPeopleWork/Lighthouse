import { graphql } from "../../../generated";
import type { ICycleTimeOutliers } from "../../../models/Metrics/CycleTimeOutliers";
import { cycleTimeRead } from "./cycleTimeRead";

export const cycleTimeOutliersRead = cycleTimeRead({
	name: "cycleTimeOutliers",
	document: graphql(`
		query CycleTimeOutliers(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
			$definitionId: Int
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					cycleTimes(definitionId: $definitionId) {
						outliers {
							limit
							itemIds
						}
					}
				}
			}
		}
	`),
	answerOf: ({
		cycleTimes: {
			outliers: { limit, itemIds },
		},
	}): ICycleTimeOutliers => ({
		status: limit === null ? "NoLimits" : "Ready",
		upperNaturalProcessLimit: limit,
		outlierWorkItemIds: [...itemIds],
	}),
	failureMessage: "Error fetching cycle time outliers:",
});
