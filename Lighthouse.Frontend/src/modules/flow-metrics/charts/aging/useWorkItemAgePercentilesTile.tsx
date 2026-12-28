import WorkItemAgePercentiles from "../../../../components/Common/Charts/WorkItemAgePercentiles";
import { computeWorkItemAgePercentilesRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { computeWorkItemAgePercentilesTrend } from "../../../../pages/Common/MetricsView/workItemAgePercentilesTrend";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import {
	earlierWorkItemAgePercentilesRead,
	workItemAgePercentilesRead,
} from "../../reads/workItemAgePercentilesRead";
import type { ChartUnit } from "../chartUnit";
import { inFlightItemsOf } from "../itemLists";
import { useSleRiskOfItems, withSleRiskOf } from "../sleRisk/sleRiskOfUnit";
import type { ChartView } from "../standAloneChart";

export const workItemAgePercentilesTileReads = (unit: ChartUnit) =>
	withSleRiskOf(unit, [
		workItemAgePercentilesRead,
		earlierWorkItemAgePercentilesRead,
		itemsInProgressRead,
	]);

export function useWorkItemAgePercentilesTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const { sleRiskValues } = useSleRiskOfItems(unit, range);
	const terms = useRagTerms();
	const percentiles = useMetricRead(workItemAgePercentilesRead, unit, range);
	const earlier = useMetricRead(earlierWorkItemAgePercentilesRead, unit, range);
	const inProgress = useMetricRead(itemsInProgressRead, unit, range);
	const state = fetchKeyStateOf(
		[percentiles.progress, earlier.progress, inProgress.progress],
		true,
	);
	const current = percentiles.answer ?? [];
	const inFlight = inFlightItemsOf(
		unit,
		inProgress.answer,
		sleRiskValues,
		terms,
	);

	return {
		status: state.status,
		hasContentToDim: state.hasData,
		body: state.hasData && (
			<WorkItemAgePercentiles percentileValues={current} />
		),
		header: computeWorkItemAgePercentilesRag(
			unit.sle ?? null,
			inFlight.items.map(({ workItemAge }) => workItemAge),
			terms,
		),
		trend: computeWorkItemAgePercentilesTrend(current, earlier.answer ?? []),
		viewData: inFlight,
	};
}
