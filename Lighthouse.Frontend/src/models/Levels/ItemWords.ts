import type { CountedItems } from "./CountedItems";

/** The words a level's items go by, and what their size counts. */
export interface ItemWords {
	readonly itemSingular: string;
	readonly itemPlural: string;
	/**
	 * The items one level below, which an item's size counts once that level is not the Teams'; null right above the
	 * Teams, where an item's size is the number of its Work Items.
	 */
	readonly sizedBy: CountedItems | null;
}
