import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { arrivalsComparisonRead } from "../../reads/arrivalsComparisonRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import { startedItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import {
	startedAndClosedReads,
	useStartedAndClosed,
} from "../useStartedAndClosed";
import TotalArrivalsBody from "./TotalArrivalsBody";

export const totalArrivalsTileReads = [
	arrivalsComparisonRead,
	...startedAndClosedReads,
] as const;

export function useTotalArrivalsTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const comparison = useMetricRead(arrivalsComparisonRead, unit, range);
	const { started, rating, progress } = useStartedAndClosed(unit, range);
	const { status, hasData } = fetchKeyStateOf(
		[comparison.progress, ...progress],
		true,
	);
	const total = comparison.answer;

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && total && <TotalArrivalsBody data={total} />,
		header: rating,
		trend: total
			? TotalArrivalsBody.getTrendPayload(total).trendPayload
			: undefined,
		viewData: startedItemsOf(unit, started),
	};
}
