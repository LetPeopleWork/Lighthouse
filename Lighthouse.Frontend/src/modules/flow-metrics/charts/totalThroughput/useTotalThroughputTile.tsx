import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { throughputComparisonRead } from "../../reads/throughputComparisonRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import { closedItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import {
	startedAndClosedReads,
	useStartedAndClosed,
} from "../useStartedAndClosed";
import TotalThroughputBody from "./TotalThroughputBody";

export const totalThroughputTileReads = [
	throughputComparisonRead,
	...startedAndClosedReads,
] as const;

export function useTotalThroughputTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const comparison = useMetricRead(throughputComparisonRead, unit, range);
	const { closed, rating, progress } = useStartedAndClosed(unit, range);
	const { status, hasData } = fetchKeyStateOf(
		[comparison.progress, ...progress],
		true,
	);
	const total = comparison.answer;

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && total && <TotalThroughputBody data={total} />,
		header: rating,
		trend: total
			? TotalThroughputBody.getTrendPayload(total).trendPayload
			: undefined,
		viewData: closedItemsOf(unit, closed),
	};
}
