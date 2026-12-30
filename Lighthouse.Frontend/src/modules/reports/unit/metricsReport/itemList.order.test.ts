import { describe, expect, it } from "vitest";
import {
	type ListItem,
	listColumnsOf,
} from "../../../../components/Common/WorkItemsDialog/listColumns";
import {
	columnsAsDrawn,
	comparedAs,
	hasRightRowCount,
	itemListOf,
	type ListOrder,
	listAsDrawn,
	listLineOf,
	listWithColumns,
	orderChoicesOf,
	startListOf,
} from "./itemList";

const item = (id: number, members: object): ListItem =>
	({ id, ...members }) as unknown as ListItem;

const columnOf = (id: string) =>
	listColumnsOf([id], {
		getTerm: (key) => key,
		fields: [{ id: 12, name: "Target" }],
	})[0];

describe("A column of dates", () => {
	it.each(["startedDate", "closedDate", "blockedSince"])(
		"%s is ordered by the moment and says the day",
		(id) => {
			const column = columnOf(id);
			const items = [
				item(1, { [id]: "2026-03-02T15:00:00" }),
				item(2, { [id]: "2026-03-02T09:00:00" }),
				item(3, { [id]: null }),
			];

			const list = itemListOf(
				{ items },
				{ columns: [id], orderBy: id, descending: false },
				[column],
			);

			expect(list.rows.map((row) => row.id)).toEqual([2, 1, 3]);
			expect(items.map(column.textOf)).toEqual([
				"2026-03-02",
				"2026-03-02",
				"",
			]);
		},
	);
});

describe("The forecast column", () => {
	const column = columnOf("forecasts");

	it("says the date of the highest probability with that probability", () => {
		const forecast = item(1, {
			forecasts: [
				{ probability: 95, expectedDate: "2026-05-09T00:00:00" },
				{ probability: 50, expectedDate: "2026-04-01T00:00:00" },
			],
		});

		expect(column.textOf(forecast)).toBe("2026-05-09 (95%)");
		expect(column.valueOf(forecast)).toBe(
			new Date("2026-05-09T00:00:00").getTime(),
		);
		expect(column.textOf(item(2, {}))).toBe("");
		expect(column.valueOf(item(2, {}))).toBeNull();
	});
});

describe("The order the line above a list names", () => {
	const line = (order: ListOrder | undefined) =>
		listLineOf({ rows: [], total: 3, hidden: 0 }, order, "Work Items");

	it.each([
		["dates", false, "earliest Since first"],
		["dates", true, "latest Since first"],
		["text", false, "by Since, A to Z"],
		["text", true, "by Since, Z to A"],
		["numbers", false, "lowest Since first"],
	] as const)("for %s, descending %s", (compares, descending, words) => {
		expect(line({ header: "Since", compares, descending })).toBe(
			`0 of 3 Work Items, ${words}`,
		);
	});

	it("is left out where the list has no column to order by", () => {
		expect(line(undefined)).toBe("0 of 3 Work Items");
	});

	it.each([
		[["9", "10"], "numbers"],
		[["2026-01-01", "2026-02-01"], "dates"],
		[["2026-01-01", "soon"], "text"],
	])("follows how the values %j of a field compare", (values, compares) => {
		const items = values.map((value, id) =>
			item(id, { additionalFieldValues: [{ definitionId: 12, value }] }),
		);

		expect(comparedAs(items, columnOf("field:12"))).toBe(compares);
	});
});

describe("A pick of columns", () => {
	const list = {
		columns: ["name", "field:12"],
		orderBy: "field:12",
		descending: true,
	};
	const isOffered = (column: string) => column !== "field:12";

	it("keeps a column that cannot be offered just now, with the order it gives", () => {
		expect(listWithColumns(list, ["state"], isOffered)).toEqual({
			...list,
			columns: ["state", "field:12"],
		});
	});

	it("changes nothing when no offered column would stay", () => {
		expect(listWithColumns(list, [], isOffered)).toBeNull();
	});
});

describe("The choices of the order", () => {
	it.each([
		["cycleTime", "Highest first", "Lowest first"],
		["workItemAge", "Highest first", "Lowest first"],
		["sleRisk", "Highest first", "Lowest first"],
		["size", "Highest first", "Lowest first"],
		["estimate", "Highest first", "Lowest first"],
		["startedDate", "Latest first", "Earliest first"],
		["closedDate", "Latest first", "Earliest first"],
		["blockedSince", "Latest first", "Earliest first"],
		["forecasts", "Latest first", "Earliest first"],
		["id", "Z to A", "A to Z"],
		["name", "Z to A", "A to Z"],
		["type", "Z to A", "A to Z"],
		["state", "Z to A", "A to Z"],
		["tags", "Z to A", "A to Z"],
		["parent", "Z to A", "A to Z"],
		["field:12", "High to low, Z to A", "Low to high, A to Z"],
	])("say for %s what comes first", (id, descending, ascending) => {
		expect(orderChoicesOf(columnOf(id).compares)).toEqual({
			descending,
			ascending,
		});
	});
});

