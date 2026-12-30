import type {
	ListColumn,
	ListItem,
} from "../../../../components/Common/WorkItemsDialog/listColumns";

/** What a section's list is set to; without `first` it shows every item. */
export interface ListSettings {
	readonly columns: readonly string[];
	readonly orderBy: string;
	readonly descending: boolean;
	readonly first?: number | null;
}

export interface ItemList {
	readonly rows: readonly ListItem[];
	/** How many items the chart stands on that the reader may open. */
	readonly total: number;
	readonly hidden: number;
}

export const itemListOf = (
	_behindTheChart: {
		readonly items: readonly ListItem[];
		readonly hiddenCount?: number;
	},
	_list: ListSettings,
	_columns: readonly ListColumn[],
): ItemList => ({ rows: [], total: 0, hidden: 0 });

/** The line above the table. */
export const listLineOf = (
	_list: ItemList,
	_order: { readonly header: string; readonly descending: boolean },
	_itemsWord: string,
): string => "";

/** What a new list of a chart starts with, out of the columns the chart offers. */
export const startListOf = (
	_chart: string,
	_offered: readonly string[],
): ListSettings => ({ columns: [], orderBy: "", descending: false });
