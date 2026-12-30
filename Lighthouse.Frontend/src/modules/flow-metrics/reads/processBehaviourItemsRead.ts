import { graphql } from "../../../generated";
import type {
	ProcessBehaviourMetric,
	ThroughputView,
} from "../../../generated/graphql";
import type { IWorkItem } from "../../../models/WorkItem";
import { forecastedItemOf } from "./flowItemFields";
import { type MetricRead, metricRead } from "./metricRead";
import { readOfEachMetric } from "./processBehaviourRead";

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
						...FlowItemForecastedFields
						...FlowItemListedFields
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
				processBehaviour?.items.map((item) => [
					item.id,
					forecastedItemOf(item),
				]),
			),
		failureMessage: `Error getting the items of the process behaviour chart of ${metric}:`,
	});

export const processBehaviourItemsReads = readOfEachMetric((metric) =>
	readOf(metric, "UNFILTERED"),
);

export const filteredThroughputBehaviourItemsRead = readOf(
	"THROUGHPUT",
	"FILTERED",
);
