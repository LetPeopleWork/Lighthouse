import type { CountedItems } from "./CountedItems";

/** The words a level's items go by, and what their size counts. */
export interface ItemWords {
	readonly itemSingular: string;
	readonly itemPlural: string;
	/** The items one level below; the Work Items term stands in where no level below is known. */
	readonly childItemPlural: string;
	/** Whether units of the level can give an item without children a default size; only right above the leaf units. */
	readonly hasDefaultSize: boolean;
	/**
	 * The items one level below, which an item's size counts once that level is not the Teams'; null right above the
	 * Teams, where an item's size is the number of its Work Items.
	 */
	readonly sizedBy: CountedItems | null;
}
