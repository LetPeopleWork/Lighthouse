import { useState } from "react";
import {
	type CategoryKey,
	getWidgetsForCategory,
} from "../../../pages/Common/MetricsView/categoryMetadata";
import {
	arrivalsChartReads,
	useArrivalsChart,
} from "../charts/arrivals/useArrivalsChart";
import { type ChartUnit, ownerKindOf } from "../charts/chartUnit";
import type { ChartView } from "../charts/standAloneChart";
import {
	throughputChartReads,
	useThroughputChart,
} from "../charts/throughput/useThroughputChart";
import {
	totalArrivalsTileReads,
	useTotalArrivalsTile,
} from "../charts/totalArrivals/useTotalArrivalsTile";
import {
	totalThroughputTileReads,
	useTotalThroughputTile,
} from "../charts/totalThroughput/useTotalThroughputTile";
import type { DayRange, MetricRead } from "../reads/metricRead";

type MovedWidgetDefinition = {
	readonly useChart: (unit: ChartUnit, range: DayRange) => ChartView;
	/** What the chart always asks; an answer only a setting asks for is let go with the chart. */
	readonly reads: readonly MetricRead<unknown>[];
};

function useThroughputWidget(unit: ChartUnit, range: DayRange): ChartView {
	const [filtered, setFiltered] = useState(false);
	return useThroughputChart(unit, range, {
		filtered,
		onFilteredChange: setFiltered,
	});
}

/** The widgets of the Metrics tab that ask for their own data. */
export const movedWidgets = {
	throughput: { useChart: useThroughputWidget, reads: throughputChartReads },
	arrivals: { useChart: useArrivalsChart, reads: arrivalsChartReads },
	totalThroughput: {
		useChart: useTotalThroughputTile,
		reads: totalThroughputTileReads,
	},
	totalArrivals: {
		useChart: useTotalArrivalsTile,
		reads: totalArrivalsTileReads,
	},
} satisfies Record<string, MovedWidgetDefinition>;

export type MovedWidgetKey = keyof typeof movedWidgets;

const movedWidgetKeys: ReadonlySet<string> = new Set(Object.keys(movedWidgets));

export const isMovedWidget = (widgetKey: string): widgetKey is MovedWidgetKey =>
	movedWidgetKeys.has(widgetKey);

/** Every answer the moved widgets of these categories need, each once. */
export function readsOfCategories(
	categories: readonly CategoryKey[],
	unit: ChartUnit,
): readonly MetricRead<unknown>[] {
	const reads = categories
		.flatMap((category) => getWidgetsForCategory(category, ownerKindOf(unit)))
		.map(({ widgetKey }) => widgetKey)
		.filter(isMovedWidget)
		.flatMap((widgetKey): readonly MetricRead<unknown>[] => [
			...movedWidgets[widgetKey].reads,
		]);
	return [...new Set(reads)];
}
