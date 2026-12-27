import { describe, expect, it } from "vitest";
import type { ItemsPerDayFieldsFragment } from "../../../generated/graphql";
import { extractWorkItems } from "../../../pages/Common/MetricsView/workItemLookup";
import sample from "../samples/throughput-and-arrivals-answers.json";
import { itemsPerDayOf } from "./itemsPerDay";

type AnsweredItem = ItemsPerDayFieldsFragment["items"][number];

const leaf = sample.leafUnit.throughput as ItemsPerDayFieldsFragment;
const upper = sample.upperUnit.throughput as ItemsPerDayFieldsFragment;

const itemAnsweredAs = (changed: Partial<AnsweredItem>) => {
	const answered = { ...leaf.items[0], ...changed };
	const chart = itemsPerDayOf({
		total: 1,
		days: [{ itemIds: [answered.id] }],
		items: [answered],
		blackoutDays: [],
	});
	return chart.workItemsPerUnitOfTime[0][0];
};

describe("The items of each day", () => {
	it("gives every day of the range its items, an item on two days on both", () => {
		const chart = itemsPerDayOf({
			...leaf,
			total: 3,
			days: [
				{ itemIds: [10071, 10072] },
				{ itemIds: [] },
				{ itemIds: [10071] },
			],
			blackoutDays: [1],
		});

		expect(chart.valuesPerDay()).toEqual([2, 0, 1]);
		expect(chart.workItemsPerUnitOfTime[2][0].name).toBe("Pay by card");
		expect(chart).toMatchObject({
			history: 3,
			total: 3,
			blackoutDayIndices: [1],
		});
		expect(extractWorkItems(chart.workItemsPerUnitOfTime)).toHaveLength(2);
	});

	it("carries what a list shows of an item", () => {
		expect(itemAnsweredAs({})).toMatchObject({
			id: 10071,
			referenceId: "PAY-10071",
			parentWorkItemReference: "PAY-1",
			stateCategory: "Done",
			closedDate: new Date("2026-09-23T09:00:00.000Z"),
			closedDay: "2026-09-23",
			cycleTime: 6,
			estimate: { value: 5, displayValue: "5", unit: "Points" },
		});
	});

	it.each([
		["UNKNOWN", "Unknown"],
		["TODO", "ToDo"],
		["DOING", "Doing"],
	] as const)("reads the state category %s as %s", (stateCategory, read) => {
		expect(itemAnsweredAs({ stateCategory }).stateCategory).toBe(read);
	});

	it("leaves the date of an item that is not closed empty rather than at the start of time", () => {
		expect(itemAnsweredAs({ closedDate: null }).closedDate).toBeNull();
	});

	it("names size and owner on a Feature only, because a list tells the two apart by the owner", () => {
		const feature = itemsPerDayOf(upper).workItemsPerUnitOfTime[2][0];
		const workItem = itemsPerDayOf(leaf).workItemsPerUnitOfTime[2][0];

		expect(feature).toMatchObject({ size: 5, owningTeam: "Payments" });
		expect(workItem).not.toHaveProperty("size");
		expect(workItem).not.toHaveProperty("owningTeam");
	});

	it("still takes a Feature nobody owns for a Feature", () => {
		expect(
			itemAnsweredAs({ isFeature: true, size: null, owningUnitName: null }),
		).toMatchObject({ size: 0, owningTeam: "" });
	});
});
