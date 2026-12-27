import { fetchKeyStateOf } from "../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange, MetricRead } from "../reads/metricRead";
import type { MetricTotal } from "../reads/metricTotal";
import { useMetricRead } from "../reads/useMetricRead";
import type { ChartUnit } from "./chartUnit";
import { useStartedAndClosed } from "./useStartedAndClosed";

/** A tile with one total, rated by what the unit started against what it closed. */
export function useTotalTile(
	totalRead: MetricRead<MetricTotal>,
	unit: ChartUnit,
	range: DayRange,
) {
	const { answer, progress: progressOfTotal } = useMetricRead(
		totalRead,
		unit,
		range,
	);
	const { started, closed, rating, progress } = useStartedAndClosed(
		unit,
		range,
	);
	const { status, hasData } = fetchKeyStateOf(
		[progressOfTotal, ...progress],
		true,
	);

	return {
		/** Null until every answer the tile needs is there. */
		total: hasData ? answer : null,
		started,
		closed,
		frame: {
			status,
			hasContentToDim: hasData,
			header: rating,
			trend: answer?.comparison,
		},
	};
}
