import {
	type CategoryKey,
	getWidgetsForCategory,
} from "../../../pages/Common/MetricsView/categoryMetadata";
import {
	type AgingLines,
	agingChartReads,
	useAgingChart,
} from "../charts/aging/useAgingChart";
import {
	arrivalsChartReads,
	useArrivalsChart,
} from "../charts/arrivals/useArrivalsChart";
import { type ChartUnit, ownerKindOf } from "../charts/chartUnit";
import {
	predictabilityChartReads,
	usePredictabilityChart,
} from "../charts/predictability/usePredictabilityChart";
import {
	predictabilityTileReads,
	usePredictabilityTile,
} from "../charts/predictability/usePredictabilityTile";
import type { ChartView } from "../charts/standAloneChart";
import { useThroughputWithFilter } from "../charts/throughput/ThroughputChart";
import { throughputChartReads } from "../charts/throughput/useThroughputChart";
import {
	totalArrivalsTileReads,
	useTotalArrivalsTile,
} from "../charts/totalArrivals/useTotalArrivalsTile";
import {
	totalThroughputTileReads,
	useTotalThroughputTile,
} from "../charts/totalThroughput/useTotalThroughputTile";
import {
	flowDiagramReads,
	useFlowDiagram,
} from "../charts/workInProgress/useFlowDiagram";
import {
	staleTileReads,
	useStaleTile,
} from "../charts/workInProgress/useStaleTile";
import {
	type TotalAgeEnds,
	totalAgeOverTimeChartReads,
	useTotalAgeOverTimeChart,
} from "../charts/workInProgress/useTotalAgeOverTimeChart";
import {
	totalAgeTileReads,
	useTotalAgeTile,
} from "../charts/workInProgress/useTotalAgeTile";
import { useWipTile, wipTileReads } from "../charts/workInProgress/useWipTile";
import {
	useWorkInProgressChart,
	workInProgressChartReads,
} from "../charts/workInProgress/useWorkInProgressChart";
import type { DayRange, MetricRead } from "../reads/metricRead";

/** What a chart still takes from the Metrics tab, which gets it elsewhere. */
export type MovedWidgetExtras = TotalAgeEnds & AgingLines;

export type MovedWidgetDefinition = {
	readonly useChart: (
		unit: ChartUnit,
		range: DayRange,
		extras?: MovedWidgetExtras,
	) => ChartView;
	/** What the chart always asks; an answer only a setting asks for is let go with the chart. */
	readonly reads: readonly MetricRead<unknown>[];
};

/** The widgets of the Metrics tab that ask for their own data. */
export const movedWidgets = {
	throughput: {
		useChart: useThroughputWithFilter,
		reads: throughputChartReads,
	},
	wipOverTime: {
		useChart: useWorkInProgressChart,
		reads: workInProgressChartReads,
	},
	arrivals: { useChart: useArrivalsChart, reads: arrivalsChartReads },
	totalWorkItemAgeOverTime: {
		useChart: useTotalAgeOverTimeChart,
		reads: totalAgeOverTimeChartReads,
	},
	stacked: { useChart: useFlowDiagram, reads: flowDiagramReads },
	wipOverview: { useChart: useWipTile, reads: wipTileReads },
	staleOverview: { useChart: useStaleTile, reads: staleTileReads },
	totalWorkItemAge: { useChart: useTotalAgeTile, reads: totalAgeTileReads },
	aging: { useChart: useAgingChart, reads: agingChartReads },
	predictabilityScore: {
		useChart: usePredictabilityTile,
		reads: predictabilityTileReads,
	},
	predictabilityScoreDetails: {
		useChart: usePredictabilityChart,
		reads: predictabilityChartReads,
	},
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
