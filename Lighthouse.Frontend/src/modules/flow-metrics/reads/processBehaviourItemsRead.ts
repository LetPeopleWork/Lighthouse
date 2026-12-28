import { graphql } from "../../../generated";
import type {
	ProcessBehaviourMetric,
	ThroughputView,
} from "../../../generated/graphql";
import type { IWorkItem } from "../../../models/WorkItem";
import { itemOf } from "./flowItemFields";
import { type MetricRead, metricRead } from "./metricRead";

const document = graphql(`
	query ProcessBehaviourItems(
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
					items {
						...FlowItemFields
					}
				}
			}
		}
	}
`);

const readOf = (
	metric: ProcessBehaviourMetric,
	view: ThroughputView,
): MetricRead<Map<number, IWorkItem>> =>
	metricRead({
		name: "processBehaviourItems",
		document,
		choices: { metric, view },
		answerOf: ({ processBehaviour }) =>
			new Map<number, IWorkItem>(
				processBehaviour?.items.map((item) => [item.id, itemOf(item)]),
			),
		failureMessage: `Error getting the items of the process behaviour chart of ${metric}:`,
	});

const readsOfView = (view: ThroughputView) => ({
	THROUGHPUT: readOf("THROUGHPUT", view),
	ARRIVALS: readOf("ARRIVALS", view),
	WORK_IN_PROGRESS: readOf("WORK_IN_PROGRESS", view),
	TOTAL_WORK_ITEM_AGE: readOf("TOTAL_WORK_ITEM_AGE", view),
	CYCLE_TIME: readOf("CYCLE_TIME", view),
	FEATURE_SIZE: readOf("FEATURE_SIZE", view),
});

export const processBehaviourItemsReads = readsOfView("UNFILTERED");

export const filteredThroughputBehaviourItemsRead = readOf(
	"THROUGHPUT",
	"FILTERED",
);
