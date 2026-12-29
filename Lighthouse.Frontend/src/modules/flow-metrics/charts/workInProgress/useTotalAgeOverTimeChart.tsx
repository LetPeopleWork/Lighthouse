import TotalWorkItemAgeRunChart from "../../../../components/Common/Charts/TotalWorkItemAgeRunChart";
import { dayOf } from "../../../../hooks/metricsQuery";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import { computeTotalWorkItemAgeOverTimeRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { extractWorkItems } from "../../../../pages/Common/MetricsView/workItemLookup";
import type { DayRange } from "../../reads/metricRead";
import { processBehaviourReads } from "../../reads/processBehaviourRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { workInProgressRead } from "../../reads/workInProgressRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const totalAgeOverTimeChartReads = [
	workInProgressRead,
	processBehaviourReads.TOTAL_WORK_ITEM_AGE,
] as const;

export function useTotalAgeOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const heading = useChartHeading("totalWorkItemAgeOverTime", unit.itemsWord);
	const { answer, progress } = useMetricRead(workInProgressRead, unit, range);
	// The rating weighs the total age the range began and ended with.
	const behaviour = useMetricRead(
		processBehaviourReads.TOTAL_WORK_ITEM_AGE,
		unit,
		range,
	);
	const days = behaviour.answer?.dataPoints ?? [];

	return {
		status: queriesStateOf([progress, behaviour.progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && (
			<TotalWorkItemAgeRunChart
				title={heading}
				startDate={dayOf(range.from)}
				wipOverTimeData={answer}
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeTotalWorkItemAgeOverTimeRag(
			days[0]?.yValue ?? 0,
			days.at(-1)?.yValue ?? 0,
			terms,
		),
		viewData: {
			title: `${unit.itemsWord} Contributing to Total Age`,
			items: extractWorkItems(answer?.workItemsPerUnitOfTime),
			context: "inProgress",
			ownerKind: ownerKindOf(unit),
			ageOn: dayOf(range.to),
		},
	};
}
