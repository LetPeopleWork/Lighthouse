import * as fc from "fast-check";
import { describe, expect, it } from "vitest";
import {
	type ListColumn,
	type ListItem,
	listColumnsOf,
} from "../../../../components/Common/WorkItemsDialog/listColumns";
import {
	type MetricsReportDraft,
	newReportOf,
	reportChangeOf,
} from "../wizard/metricsReport/metricsReportDraft";
import { itemListOf, listLineOf, startListOf } from "./itemList";
import { type NamedSection, sectionNameOf } from "./sectionName";

const item = (id: number, value: number | string | null): ListItem =>
	({
		id,
		name: `Item ${id}`,
		additionalFieldValues: [{ definitionId: 12, value: value as string }],
		cycleTime: value,
	}) as unknown as ListItem;

const column: ListColumn = {
	id: "field:12",
	header: "Target",
	valueOf: (one) => one.cycleTime,
	textOf: (one) => String(one.cycleTime ?? ""),
};

const listed = (
	values: readonly (number | string | null)[],
	{ descending = false, first }: { descending?: boolean; first?: number } = {},
	hiddenCount?: number,
) => {
	const list = itemListOf(
		{
			items: values.map((value, index) => item(index + 1, value)),
			hiddenCount,
		},
		{ columns: ["field:12"], orderBy: "field:12", descending, first },
		[column],
	);
	return { ...list, rows: list.rows.map(({ id }) => id) };
};

describe("The rows of a list", () => {
	it.each([
		["numbers, not as text", ["10", null, "9", ""], [3, 1, 2, 4], [1, 3, 2, 4]],
		[
			"a mixed field as natural text",
			["b2", "10", null, "b10"],
			[2, 1, 4, 3],
			[4, 1, 2, 3],
		],
		[
			"dates by their moment, whatever their offset",
			["2026-03-01T23:00:00Z", null, "2026-03-02T00:30:00+02:00"],
			[3, 1, 2],
			[1, 3, 2],
		],
		[
			"items without any value as the chart has them",
			[null, null, null],
			[1, 2, 3],
			[1, 2, 3],
		],
		["ties as the chart has them", [5, 7, 5, 7], [1, 3, 2, 4], [2, 4, 1, 3]],
	])("compare %s, with no value last both ways", (_what, values, up, down) => {
		expect(listed(values).rows).toEqual(up);
		expect(listed(values, { descending: true }).rows).toEqual(down);
	});

	it("stand by the parent's reference with those without a parent last, whatever the cell calls a missing one", () => {
		const items = ["", "OAK-2", "ELM-1"].map((parent, index) => ({
			...item(index + 1, null),
			parentWorkItemReference: parent,
		}));
		const byParent = listColumnsOf(["parent"], {
			getTerm: (key) => key,
			fields: [],
		});
		const parentsOf = (descending: boolean) =>
			itemListOf(
				{ items },
				{ columns: ["parent"], orderBy: "parent", descending },
				byParent,
			).rows.map((row) => row.parentWorkItemReference);

		expect(parentsOf(false)).toEqual(["ELM-1", "OAK-2", ""]);
		expect(parentsOf(true)).toEqual(["OAK-2", "ELM-1", ""]);
	});

	it("are the first N after sorting, and every item without a count", () => {
		expect(listed([1, 3, 2], { descending: true, first: 2 }, 4)).toEqual({
			rows: [2, 3],
			total: 3,
			hidden: 4,
		});
		expect(listed([1, 3, 2], { first: 9 })).toEqual({
			rows: [1, 3, 2],
			total: 3,
			hidden: 0,
		});
		expect(listed([1, 3, 2]).rows).toHaveLength(3);
	});
});

describe("L6, the rows of any list", () => {
	it("are the first N of the chart's items put in order, none lost or invented, a missing value last", async () => {
		const value = fc.option(fc.integer({ min: -5, max: 5 }), { nil: null });

		await fc.assert(
			fc.property(
				fc.array(value, { maxLength: 40 }),
				fc.boolean(),
				fc.option(fc.integer({ min: 1, max: 50 }), { nil: undefined }),
				(values, descending, first) => {
					const whole = listed(values, { descending });
					const cut = listed(values, { descending, first });
					const ids = values.map((_, index) => index + 1);
					const sign = descending ? -1 : 1;
					const inOrder = [...ids].sort((one, other) => {
						const [a, b] = [values[one - 1], values[other - 1]];
						if (a === null || b === null)
							return Number(a === null) - Number(b === null);
						return sign * (a - b);
					});

					expect(whole.rows).toEqual(inOrder);
					expect(cut.rows).toEqual(inOrder.slice(0, first));
					expect(cut.total).toBe(values.length);
				},
			),
		);
	});
});

