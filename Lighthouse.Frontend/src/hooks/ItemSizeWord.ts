import { createContext, useContext } from "react";
import type { CountedItems } from "../models/Levels/CountedItems";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import { useTerminology } from "../services/TerminologyContext";
import { sizeTitleOf } from "../utils/charts/chartWords";

/**
 * The items one level below the unit's items, which their size counts, or null where the size is the number of Work
 * Items. Read by the size values and the info texts that say what a size counts.
 */
export const ItemSizeWord = createContext<CountedItems | null>(null);

/** The words of the size metrics, which name the sized items in the unit's own words on every level, and count each size in the items it counts. */
export const useSizeWords = (): {
	readonly title: string;
	readonly noneSized: string;
	readonly sizeOf: (count: number) => string;
} => {
	const { getTerm } = useTerminology();
	const countedItems = useContext(ItemSizeWord) ?? {
		singular: getTerm(TERMINOLOGY_KEYS.WORK_ITEM),
		plural: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
	};
	const itemsTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);
	return {
		sizeOf: (count) =>
			`${count} ${count === 1 ? countedItems.singular : countedItems.plural}`,
		title: sizeTitleOf(itemsTerm),
		noneSized: `No closed ${itemsTerm} with a non-zero size were found in the selected date range.`,
	};
};
