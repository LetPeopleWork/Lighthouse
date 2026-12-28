import {
	type CategoryKey,
	getWidgetsForCategory,
} from "../../../pages/Common/MetricsView/categoryMetadata";
import type { IBlackoutPeriodService } from "../../../services/Api/BlackoutPeriodService";
import {
	type AgingLines,
	agingChartReads,
	useAgingChart,
} from "../charts/aging/useAgingChart";
import {
	useWorkItemAgePercentilesTile,
	workItemAgePercentilesTileReads,
} from "../charts/aging/useWorkItemAgePercentilesTile";
import {
	arrivalsChartReads,
	useArrivalsChart,
} from "../charts/arrivals/useArrivalsChart";
import {
	blockedOverTimeChartReads,
	blockedTileReads,
	useBlockedOverTimeChart,
	useBlockedTile,
} from "../charts/blocked/useBlockedCharts";
import { type ChartUnit, ownerKindOf } from "../charts/chartUnit";
import { useCycleTimeScatterplotWithChoices } from "../charts/cycleTimes/CycleTimeScatterplot";
import {
	type CycleTimePercentilesSettings,
	cycleTimePercentilesTileReads,
	useCycleTimePercentilesTile,
} from "../charts/cycleTimes/useCycleTimePercentilesTile";
import { cycleTimeScatterplotReads } from "../charts/cycleTimes/useCycleTimeScatterplot";
import {
	useWithinSleTile,
	withinSleTileReads,
} from "../charts/cycleTimes/useWithinSleTile";
import {
	estimationChartReads,
	useEstimationChart,
} from "../charts/estimation/useEstimationChart";
import {
	featureSizeChartReads,
	featureSizePercentilesTileReads,
	type RangeOnItsWayOut,
	useFeatureSizeChart,
	useFeatureSizePercentilesTile,
} from "../charts/featureSize/useFeatureSizeCharts";
import {
	featuresWorkedOnTileReads,
	useFeaturesWorkedOnTile,
} from "../charts/featuresWorkedOn/useFeaturesWorkedOnTile";
import {
	flowEfficiencyTileReads,
	useFlowEfficiencyTile,
} from "../charts/flowEfficiency/useFlowEfficiencyTile";
import {
	loadBalanceChartReads,
	useLoadBalanceChart,
} from "../charts/loadBalance/useLoadBalanceChart";
import {
	percentilesOverTimeChartReads,
	usePercentilesOverTimeWithSelection,
} from "../charts/overTime/usePercentilesOverTimeChart";
import {
	processBehaviourOverTimeChartReads,
	useProcessBehaviourOverTimeWithMetric,
} from "../charts/overTime/useProcessBehaviourOverTimeChart";
import {
	useWithinSleOverTimeWithHorizon,
	withinSleOverTimeChartReads,
} from "../charts/overTime/useWithinSleOverTimeChart";
import {
	predictabilityChartReads,
	usePredictabilityChart,
} from "../charts/predictability/usePredictabilityChart";
import {
	predictabilityTileReads,
	usePredictabilityTile,
} from "../charts/predictability/usePredictabilityTile";
import { processBehaviourWidgets } from "../charts/processBehaviour/useProcessBehaviourChart";
import {
	sleRiskTileReads,
	useSleRiskTile,
} from "../charts/sleRisk/useSleRiskTile";
import type { ChartView } from "../charts/standAloneChart";
import { useThroughputWithFilter } from "../charts/throughput/ThroughputChart";
import { throughputChartReads } from "../charts/throughput/useThroughputChart";
import {
	timePerStateChartReads,
	useTimePerStateChart,
} from "../charts/timePerState/useTimePerStateChart";
import {
	totalArrivalsTileReads,
	useTotalArrivalsTile,
} from "../charts/totalArrivals/useTotalArrivalsTile";
import {
	totalThroughputTileReads,
	useTotalThroughputTile,
} from "../charts/totalThroughput/useTotalThroughputTile";
import {
	useWorkDistributionChart,
	workDistributionChartReads,
} from "../charts/workDistribution/useWorkDistributionChart";
import {
	flowDiagramReads,
	useFlowDiagram,
} from "../charts/workInProgress/useFlowDiagram";
import {
	staleTileReads,
	useStaleTile,
} from "../charts/workInProgress/useStaleTile";
import {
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

/** What a chart still takes from the Metrics tab, which gets it elsewhere, and the settings the tab keeps for it. */
export type MovedWidgetExtras = AgingLines &
	CycleTimePercentilesSettings &
	RangeOnItsWayOut;

/** What decides which answers a chart always asks. */
export type AskingWith = {
	/** The Cycle Time the percentiles are of, or null for the default one. */
	readonly percentilesDefinitionId: number | null;
	readonly blackoutPeriodService: IBlackoutPeriodService;
};

export type MovedWidgetDefinition = {
	readonly useChart: (
		unit: ChartUnit,
		range: DayRange,
		extras?: MovedWidgetExtras,
	) => ChartView;
	/** What the chart always asks; an answer only a setting asks for is let go with the chart. */
	readonly reads: (
		asking: AskingWith,
		unit: ChartUnit,
	) => readonly MetricRead<unknown>[];
};

/** The widgets of the Metrics tab that ask for their own data. */
export const movedWidgets = {
	throughput: {
		useChart: useThroughputWithFilter,
		reads: () => throughputChartReads,
	},
	wipOverTime: {
		useChart: useWorkInProgressChart,
		reads: () => workInProgressChartReads,
	},
	arrivals: { useChart: useArrivalsChart, reads: () => arrivalsChartReads },
	totalWorkItemAgeOverTime: {
		useChart: useTotalAgeOverTimeChart,
		reads: () => totalAgeOverTimeChartReads,
	},
	stacked: { useChart: useFlowDiagram, reads: () => flowDiagramReads },
	wipOverview: { useChart: useWipTile, reads: (_, unit) => wipTileReads(unit) },
	staleOverview: { useChart: useStaleTile, reads: () => staleTileReads },
	totalWorkItemAge: {
		useChart: useTotalAgeTile,
		reads: (_, unit) => totalAgeTileReads(unit),
	},
	aging: { useChart: useAgingChart, reads: (_, unit) => agingChartReads(unit) },
	predictabilityScore: {
		useChart: usePredictabilityTile,
		reads: () => predictabilityTileReads,
	},
	predictabilityScoreDetails: {
		useChart: usePredictabilityChart,
		reads: () => predictabilityChartReads,
	},
	totalThroughput: {
		useChart: useTotalThroughputTile,
		reads: () => totalThroughputTileReads,
	},
	totalArrivals: {
		useChart: useTotalArrivalsTile,
		reads: () => totalArrivalsTileReads,
	},
	cycleScatter: {
		useChart: useCycleTimeScatterplotWithChoices,
		reads: ({ blackoutPeriodService }) =>
			cycleTimeScatterplotReads(blackoutPeriodService),
	},
	percentiles: {
		useChart: useCycleTimePercentilesTile,
		reads: ({ percentilesDefinitionId }) =>
			cycleTimePercentilesTileReads(percentilesDefinitionId),
	},
	withinSle: { useChart: useWithinSleTile, reads: () => withinSleTileReads },
	workItemAgePercentiles: {
		useChart: useWorkItemAgePercentilesTile,
		reads: (_, unit) => workItemAgePercentilesTileReads(unit),
	},
	throughputPbc: processBehaviourWidgets.THROUGHPUT,
	arrivalsPbc: processBehaviourWidgets.ARRIVALS,
	wipPbc: processBehaviourWidgets.WORK_IN_PROGRESS,
	totalWorkItemAgePbc: processBehaviourWidgets.TOTAL_WORK_ITEM_AGE,
	cycleTimePbc: processBehaviourWidgets.CYCLE_TIME,
	featureSizePbc: processBehaviourWidgets.FEATURE_SIZE,
	loadBalanceMatrix: {
		useChart: useLoadBalanceChart,
		reads: () => loadBalanceChartReads,
	},
	blockedOverview: {
		useChart: useBlockedTile,
		reads: () => blockedTileReads,
	},
	blockedCountHistory: {
		useChart: useBlockedOverTimeChart,
		reads: () => blockedOverTimeChartReads,
	},
	stateTimeCumulative: {
		useChart: useTimePerStateChart,
		reads: () => timePerStateChartReads,
	},
	flowEfficiency: {
		useChart: useFlowEfficiencyTile,
		reads: () => flowEfficiencyTileReads,
	},
	percentilesOverTime: {
		useChart: usePercentilesOverTimeWithSelection,
		reads: () => percentilesOverTimeChartReads,
	},
	pbcOverTime: {
		useChart: useProcessBehaviourOverTimeWithMetric,
		reads: () => processBehaviourOverTimeChartReads,
	},
	withinSleOverTime: {
		useChart: useWithinSleOverTimeWithHorizon,
		reads: () => withinSleOverTimeChartReads,
	},
	featureSize: {
		useChart: useFeatureSizeChart,
		reads: (_, unit) => featureSizeChartReads(unit),
	},
	featureSizePercentiles: {
		useChart: useFeatureSizePercentilesTile,
		reads: () => featureSizePercentilesTileReads,
	},
	estimationVsCycleTime: {
		useChart: useEstimationChart,
		reads: () => estimationChartReads,
	},
	sleRisk: { useChart: useSleRiskTile, reads: () => sleRiskTileReads },
	featuresWorkedOnOverview: {
		useChart: useFeaturesWorkedOnTile,
		reads: () => featuresWorkedOnTileReads,
	},
	workDistribution: {
		useChart: useWorkDistributionChart,
		reads: workDistributionChartReads,
	},
} satisfies Record<string, MovedWidgetDefinition>;

export type MovedWidgetKey = keyof typeof movedWidgets;

/** Every answer the moved widgets of these categories need, each once. */
export function readsOfCategories(
	categories: readonly CategoryKey[],
	unit: ChartUnit,
	asking: AskingWith,
): readonly MetricRead<unknown>[] {
	const reads = categories
		.flatMap((category) => getWidgetsForCategory(category, ownerKindOf(unit)))
		.map(({ widgetKey }) => widgetKey)
		.flatMap((widgetKey): readonly MetricRead<unknown>[] => {
			const { reads }: MovedWidgetDefinition = movedWidgets[widgetKey];
			return reads(asking, unit);
		});
	return [...new Set(reads)];
}
