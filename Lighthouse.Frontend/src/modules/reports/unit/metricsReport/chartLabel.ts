import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { type LargeChartKey, largeChartLabelOf } from "../../../flow-metrics";
import type { ItemWordsOfUnit } from "../wizard/itemWordsOfUnit";

interface WordsForLabels {
	readonly getTerm: (key: string) => string;
	/** Missing while the report is not for one unit. */
	readonly itemWords?: ItemWordsOfUnit;
}

/** What the items whose size is measured are called; the instance's Features where the report is not for one unit. */
export const sizedItemsWordOf = ({ getTerm, itemWords }: WordsForLabels) =>
	itemWords?.sizedItems ?? getTerm(TERMINOLOGY_KEYS.FEATURES);

/** The name and category a chart is picked by, in the words of the unit. */
export const chartLabelOf = (
	chart: LargeChartKey,
	{ getTerm, itemWords }: WordsForLabels,
) =>
	largeChartLabelOf(chart, {
		getTerm,
		itemsWord: itemWords?.items ?? getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
		sizedItemsWord: sizedItemsWordOf({ getTerm, itemWords }),
	});
