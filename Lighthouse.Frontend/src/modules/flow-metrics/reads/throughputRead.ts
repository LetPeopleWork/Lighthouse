import { graphql } from "../../../generated";
import type { ThroughputView } from "../../../generated/graphql";
import { itemsPerDayOf } from "./itemsPerDay";
import { metricRead } from "./metricRead";

const document = graphql(`
	query Throughput(
		$level: Int!
		$number: Int!
		$from: LocalDate!
		$to: LocalDate!
		$view: ThroughputView!
	) {
		unit(level: $level, number: $number) {
			flowMetrics(from: $from, to: $to) {
				throughput(view: $view) {
					...ItemsPerDayFields
				}
			}
		}
	}
`);

const readOfView = (view: ThroughputView, failureMessage: string) =>
	metricRead({
		name: "throughput",
		document,
		choices: { view },
		answerOf: ({ throughput }) => itemsPerDayOf(throughput),
		failureMessage,
	});

export const throughputRead = readOfView(
	"UNFILTERED",
	"Error getting throughput:",
);

/** Only what the forecast filter of the unit lets through. */
export const filteredThroughputRead = readOfView(
	"FILTERED",
	"Error fetching filtered throughput:",
);
