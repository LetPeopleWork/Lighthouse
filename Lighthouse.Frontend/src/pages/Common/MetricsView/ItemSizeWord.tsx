import { createContext } from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";

/**
 * The items one level below the unit's items, which their size counts, or null where the size is the number of Work
 * Items. Read by the info texts that say what a size counts.
 */
export const ItemSizeWord = createContext<string | null>(null);

/** The words of the size metrics, which name the sized items in the unit's own words on every level, never what their size counts. */
export const useSizeWords = (): {
	readonly title: string;
	readonly noneSized: string;
} => {
	const { getTerm } = useTerminology();
	const itemsTerm = getTerm(TERMINOLOGY_KEYS.FEATURES);
	return {
		title: `${itemsTerm} Size`,
		noneSized: `No closed ${itemsTerm} with a non-zero size were found in the selected date range.`,
	};
};
