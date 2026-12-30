import type { IWorkItem } from "../../../models/WorkItem";

/** An item with what only a list asks the server for. */
export type ListItem = IWorkItem & {
	readonly tags?: readonly string[];
	readonly additionalFieldValues?: readonly {
		readonly definitionId: number;
		readonly value: string | null;
	}[];
};

/** A column of a list: what it sorts an item by and what it says about it. */
export interface ListColumn {
	readonly id: string;
	readonly header: string;
	readonly valueOf: (item: ListItem) => number | string | null;
	readonly textOf: (item: ListItem) => string;
}

export interface ListColumnWords {
	readonly getTerm: (key: string) => string;
	/** The unit's additional fields; one that is not among them was deleted. */
	readonly fields: readonly { readonly id: number; readonly name: string }[];
}

export const listColumnsOf = (
	_ids: readonly string[],
	_words: ListColumnWords,
): ListColumn[] => [];
