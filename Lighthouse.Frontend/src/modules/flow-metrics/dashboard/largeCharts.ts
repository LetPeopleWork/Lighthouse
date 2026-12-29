import {
	getCategories,
	getWidgetsForCategory,
	type LargeWidgetKey,
	type WidgetPlacement,
} from "../../../pages/Common/MetricsView/categoryMetadata";

export type LargeChartKey = LargeWidgetKey;

const isLarge = (
	placement: WidgetPlacement,
): placement is WidgetPlacement & { readonly widgetKey: LargeChartKey } =>
	placement.size === "large";

/** The large charts the Metrics tab has for a unit on the lowest level or on one above it, in the order of the tab. */
export const largeChartsOf = (
	unitIs: "leaf" | "upper",
): readonly LargeChartKey[] =>
	getCategories()
		.flatMap(({ key }) =>
			getWidgetsForCategory(key, unitIs === "leaf" ? "team" : "portfolio"),
		)
		.filter(isLarge)
		.map(({ widgetKey }) => widgetKey);