describe("The line above a list", () => {
	const line = (shown: number, total: number, hidden: number) =>
		listLineOf(
			{
				rows: Array.from({ length: shown }, (_, id) => item(id, 1)),
				total,
				hidden,
			},
			{ header: "SLE risk", descending: true },
			"Work Items",
		);

	it("says how many of how many are shown, in which order, and how many may not be opened", () => {
		expect(line(5, 23, 0)).toMatch(
			/5 of 23 Work Items, highest SLE risk first/,
		);
		expect(line(5, 23, 0)).not.toMatch(/not shown/);
		expect(line(5, 23, 4)).toMatch(/\b4 not shown/);
	});

	it("says that no item matches, and still how many may not be opened", () => {
		expect(line(0, 0, 0)).toMatch(/No Work Items match/);
		expect(line(0, 0, 4)).toMatch(/No Work Items match.*4 not shown/);
	});
});

describe("The columns of a list", () => {
	const columns = listColumnsOf(["name", "state", "field:12", "field:13"], {
		getTerm: (key) => key,
		fields: [{ id: 12, name: "Target Date" }],
	});

	it("leave a deleted field out and head a field with its name", () => {
		expect(columns.map(({ id, header }) => [id, header])).toEqual([
			["name", "Name"],
			["state", "State"],
			["field:12", "Target Date"],
		]);
	});

	it("say the item's value and nothing where it has none", () => {
		const field = columns.find(({ id }) => id === "field:12");

		expect(field?.textOf(item(1, "Blue"))).toBe("Blue");
		expect(field?.valueOf(item(2, null))).toBeNull();
		expect(field?.textOf(item(2, null))).toBe("");
	});
});

describe("A new list", () => {
	const always = [
		"id",
		"name",
		"type",
		"state",
		"tags",
		"assignedTo",
		"field:12",
	];

	it.each([
		["throughput", ["cycleTime"], "cycleTime", true],
		["arrivals", ["workItemAge"], "workItemAge", true],
		["feature-size", ["size"], "size", true],
		// The date an item was blocked: the earliest is the one blocked longest.
		["blocked-over-time", ["blockedSince"], "blockedSince", false],
	])(
		"of %s starts with name, state and the chart's own measure, the 10 largest or longest first",
		(chart, own, orderBy, descending) => {
			expect(startListOf(chart, [...always, ...own])).toEqual({
				columns: ["name", "state", ...own],
				orderBy,
				descending,
				first: 10,
			});
		},
	);

	it("of items in progress adds the SLE risk where it is offered", () => {
		const start = startListOf("work-item-aging", [
			...always,
			"workItemAge",
			"sleRisk",
		]);

		expect(start.columns).toEqual(["name", "state", "workItemAge", "sleRisk"]);
		expect(start).toMatchObject({
			orderBy: "workItemAge",
			descending: true,
			first: 10,
		});
	});
});

describe("Copies of a chart that differ only in their list", () => {
	it("are told apart by it", () => {
		const list = { columns: ["name"], orderBy: "name", descending: false };
		const copies = [
			{ id: "s1", chart: "throughput" },
			{ id: "s2", chart: "throughput", showChart: false, list },
			{ id: "s3", chart: "throughput", showChart: true, list },
		] as NamedSection[];

		expect(
			copies.map((copy) =>
				sectionNameOf(null, "Throughput", copy, copies, {
					getTerm: (key) => key,
					sizedItems: "Features",
					namedCycleTimeName: () => null,
				}),
			),
		).toEqual([
			"Throughput",
			"Throughput (list)",
			"Throughput (chart and list)",
		]);
	});
});

describe("A list that is saved", () => {
	const list = {
		columns: ["name", "field:13"],
		orderBy: "name",
		descending: false,
		first: 5,
	};
	const draft = (section: object, stored?: object) =>
		({
			daysBack: "90",
			name: "Ours",
			sections: [{ id: "s1", chart: "throughput", ...section }],
			stored: stored && {
				daysBack: 90,
				sections: [{ id: "s1", chart: "throughput", ...stored }],
			},
		}) as unknown as MetricsReportDraft;
	const sent = (section: object, stored: object) =>
		reportChangeOf(draft(section, stored)).metrics?.sections?.[0];

	it("goes with a new report, with whether the chart is shown", () => {
		expect(
			newReportOf(draft({ showChart: false, list })).metrics?.sections[0],
		).toEqual({ chart: "throughput", showChart: false, list });
	});

	it("is left out of an edit that does not change it, sent when it changed and sent as null when taken away", () => {
		const stored = { showChart: true, list };

		expect(sent({ ...stored, title: "New" }, stored)).toEqual({
			id: "s1",
			chart: "throughput",
			title: "New",
		});
		expect(sent({ ...stored, list: { ...list, first: 6 } }, stored)).toEqual({
			id: "s1",
			chart: "throughput",
			list: { ...list, first: 6 },
		});
		expect(sent({ showChart: true, list: null }, stored)).toEqual({
			id: "s1",
			chart: "throughput",
			list: null,
		});
	});
});
