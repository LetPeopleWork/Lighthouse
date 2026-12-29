import {
	categoryNameOf,
	getCategories,
	getWidgetsForCategory,
	type LargeWidgetKey,
	type WidgetPlacement,
} from "../../../pages/Common/MetricsView/categoryMetadata";
import { chartWordsOf, sizeTitleOf } from "../../../utils/charts/chartWords";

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

type WordsForCharts = {
	readonly getTerm: (key: string) => string;
	/** What the level of the unit calls its items. */
	readonly itemsWord: string;
	/** What the items are called whose size is measured. */
	readonly sizedItemsWord: string;
};

const categoryOf = (chart: LargeChartKey) =>
	getCategories().find(({ key }) =>
		getWidgetsForCategory(key, "portfolio").some(
			({ widgetKey }) => widgetKey === chart,
		),
	);

/** What a large chart is picked by: its name, and the category it stands in on the Metrics tab. */
export const largeChartLabelOf = (
	chart: LargeChartKey,
	{ getTerm, itemsWord, sizedItemsWord }: WordsForCharts,
): { readonly name: string; readonly category?: string } => {
	const category = categoryOf(chart);
	const sizeTitle = sizeTitleOf(sizedItemsWord);
	return {
		name: chartWordsOf({ getTerm, itemsWord, sizeTitle })[chart].name,
		category: category && categoryNameOf(category, sizedItemsWord),
	};
};
