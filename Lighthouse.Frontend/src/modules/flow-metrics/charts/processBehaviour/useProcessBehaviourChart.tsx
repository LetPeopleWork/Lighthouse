import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import ProcessBehaviourChartBody, {
	ProcessBehaviourChartType,
} from "../../../../components/Common/Charts/ProcessBehaviourChart";
import ThroughputChartFilterToggle from "../../../../components/Common/Charts/ThroughputChart/ThroughputChartFilterToggle";
import type { ProcessBehaviourMetric } from "../../../../generated/graphql";
import { useSizeWords } from "../../../../hooks/ItemSizeWord";
import { dayOf } from "../../../../hooks/metricsQuery";
import { useLicenseRestrictions } from "../../../../hooks/useLicenseRestrictions";
import type { ProcessBehaviourChartData } from "../../../../models/Metrics/ProcessBehaviourChartData";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { computePbcRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import type { ViewDataPayload } from "../../../../pages/Common/MetricsView/WidgetShell";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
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
import { type ChartUnit, hasSizedItems, ownerKindOf } from "../chartUnit";
import { closedTitle, startedTitle } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { useForecastFilterStillThere } from "../useLostSource";

export type ProcessBehaviourSettings = {
	readonly metric: ProcessBehaviourMetric;
	/** Counts for the Throughput chart alone. */
	readonly filtered: boolean;
	readonly onFilteredChange?: (filtered: boolean) => void;
};

type MetricWords = {
	readonly terms: ReturnType<typeof useRagTerms>;
	readonly sizeTitle: string;
	readonly workInProgress: string;
};

type ListAsked = {
	readonly unit: ChartUnit;
	readonly terms: MetricWords["terms"];
	/** Everything in progress on any day of the range is aged on its last day. */
	readonly lastDay: Date;
};

type BehaviourMetric = {
	readonly widgetKey: string;
	readonly chartType: ProcessBehaviourChartType;
	readonly title: (words: MetricWords) => string;
	/** The list behind the chart, apart from the items its points are made of. */
	readonly list: (
		asked: ListAsked,
	) => Omit<ViewDataPayload, "items" | "ownerKind">;
};

const metrics: Record<ProcessBehaviourMetric, BehaviourMetric> = {
	THROUGHPUT: {
		widgetKey: "throughputPbc",
		chartType: ProcessBehaviourChartType.Throughput,
		title: ({ terms }) => terms.throughput,
		list: ({ unit }) => ({
			title: closedTitle(unit),
			context: "closedItems",
		}),
	},
	ARRIVALS: {
		widgetKey: "arrivalsPbc",
		chartType: ProcessBehaviourChartType.Arrivals,
		title: () => "Arrivals",
		list: ({ unit }) => ({ title: startedTitle(unit), context: "arrivals" }),
	},
	WORK_IN_PROGRESS: {
		widgetKey: "wipPbc",
		chartType: ProcessBehaviourChartType.WorkInProgress,
		title: ({ workInProgress }) => workInProgress,
		list: ({ unit, lastDay }) => ({
			title: `${unit.itemsWord} In Progress`,
			context: "inProgress",
			ageOn: lastDay,
		}),
	},
	TOTAL_WORK_ITEM_AGE: {
		widgetKey: "totalWorkItemAgePbc",
		chartType: ProcessBehaviourChartType.TotalWorkItemAge,
		title: ({ terms }) => `Total ${terms.workItemAge}`,
		list: ({ unit, lastDay }) => ({
			title: `${unit.itemsWord} Contributing to Total Age`,
			context: "inProgress",
			ageOn: lastDay,
		}),
	},
	CYCLE_TIME: {
		widgetKey: "cycleTimePbc",
		chartType: ProcessBehaviourChartType.CycleTime,
		title: ({ terms }) => terms.cycleTime,
		list: ({ unit, terms }) => ({
			title: `Closed ${terms.workItems}`,
			context: "closedItems",
			sle: unit.sle?.value,
		}),
	},
	FEATURE_SIZE: {
		widgetKey: "featureSizePbc",
		chartType: ProcessBehaviourChartType.FeatureSize,
		title: ({ sizeTitle }) => sizeTitle,
		list: ({ terms }) => ({ title: terms.features, context: "featureSize" }),
	},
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

/** One hook for the six process behaviour charts, which differ by the metric alone. */
export function useProcessBehaviourChart(
	unit: ChartUnit,
	range: DayRange,
	{ metric, filtered, onFilteredChange }: ProcessBehaviourSettings,
): ChartView {
	const { licenseStatus } = useLicenseRestrictions();
	const terms = useRagTerms();
	const { getTerm } = useTerminology();
	const sizeWords = useSizeWords();
	const { chartType, title: titleOf, list } = metrics[metric];
	const title = titleOf({
		terms,
		sizeTitle: sizeWords.title,
		workInProgress: getTerm(TERMINOLOGY_KEYS.WORK_IN_PROGRESS),
	});
	const isOnThisLevel = metric !== "FEATURE_SIZE" || hasSizedItems(unit);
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

	const viewData: ViewDataPayload = {
		...list({ unit, terms, lastDay: dayOf(range.to) }),
		items: [...(itemsOfEverything.answer?.values() ?? [])],
		ownerKind: ownerKindOf(unit),
	};
	const chartOf = (shown: ProcessBehaviourChartData) => (
		<ProcessBehaviourChartBody
			data={shown}
			title={title}
			noDataText={metric === "FEATURE_SIZE" ? sizeWords.noneSized : undefined}
			workItemLookup={items ?? undefined}
			type={chartType}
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

	const view: ChartView = isOnThisLevel
		? {
				status: queriesStateOf(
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
			}
		: {
				status: "ready",
				hasContentToDim: false,
				body: chartOf(NOTHING_TO_CHART),
			};

	return useForecastFilterStillThere(
		view,
		isFiltered && onFilteredChange === undefined,
		unit,
	);
}

/** The chart of one metric with its own choice of what the forecast filter lets through. */
const widgetOf = (metric: ProcessBehaviourMetric) => ({
	widgetKey: metrics[metric].widgetKey,
	useChart: function useChartWithOwnFilter(
		unit: ChartUnit,
		range: DayRange,
	): ChartView {
		const [filtered, setFiltered] = useChartChoice("filtered", useState(false));
		return useProcessBehaviourChart(unit, range, {
			metric,
			filtered,
			onFilteredChange: setFiltered,
		});
	},
	/** What the chart always asks. */
	reads: () => [
		processBehaviourReads[metric],
		processBehaviourItemsReads[metric],
	],
});

export const processBehaviourWidgets = {
	THROUGHPUT: widgetOf("THROUGHPUT"),
	ARRIVALS: widgetOf("ARRIVALS"),
	WORK_IN_PROGRESS: widgetOf("WORK_IN_PROGRESS"),
	TOTAL_WORK_ITEM_AGE: widgetOf("TOTAL_WORK_ITEM_AGE"),
	CYCLE_TIME: widgetOf("CYCLE_TIME"),
	FEATURE_SIZE: widgetOf("FEATURE_SIZE"),
};
