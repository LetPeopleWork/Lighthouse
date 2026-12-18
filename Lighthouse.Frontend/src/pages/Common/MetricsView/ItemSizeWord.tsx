import { createContext, useContext } from "react";

/**
 * The items one level below the unit's items, which their size counts, or null where the size is the number of Work
 * Items. Read by every size title of the Metrics tab.
 */
export const ItemSizeWord = createContext<string | null>(null);

/** The title of a size metric: "Epics Size" right above the Teams, "Size (Epics)" where the size counts the Epics below. */
export const useSizeTitle = (): ((itemsTerm: string) => string) => {
	const sizedBy = useContext(ItemSizeWord);
	return (itemsTerm) =>
		sizedBy === null ? `${itemsTerm} Size` : `Size (${sizedBy})`;
};
