import type { DayRange } from "../../reads/metricRead";
import { throughputComparisonRead } from "../../reads/throughputComparisonRead";
import type { ChartUnit } from "../chartUnit";
import { closedItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { startedAndClosedReads } from "../useStartedAndClosed";
import { useTotalTile } from "../useTotalTile";
import TotalThroughputBody from "./TotalThroughputBody";

export const totalThroughputTileReads = [
	throughputComparisonRead,
	...startedAndClosedReads,
] as const;

export function useTotalThroughputTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const { total, closed, frame } = useTotalTile(
		throughputComparisonRead,
		unit,
		range,
	);

	return {
		...frame,
		body: total && <TotalThroughputBody data={total} />,
		viewData: closedItemsOf(unit, closed),
	};
}
