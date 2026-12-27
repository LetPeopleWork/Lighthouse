import type { RunChartData } from "../../../models/Metrics/RunChartData";
import type { ViewDataPayload } from "../../../pages/Common/MetricsView/WidgetShell";
import { extractWorkItems } from "../../../pages/Common/MetricsView/workItemLookup";
import { type ChartUnit, ownerKindOf } from "./chartUnit";

export const closedTitle = (unit: ChartUnit) => `${unit.itemsWord} Completed`;
export const startedTitle = (unit: ChartUnit) => `${unit.itemsWord} Started`;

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
