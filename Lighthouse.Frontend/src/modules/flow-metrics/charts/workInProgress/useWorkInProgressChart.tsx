import LineRunChart from "../../../../components/Common/Charts/LineRunChart";
import { dayOf } from "../../../../hooks/useMetricsQuery";
import { computeWipOverTimeRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { extractWorkItems } from "../../../../pages/Common/MetricsView/workItemLookup";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { workInProgressRead } from "../../reads/workInProgressRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const workInProgressChartReads = [workInProgressRead] as const;

export function useWorkInProgressChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const { answer, progress } = useMetricRead(workInProgressRead, unit, range);

	return {
		status: fetchKeyStateOf([progress], true).status,
		hasContentToDim: answer !== null,
		body: answer && (
			<LineRunChart
				title={`${unit.itemsWord} In Progress Over Time`}
				startDate={dayOf(range.from)}
				chartData={answer}
				displayTotal={false}
				wipLimit={unit.wipLimit}
				dialogContext="inProgress"
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeWipOverTimeRag(
			answer?.valuesPerDay() ?? [],
			unit.wipLimit,
			terms,
		),
		// The list holds everything in progress on any day of the range, so ages are read on its last day.
		viewData: {
			title: `${unit.itemsWord} In Progress`,
			items: extractWorkItems(answer?.workItemsPerUnitOfTime),
			context: "inProgress",
			ownerKind: ownerKindOf(unit),
			ageOn: dayOf(range.to),
		},
	};
}
