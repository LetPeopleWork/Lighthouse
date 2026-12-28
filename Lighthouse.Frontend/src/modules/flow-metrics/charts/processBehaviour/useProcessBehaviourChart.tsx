import { useState } from "react";
import ProcessBehaviourChartBody, {
	ProcessBehaviourChartType,
} from "../../../../components/Common/Charts/ProcessBehaviourChart";
import ThroughputChartFilterToggle from "../../../../components/Common/Charts/ThroughputChart/ThroughputChartFilterToggle";
import type { ProcessBehaviourMetric } from "../../../../generated/graphql";
import { useLicenseRestrictions } from "../../../../hooks/useLicenseRestrictions";
import { dayOf } from "../../../../hooks/useMetricsQuery";
import { TEAM_LEVEL } from "../../../../models/Mapping/UnitLevel";
import type { ProcessBehaviourChartData } from "../../../../models/Metrics/ProcessBehaviourChartData";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import type { IWorkItem } from "../../../../models/WorkItem";
import { useSizeWords } from "../../../../pages/Common/MetricsView/ItemSizeWord";
import { computePbcRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import type { ViewDataPayload } from "../../../../pages/Common/MetricsView/WidgetShell";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import { useTerminology } from "../../../../services/TerminologyContext";
import type { DayRange } from "../../reads/metricRead";
import {
	filteredThroughputBehaviourItemsRead,
	processBehaviourItemsReads,
} from "../../reads/processBehaviourItemsRead";
import {
	filteredThroughputBehaviourRead,
	processBehaviourReads,
} from "../../reads/processBehaviourRead";
import { useMetricRead } from "../../reads/useMetricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { closedTitle, startedTitle } from "../itemLists";
import type { ChartView } from "../standAloneChart";

export type ProcessBehaviourSettings = {
	readonly metric: ProcessBehaviourMetric;
	/** Counts for the Throughput chart alone. */
	readonly filtered: boolean;
	readonly onFilteredChange: (filtered: boolean) => void;
};

function useTitleOf(metric: ProcessBehaviourMetric): string {
	const terms = useRagTerms();
	const { getTerm } = useTerminology();
	const sizeWords = useSizeWords();
	const titles: Record<ProcessBehaviourMetric, string> = {
		THROUGHPUT: terms.throughput,
		ARRIVALS: "Arrivals",
		WORK_IN_PROGRESS: getTerm(TERMINOLOGY_KEYS.WORK_IN_PROGRESS),
		TOTAL_WORK_ITEM_AGE: `Total ${terms.workItemAge}`,
		CYCLE_TIME: terms.cycleTime,
		FEATURE_SIZE: sizeWords.title,
	};
	return titles[metric];
}

const chartTypes: Record<ProcessBehaviourMetric, ProcessBehaviourChartType> = {
	THROUGHPUT: ProcessBehaviourChartType.Throughput,
	ARRIVALS: ProcessBehaviourChartType.Arrivals,
	WORK_IN_PROGRESS: ProcessBehaviourChartType.WorkInProgress,
	TOTAL_WORK_ITEM_AGE: ProcessBehaviourChartType.TotalWorkItemAge,
	CYCLE_TIME: ProcessBehaviourChartType.CycleTime,
	FEATURE_SIZE: ProcessBehaviourChartType.FeatureSize,
};

const NOTHING_TO_CHART: ProcessBehaviourChartData = {
	status: "Ready",
	statusReason: "",
	xAxisKind: "Date",
	average: 0,
	upperNaturalProcessLimit: 0,
	lowerNaturalProcessLimit: 0,
	baselineConfigured: false,
	dataPoints: [],
};

/** The list behind each chart: the items its points are made of. */
function useViewDataOf(
	metric: ProcessBehaviourMetric,
	unit: ChartUnit,
	range: DayRange,
	items: Map<number, IWorkItem> | null,
): ViewDataPayload {
	const terms = useRagTerms();
	const listed = {
		items: [...(items?.values() ?? [])],
		ownerKind: ownerKindOf(unit),
	};
	// Everything in progress on any day of the range is aged on its last day.
	const inProgress = {
		...listed,
		context: "inProgress" as const,
		ageOn: dayOf(range.to),
	};
	const lists: Record<ProcessBehaviourMetric, ViewDataPayload> = {
		THROUGHPUT: {
			...listed,
			title: closedTitle(unit),
			context: "closedItems",
		},
		ARRIVALS: { ...listed, title: startedTitle(unit), context: "arrivals" },
		WORK_IN_PROGRESS: {
			...inProgress,
			title: `${unit.itemsWord} In Progress`,
		},
		TOTAL_WORK_ITEM_AGE: {
			...inProgress,
			title: `${unit.itemsWord} Contributing to Total Age`,
		},
		CYCLE_TIME: {
			...listed,
			title: `Closed ${terms.workItems}`,
			context: "closedItems",
			sle: unit.sle?.value,
		},
		FEATURE_SIZE: { ...listed, title: terms.features, context: "featureSize" },
	};
	return lists[metric];
}

/** One hook for the six process behaviour charts, which differ by the metric alone. */
export function useProcessBehaviourChart(
	unit: ChartUnit,
	range: DayRange,
	{ metric, filtered, onFilteredChange }: ProcessBehaviourSettings,
): ChartView {
	const { licenseStatus } = useLicenseRestrictions();
	const sizeWords = useSizeWords();
	const title = useTitleOf(metric);
	// A unit on the lowest level has nothing below its items, so there is no size to chart.
	const isOnThisLevel = !(
		metric === "FEATURE_SIZE" && unit.level === TEAM_LEVEL
	);
	const isFiltered = filtered && metric === "THROUGHPUT";

	const everything = useMetricRead(
		processBehaviourReads[metric],
		unit,
		range,
		isOnThisLevel,
	);
	const itemsOfEverything = useMetricRead(
		processBehaviourItemsReads[metric],
		unit,
		range,
		isOnThisLevel,
	);
	const passing = useMetricRead(
		filteredThroughputBehaviourRead,
		unit,
		range,
		isFiltered,
	);
	const itemsPassing = useMetricRead(
		filteredThroughputBehaviourItemsRead,
		unit,
		range,
		isFiltered,
	);

	const hasFilteredAnswer =
		isFiltered &&
		!passing.progress.isPending &&
		!itemsPassing.progress.isPending;
	const data = (hasFilteredAnswer ? passing.answer : null) ?? everything.answer;
	const items =
		(hasFilteredAnswer ? itemsPassing.answer : null) ??
		itemsOfEverything.answer;

	const viewData = useViewDataOf(metric, unit, range, itemsOfEverything.answer);
	const chartOf = (shown: ProcessBehaviourChartData) => (
		<ProcessBehaviourChartBody
			data={shown}
			title={title}
			noDataText={metric === "FEATURE_SIZE" ? sizeWords.noneSized : undefined}
			workItemLookup={items ?? undefined}
			type={chartTypes[metric]}
			ownerKind={ownerKindOf(unit)}
			filterToggle={
				metric === "THROUGHPUT" ? (
					<ThroughputChartFilterToggle
						isPremium={licenseStatus?.canUsePremiumFeatures ?? false}
						hasFilter={unit.hasThroughputFilter}
						filtered={filtered}
						onChange={onFilteredChange}
					/>
				) : undefined
			}
		/>
	);

	if (!isOnThisLevel) {
		return {
			status: "ready",
			hasContentToDim: false,
			body: chartOf(NOTHING_TO_CHART),
		};
	}

	return {
		status: fetchKeyStateOf(
			[
				everything.progress,
				itemsOfEverything.progress,
				...(isFiltered ? [passing.progress, itemsPassing.progress] : []),
			],
			true,
		).status,
		hasContentToDim: data !== null,
		body: data && chartOf(data),
		header: data ? computePbcRag(data) : undefined,
		viewData,
	};
}

function useChartWithOwnFilter(
	metric: ProcessBehaviourMetric,
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [filtered, setFiltered] = useState(false);
	return useProcessBehaviourChart(unit, range, {
		metric,
		filtered,
		onFilteredChange: setFiltered,
	});
}

export const useThroughputBehaviourChart = (unit: ChartUnit, range: DayRange) =>
	useChartWithOwnFilter("THROUGHPUT", unit, range);

export const useArrivalsBehaviourChart = (unit: ChartUnit, range: DayRange) =>
	useChartWithOwnFilter("ARRIVALS", unit, range);

export const useWorkInProgressBehaviourChart = (
	unit: ChartUnit,
	range: DayRange,
) => useChartWithOwnFilter("WORK_IN_PROGRESS", unit, range);

export const useTotalWorkItemAgeBehaviourChart = (
	unit: ChartUnit,
	range: DayRange,
) => useChartWithOwnFilter("TOTAL_WORK_ITEM_AGE", unit, range);

export const useCycleTimeBehaviourChart = (unit: ChartUnit, range: DayRange) =>
	useChartWithOwnFilter("CYCLE_TIME", unit, range);

export const useFeatureSizeBehaviourChart = (
	unit: ChartUnit,
	range: DayRange,
) => useChartWithOwnFilter("FEATURE_SIZE", unit, range);

/** What the chart of a metric always asks. */
export const processBehaviourChartReads = (metric: ProcessBehaviourMetric) => [
	processBehaviourReads[metric],
	processBehaviourItemsReads[metric],
];
