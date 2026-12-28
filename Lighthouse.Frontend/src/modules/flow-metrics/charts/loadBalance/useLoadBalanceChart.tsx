import LoadBalanceMatrixChart from "../../../../components/Common/Charts/LoadBalanceMatrixChart";
import { dayOf } from "../../../../hooks/useMetricsQuery";
import { deriveLoadBalanceMatrixData } from "../../../../pages/Common/MetricsView/loadBalanceMatrix";
import { computeLoadBalanceMatrixRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { itemsInProgressRead } from "../../reads/itemsInProgressRead";
import type { DayRange } from "../../reads/metricRead";
import { processBehaviourReads } from "../../reads/processBehaviourRead";
import { totalWorkItemAgeRead } from "../../reads/totalWorkItemAgeRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import type { ChartView } from "../standAloneChart";

export const loadBalanceChartReads = [
	itemsInProgressRead,
	totalWorkItemAgeRead,
	processBehaviourReads.WORK_IN_PROGRESS,
	processBehaviourReads.TOTAL_WORK_ITEM_AGE,
] as const;

export function useLoadBalanceChart(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const terms = useRagTerms();
	const items = useMetricRead(itemsInProgressRead, unit, range);
	const total = useMetricRead(totalWorkItemAgeRead, unit, range);
	const workInProgress = useMetricRead(
		processBehaviourReads.WORK_IN_PROGRESS,
		unit,
		range,
	);
	const age = useMetricRead(
		processBehaviourReads.TOTAL_WORK_ITEM_AGE,
		unit,
		range,
	);
	const { status, hasData } = fetchKeyStateOf(
		[items.progress, total.progress, workInProgress.progress, age.progress],
		true,
	);
	const currentWip = items.answer?.length ?? 0;
	const data = deriveLoadBalanceMatrixData({
		endDate: dayOf(range.to),
		currentWip,
		currentTotalWorkItemAge: total.answer,
		wipPbcData: workInProgress.answer,
		totalWorkItemAgePbcData: age.answer,
	});

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && <LoadBalanceMatrixChart data={data} />,
		header: computeLoadBalanceMatrixRag(
			data.baselineAvailable,
			currentWip,
			total.answer ?? 0,
			data.averageWip,
			data.averageTotalWorkItemAge,
			terms,
		),
	};
}
