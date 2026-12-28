import { graphql } from "../../../generated";
import { formatLocalDate } from "../../../utils/date/localDate";
import { itemInProgressOf } from "./flowItemFields";
import { dayRead, metricRead } from "./metricRead";
import { trendOf } from "./metricTotal";

/** The Features in progress today, whatever range is chosen; an upper unit has none to speak of. */
export const featuresInProgressRead = dayRead({
	name: "featuresInProgress",
	document: graphql(`
		query FeaturesInProgress($level: Int!, $number: Int!, $day: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetricsOn(day: $day) {
					featuresInProgress {
						items {
							...FlowItemProgressFields
						}
						hiddenCount
					}
				}
			}
		}
	`),
	dayAsked: () => formatLocalDate(new Date()),
	answerOf: ({ featuresInProgress }) =>
		featuresInProgress && {
			items: featuresInProgress.items.map((item) => ({
				...itemInProgressOf(item),
				// Every row here is a Feature, also one the tracker says too little about.
				size: item.size ?? 0,
				owningTeam: item.owningUnitName ?? "",
			})),
			hiddenCount: featuresInProgress.hiddenCount,
		},
	failureMessage: "Error fetching Features in progress:",
});

export const featuresWorkedOnComparisonRead = metricRead({
	name: "featuresWorkedOnComparison",
	document: graphql(`
		query FeaturesWorkedOnComparison(
			$level: Int!
			$number: Int!
			$from: LocalDate!
			$to: LocalDate!
		) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					featuresWorkedOnComparison {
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
	answerOf: ({ featuresWorkedOnComparison }) =>
		featuresWorkedOnComparison &&
		trendOf(featuresWorkedOnComparison.comparison),
	failureMessage: "Error fetching features worked on info:",
});
