import type {
	ListColumn,
	ListItem,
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

export type Compared = "numbers" | "dates" | "text";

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

const orderInWords = ({ header, descending, compares }: ListOrder): string => {
	if (compares === "text") {
		return `by ${header}, ${descending ? "Z to A" : "A to Z"}`;
	}
	const [most, least] =
		compares === "dates" ? ["latest", "earliest"] : ["highest", "lowest"];
	return `${descending ? most : least} ${header} first`;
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
	if (chart === "blocked-over-time") return "blockedSince";
	return offered.includes("workItemAge") ? "workItemAge" : "cycleTime";
};

const NEW_LIST_LENGTH = 10;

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
