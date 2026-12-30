import {
	type Compared,
	type ListColumn,
	type ListColumnWords,
	type ListItem,
	listColumnsOf,
} from "../../../../components/Common/WorkItemsDialog/listColumns";

/** What a section's list is set to; without `first` it shows every item. */
export interface ListSettings {
	readonly columns: string[];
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

/** Without an SLE there is no risk to show or to order by; the age, which the risk follows from, orders in its place. */
export const listAsDrawn = (
	list: ListSettings,
	hasNoSle: boolean,
): ListSettings =>
	hasNoSle
		? {
				...list,
				columns: list.columns.filter((column) => column !== "sleRisk"),
				orderBy: list.orderBy === "sleRisk" ? "workItemAge" : list.orderBy,
			}
		: list;

/** The columns a list shows, its names where none of them can be, and the one it is ordered by, shown or not. */
export const columnsAsDrawn = (list: ListSettings, words: ListColumnWords) => {
	const columns = listColumnsOf(list.columns, words);
	return {
		columns: columns.length > 0 ? columns : listColumnsOf(["name"], words),
		order: listColumnsOf([list.orderBy], words).at(0),
	};
};

type Value = string | number;

const DAY_OR_MOMENT = /^\d{4}-\d{2}-\d{2}/;

const momentOf = (value: Value): number => {
	if (typeof value === "number") return value;
	return DAY_OR_MOMENT.test(value) ? Date.parse(value) : Number.NaN;
};

const numberOf = (value: Value): number =>
	String(value).trim() === "" ? Number.NaN : Number(value);

const asText = (one: Value, other: Value): number =>
	String(one).localeCompare(String(other), undefined, { numeric: true });

const sortValueOf = (item: ListItem, column?: ListColumn): Value | null => {
	const value = column?.valueOf(item) ?? null;
	return value === "" ? null : value;
};

/** As numbers only when every value is one, as moments when every one is a date, else as text. */
export const comparedAs = (
	items: readonly ListItem[],
	column: ListColumn,
): Compared => {
	if (column.compares) return column.compares;
	const values = items.flatMap((item) => sortValueOf(item, column) ?? []);
	if (values.every((value) => Number.isFinite(numberOf(value))))
		return "numbers";
	return values.every((value) => Number.isFinite(momentOf(value)))
		? "dates"
		: "text";
};

const comparisonOf: Record<Compared, (one: Value, other: Value) => number> = {
	numbers: (one, other) => numberOf(one) - numberOf(other),
	dates: (one, other) => momentOf(one) - momentOf(other),
	text: asText,
};

export const itemListOf = (
	behindTheChart: {
		readonly items: readonly ListItem[];
		readonly hiddenCount?: number;
	},
	list: ListSettings,
	columns: readonly ListColumn[],
): ItemList => {
	const { items, hiddenCount = 0 } = behindTheChart;
	const order = columns.find(({ id }) => id === list.orderBy);
	const compare = comparisonOf[order ? comparedAs(items, order) : "text"];
	const direction = list.descending ? -1 : 1;
	const sorted = [...items].sort((one, other) => {
		const [a, b] = [sortValueOf(one, order), sortValueOf(other, order)];
		if (a === null || b === null) {
			return Number(a === null) - Number(b === null);
		}
		return direction * compare(a, b);
	});
	return {
		rows: sorted.slice(0, list.first ?? undefined),
		total: items.length,
		hidden: hiddenCount,
	};
};

/** What a list is ordered by; without it the items stand as the chart has them. */
export interface ListOrder {
	readonly header: string;
	readonly descending: boolean;
	readonly compares?: Compared;
}

/** What comes first, said once for the line above the table and for the settings. */
const ORDER_WORDS: Record<
	Compared,
	{ readonly descending: string; readonly ascending: string }
> = {
	numbers: { descending: "highest", ascending: "lowest" },
	dates: { descending: "latest", ascending: "earliest" },
	text: { descending: "Z to A", ascending: "A to Z" },
};

const capitalised = (word: string) =>
	`${word.charAt(0).toUpperCase()}${word.slice(1)}`;

/** The two choices of the order. Without a kind, as for an additional field, both ways of reading are said. */
export const orderChoicesOf = (compares: Compared | undefined) => {
	if (compares === undefined) {
		return {
			descending: "High to low, Z to A",
			ascending: "Low to high, A to Z",
		};
	}
	const { descending, ascending } = ORDER_WORDS[compares];
	if (compares === "text") return { descending, ascending };
	return {
		descending: `${capitalised(descending)} first`,
		ascending: `${capitalised(ascending)} first`,
	};
};

const orderInWords = ({ header, descending, compares }: ListOrder): string => {
	const kind = compares ?? "numbers";
	const word = ORDER_WORDS[kind][descending ? "descending" : "ascending"];
	return kind === "text" ? `by ${header}, ${word}` : `${word} ${header} first`;
};

/** The line above the table. */
export const listLineOf = (
	{ rows, total, hidden }: ItemList,
	order: ListOrder | undefined,
	itemsWord: string,
): string => {
	const count = `${rows.length} of ${total} ${itemsWord}`;
	const counted = order ? `${count}, ${orderInWords(order)}` : count;
	const shown = total === 0 ? `No ${itemsWord} match` : counted;
	return hidden > 0 ? `${shown}, ${hidden} not shown` : shown;
};

/**
 * The columns after a pick. One that cannot be offered just now stays, and at least one that can
 * must stay picked, or nothing happens.
 */
export const listWithColumns = (
	list: ListSettings,
	picked: readonly string[],
	isOffered: (column: string) => boolean,
): ListSettings | null => {
	if (picked.length === 0) return null;
	const columns = [
		...picked,
		...list.columns.filter((column) => !isOffered(column)),
	];
	return {
		...list,
		columns,
		orderBy: columns.includes(list.orderBy) ? list.orderBy : columns[0],
	};
};

const measureOf = (chart: string, offered: readonly string[]): string => {
	if (chart.startsWith("feature-size")) return "size";
	// Nearly all of their items are finished, and a finished item has no age.
	if (chart === "cumulative-flow" || chart === "work-distribution") {
		return "cycleTime";
	}
	if (chart === "blocked-over-time") return "blockedSince";
	return offered.includes("workItemAge") ? "workItemAge" : "cycleTime";
};

const NEW_LIST_LENGTH = 10;
export const MOST_ROWS = 500;

export const isRowCount = (count: number): boolean =>
	Number.isInteger(count) && count >= 1 && count <= MOST_ROWS;

/** Whether the count of rows a list was given is one the server takes; no list and every row are. */
export const hasRightRowCount = (list: ListSettings | null | undefined) =>
	list?.first === null || list?.first === undefined || isRowCount(list.first);

/** What a new list of a chart starts with, out of the columns the chart offers. */
export const startListOf = (
	chart: string,
	offered: readonly string[],
): ListSettings => {
	const measure = measureOf(chart, offered);
	const columns = [
		"name",
		"state",
		measure,
		...(measure === "workItemAge" ? ["sleRisk"] : []),
	].filter((column) => offered.includes(column));
	return {
		columns,
		orderBy: columns.includes(measure) ? measure : (columns[0] ?? ""),
		// The earliest date an item was blocked is the one blocked the longest.
		descending: measure !== "blockedSince",
		first: NEW_LIST_LENGTH,
	};
};
