import { graphql } from "../../../generated";
import type {
	ProcessBehaviourMetric,
	ProcessBehaviourOverTimeQuery,
} from "../../../generated/graphql";
import type { ProcessBehaviorMetricType } from "../../../models/Metrics/ProcessBehaviorSnapshot";
import { type MetricRead, metricRead } from "./metricRead";

const document = graphql(`
	query ProcessBehaviourOverTime(
		$level: Int!
		$number: Int!
		$from: LocalDate!
		$to: LocalDate!
		$metric: ProcessBehaviourMetric!
	) {
		unit(level: $level, number: $number) {
			flowMetrics(from: $from, to: $to) {
				processBehaviourOverTime(metric: $metric) {
					recordedAt
					unpl
					average
					lnpl
				}
			}
		}
	}
`);

/** Null for a metric the level of the unit does not have. */
export type RecordedLimits = NonNullable<
	ProcessBehaviourOverTimeQuery["unit"]
>["flowMetrics"]["processBehaviourOverTime"];

const readOf = (metric: ProcessBehaviourMetric): MetricRead<RecordedLimits> =>
	metricRead({
		name: "processBehaviourOverTime",
		document,
		choices: { metric },
		answerOf: ({ processBehaviourOverTime }) => processBehaviourOverTime,
		failureMessage: "Error fetching process behavior over time:",
	});

export const processBehaviourOverTimeReads: Record<
	ProcessBehaviorMetricType,
	MetricRead<RecordedLimits>
> = {
	Throughput: readOf("THROUGHPUT"),
	WorkItemAge: readOf("TOTAL_WORK_ITEM_AGE"),
	Wip: readOf("WORK_IN_PROGRESS"),
	CycleTime: readOf("CYCLE_TIME"),
	Arrivals: readOf("ARRIVALS"),
	FeatureSize: readOf("FEATURE_SIZE"),
};
