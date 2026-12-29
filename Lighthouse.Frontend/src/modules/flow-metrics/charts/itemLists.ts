import type { RunChartData } from "../../../models/Metrics/RunChartData";
import type { ISleRisk } from "../../../models/Metrics/SleRisk";
import type { IWorkItem } from "../../../models/WorkItem";
import type { RagTerms } from "../../../pages/Common/MetricsView/ragTypes";
import type { ViewDataPayload } from "../../../pages/Common/MetricsView/WidgetShell";
import { extractWorkItems } from "../../../pages/Common/MetricsView/workItemLookup";
import { itemChartWordsOf } from "../../../utils/charts/chartWords";
import {
	buildSleRiskColumnDescriptor,
	sleRiskColumnDescription,
	sleRiskColumnHeaderName,
} from "../../../utils/charts/sleRisk";
import { type ChartUnit, ownerKindOf } from "./chartUnit";

export const closedTitle = (unit: ChartUnit) =>
	itemChartWordsOf(unit.itemsWord).throughput;
export const startedTitle = (unit: ChartUnit) =>
	itemChartWordsOf(unit.itemsWord).arrivals;

/** The list behind every chart about closed items. */
export const closedItemsOf = (
	unit: ChartUnit,
	closed: RunChartData | null,
): ViewDataPayload => ({
	title: closedTitle(unit),
	items: extractWorkItems(closed?.workItemsPerUnitOfTime),
	context: "closedItems",
	ownerKind: ownerKindOf(unit),
});

/** The list behind every chart about started items. */
export const startedItemsOf = (
	unit: ChartUnit,
	started: RunChartData | null,
): ViewDataPayload => ({
	title: startedTitle(unit),
	items: extractWorkItems(started?.workItemsPerUnitOfTime),
	context: "arrivals",
	ownerKind: ownerKindOf(unit),
});

/** The list behind every chart about the Cycle Times of the closed items. */
export const closedCycleTimesOf = (
	unit: ChartUnit,
	items: IWorkItem[] | null,
	terms: RagTerms,
): ViewDataPayload => ({
	title: `Closed ${terms.workItems}`,
	items: items ?? [],
	context: "closedItems",
	ownerKind: ownerKindOf(unit),
	sle: unit.sle?.value,
});

/** Every list of what is in flight today carries the risk of missing the Service Level Expectation. */
export const inFlightItemsOf = (
	unit: ChartUnit,
	items: IWorkItem[] | null,
	sleRiskValues: ISleRisk[],
	terms: RagTerms,
): ViewDataPayload => ({
	title: `${unit.itemsWord} in Progress`,
	items: items ?? [],
	context: "inProgress",
	ownerKind: ownerKindOf(unit),
	sleRiskColumn: buildSleRiskColumnDescriptor({
		answers: sleRiskValues,
		headerName: sleRiskColumnHeaderName(terms.sle),
		description: sleRiskColumnDescription(terms.workItem, terms.sle),
		workItemTerm: terms.workItem,
		workItemsTerm: terms.workItems,
		sleTerm: terms.sle,
		sleRangeInDays: unit.sleRangeInDays,
	}),
});