describe("A new list of a chart whose items are mostly finished", () => {
	it.each(["cumulative-flow", "work-distribution"])(
		"of %s starts with the Cycle Time, not the age",
		(chart) => {
			const start = startListOf(chart, [
				"name",
				"state",
				"cycleTime",
				"workItemAge",
			]);

			expect(start.columns).toEqual(["name", "state", "cycleTime"]);
			expect(start.orderBy).toBe("cycleTime");
		},
	);
});

describe("The count of rows of a list", () => {
	it.each([
		[1, true],
		[500, true],
		[null, true],
		[0, false],
		[501, false],
		[2.5, false],
	])("of %s can be saved: %s", (first, isRight) => {
		expect(
			hasRightRowCount({
				columns: ["name"],
				orderBy: "name",
				descending: false,
				first,
			}),
		).toBe(isRight);
	});
});

describe("The kind of a column", () => {
	const theFieldHolds = (...values: string[]) =>
		values.map((value, id) =>
			item(id, { additionalFieldValues: [{ definitionId: 12, value }] }),
		);

	it.each([
		["a blank among numbers", ["3", " "]],
		["words that end in a date", ["Release 2026-01-01"]],
		["a date cut short", ["2026-01-1"]],
	])("is text for %s", (_what, values) => {
		expect(comparedAs(theFieldHolds(...values), columnOf("field:12"))).toBe(
			"text",
		);
	});

	it("is its own for a column we know, whatever its values look like", () => {
		const items = [item(1, { name: "10" }), item(2, { name: "9" })];

		expect(comparedAs(items, columnOf("name"))).toBe("text");
	});
});

describe("The order of the items", () => {
	const items = [
		item(1, { size: null, name: "A" }),
		item(2, { size: 1, name: "B" }),
		item(3, { size: null, name: "C" }),
		item(4, { size: 2, name: "D" }),
		item(5, { size: null, name: "E" }),
	];
	const orderedBy = (orderBy: string, descending: boolean) =>
		itemListOf({ items }, { columns: ["name", "size"], orderBy, descending }, [
			columnOf("name"),
			columnOf("size"),
		]).rows.map(({ id }) => id);

	it.each([
		[false, [2, 4, 1, 3, 5]],
		[true, [4, 2, 1, 3, 5]],
	])(
		"follows the column asked for, descending %s, and leaves those without a value last as they stood",
		(descending, ids) => {
			expect(orderedBy("size", descending)).toEqual(ids);
		},
	);

	it("is the chart's own where the column it was ordered by is gone", () => {
		expect(orderedBy("field:12", true)).toEqual([1, 2, 3, 4, 5]);
	});
});

describe("What a new list starts with", () => {
	it("is ordered by its first column where the chart does not offer its measure", () => {
		expect(startListOf("feature-size-percentiles", ["name", "state"])).toEqual({
			columns: ["name", "state"],
			orderBy: "name",
			descending: true,
			first: 10,
		});
		expect(startListOf("throughput", []).orderBy).toBe("");
	});

	it("has the risk only beside the age", () => {
		const offered = ["name", "state", "cycleTime", "sleRisk"];

		expect(startListOf("throughput", offered).columns).not.toContain("sleRisk");
		expect(
			startListOf("throughput", [...offered, "workItemAge"]).columns,
		).toContain("sleRisk");
	});
});

describe("A list as it is drawn", () => {
	const riskFirst = {
		columns: ["name", "sleRisk"],
		orderBy: "sleRisk",
		descending: true,
		first: 5,
	};

	it("leaves the risk out of a unit without an SLE and is ordered by age instead", () => {
		expect(listAsDrawn(riskFirst, true)).toEqual({
			columns: ["name"],
			orderBy: "workItemAge",
			descending: true,
			first: 5,
		});
		expect(listAsDrawn(riskFirst, false)).toEqual(riskFirst);
	});

	it.each([
		["a deleted field", ["field:99"]],
		["nothing at all", []],
	])("shows the names where its columns leave %s", (_what, ids) => {
		const { columns } = columnsAsDrawn(
			{ ...riskFirst, columns: ids },
			{ getTerm: (key) => key, fields: [] },
		);

		expect(columns.map(({ header }) => header)).toEqual(["Name"]);
	});
});
