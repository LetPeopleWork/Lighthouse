import { graphql } from "../../../generated";
import type {
	XAxisKind as AnsweredAxis,
	SpecialCauseType as AnsweredCause,
	BaselineStatus as AnsweredStatus,
	ProcessBehaviourMetric,
	ProcessBehaviourPointsQuery,
	ThroughputView,
} from "../../../generated/graphql";
import type {
	BaselineStatus,
	ProcessBehaviourChartData,
	SpecialCauseType,
	XAxisKind,
} from "../../../models/Metrics/ProcessBehaviourChartData";
import { type MetricRead, metricRead } from "./metricRead";

const document = graphql(`
	query ProcessBehaviourPoints(
		$level: Int!
		$number: Int!
		$from: LocalDate!
		$to: LocalDate!
		$metric: ProcessBehaviourMetric!
		$view: ThroughputView!
	) {
		unit(level: $level, number: $number) {
			flowMetrics(from: $from, to: $to) {
				processBehaviour(metric: $metric, view: $view) {
					status
					statusReason
					xAxisKind
					average
					upperNaturalProcessLimit
					lowerNaturalProcessLimit
					baselineConfigured
					points {
						xValue
						yValue
						specialCauses
						itemIds
						isBlackout
					}
				}
			}
		}
	}
`);

const statuses: Record<AnsweredStatus, BaselineStatus> = {
	BASELINE_MISSING: "BaselineMissing",
	BASELINE_INVALID: "BaselineInvalid",
	INSUFFICIENT_DATA: "InsufficientData",
	READY: "Ready",
};

const axes: Record<AnsweredAxis, XAxisKind> = {
	DATE: "Date",
	DATE_TIME: "DateTime",
};

const causes: Record<AnsweredCause, SpecialCauseType> = {
	NONE: "None",
	LARGE_CHANGE: "LargeChange",
	MODERATE_CHANGE: "ModerateChange",
	MODERATE_SHIFT: "ModerateShift",
	SMALL_SHIFT: "SmallShift",
};

/** A newer server may answer with a word this page was not built for; drawing it as something else would mislead. */
const wordOf = <K extends string, V>(words: Record<K, V>, answered: K): V => {
	if (!(answered in words)) {
		throw new Error(`Unknown word in a process behaviour answer: ${answered}`);
	}
	return words[answered];
};

type AnsweredChart = NonNullable<
	NonNullable<
		ProcessBehaviourPointsQuery["unit"]
	>["flowMetrics"]["processBehaviour"]
>;

export const chartDataOf = ({
	status,
	xAxisKind,
	points,
	...chart
}: AnsweredChart): ProcessBehaviourChartData => ({
	...chart,
	status: wordOf(statuses, status),
	xAxisKind: wordOf(axes, xAxisKind),
	dataPoints: points.map(({ specialCauses, itemIds, ...point }) => ({
		...point,
		specialCauses: specialCauses.map((cause) => wordOf(causes, cause)),
		workItemIds: [...itemIds],
	})),
});

const readOf = (
	metric: ProcessBehaviourMetric,
	view: ThroughputView,
): MetricRead<ProcessBehaviourChartData | null> =>
	metricRead({
		name: "processBehaviour",
		document,
		choices: { metric, view },
		answerOf: ({ processBehaviour }) =>
			processBehaviour ? chartDataOf(processBehaviour) : null,
		failureMessage: `Error getting the process behaviour chart of ${metric}:`,
	});

const readsOfView = (view: ThroughputView) => ({
	THROUGHPUT: readOf("THROUGHPUT", view),
	ARRIVALS: readOf("ARRIVALS", view),
	WORK_IN_PROGRESS: readOf("WORK_IN_PROGRESS", view),
	TOTAL_WORK_ITEM_AGE: readOf("TOTAL_WORK_ITEM_AGE", view),
	CYCLE_TIME: readOf("CYCLE_TIME", view),
	FEATURE_SIZE: readOf("FEATURE_SIZE", view),
});

export const processBehaviourReads = readsOfView("UNFILTERED");

/** Only what the forecast filter of the unit lets through, which changes the Throughput chart alone. */
export const filteredThroughputBehaviourRead = readOf("THROUGHPUT", "FILTERED");
