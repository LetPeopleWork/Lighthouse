import { arrivalsComparisonRead } from "../../reads/arrivalsComparisonRead";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { startedItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { startedAndClosedReads } from "../useStartedAndClosed";
import { useTotalTile } from "../useTotalTile";
import TotalArrivalsBody from "./TotalArrivalsBody";

export const totalArrivalsTileReads = [
	arrivalsComparisonRead,
	...startedAndClosedReads,
] as const;

export function useTotalArrivalsTile(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const { total, started, frame } = useTotalTile(
		arrivalsComparisonRead,
		unit,
		range,
	);

	return {
		...frame,
		body: total && <TotalArrivalsBody data={total} />,
		viewData: startedItemsOf(unit, started),
	};
}
