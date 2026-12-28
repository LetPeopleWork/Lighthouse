import TotalWorkItemAgeRunChart from "../../../../components/Common/Charts/TotalWorkItemAgeRunChart";
import { dayOf } from "../../../../hooks/useMetricsQuery";
import { computeTotalWorkItemAgeOverTimeRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { extractWorkItems } from "../../../../pages/Common/MetricsView/workItemLookup";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { workInProgressRead } from "../../reads/workInProgressRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const totalAgeOverTimeChartReads = [workInProgressRead] as const;

/** The total age the range began and ended with, which the rating weighs. */
export type TotalAgeEnds = {
	readonly totalAgeStart?: number;
	readonly totalAgeEnd?: number;
};

export function useTotalAgeOverTimeChart(
	unit: ChartUnit,
	range: DayRange,
	{ totalAgeStart = 0, totalAgeEnd = 0 }: TotalAgeEnds = {},
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(workInProgressRead, unit, range);

	return {
		status: fetchKeyStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && (
			<TotalWorkItemAgeRunChart
				title={`${unit.itemsWord} Total Work Item Age Over Time`}
				startDate={dayOf(range.from)}
				wipOverTimeData={answer}
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeTotalWorkItemAgeOverTimeRag(
			totalAgeStart,
			totalAgeEnd,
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
