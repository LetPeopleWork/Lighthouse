import { describe, expect, it } from "vitest";
import type { SleRiskColumnDescriptor } from "../../../utils/charts/sleRisk";
import {
	type ListColumnWords,
	type ListItem,
	listColumnsOf,
} from "./listColumns";

const ITEM = {
	id: 1,
	referenceId: "PAY-1",
	name: "Pay by card",
	type: "Feature",
	state: "In Review",
	stateCategory: "Doing",
	workItemAge: 4,
	cycleTime: 9,
	tags: ["checkout", "cards"],
	parentWorkItemReference: "PAY-100",
	estimate: { value: 5, displayValue: "Large" },
	startedDate: "2026-03-02T09:00:00",
	closedDate: "2026-03-08T09:00:00",
	blockedSince: "2026-03-04T09:00:00",
	size: 7,
	forecasts: [
		{ probability: 50, expectedDate: "2026-04-01T00:00:00" },
		{ probability: 95, expectedDate: "2026-05-09T00:00:00" },
		{ probability: 70, expectedDate: "2026-04-20T00:00:00" },
	],
	additionalFieldValues: [
		{ definitionId: 11, value: "Red" },
		{ definitionId: 12, value: "Blue" },
	],
} as unknown as ListItem;

const NOTHING_SET = { id: 2, stateCategory: "ToDo" } as unknown as ListItem;

const momentOf = (day: string) => new Date(day).getTime();

const sleRisk = {
	headerName: "Risk of missing it",
	riskFor: ({ id }) => (id === ITEM.id ? 86 : undefined),
	labelFor: ({ id }) => (id === ITEM.id ? "86%" : "Not enough history"),
} as SleRiskColumnDescriptor;

const columnOf = (id: string, words: Partial<ListColumnWords> = {}) =>
	listColumnsOf([id], {
		getTerm: (key) => `<${key}>`,
		fields: [
			{ id: 11, name: "Colour of the box" },
			{ id: 12, name: "Colour of the lid" },
		],
		...words,
	})[0];

describe("A column of a list", () => {
	it.each([
		["id", "ID", "PAY-1", "PAY-1"],
		["name", "Name", "Pay by card", "Pay by card"],
		["type", "Type", "Feature", "Feature"],
		["state", "State", "In Review", "In Review"],
		["tags", "Tags", "checkout, cards", "checkout, cards"],
		["parent", "Parent", "PAY-100", "PAY-100"],
		["estimate", "Estimate", 5, "Large"],
		["startedDate", "Started", momentOf("2026-03-02T09:00:00"), "2026-03-02"],
		["closedDate", "Closed", momentOf("2026-03-08T09:00:00"), "2026-03-08"],
		["workItemAge", "<workItemAge>", 4, "4"],
		[
			"blockedSince",
			"<blocked> since",
			momentOf("2026-03-04T09:00:00"),
			"2026-03-04",
		],
		["size", "Size", 7, "7"],
		[
			"forecasts",
			"Forecast",
			momentOf("2026-05-09T00:00:00"),
			"2026-05-09 (95%)",
		],
		["field:12", "Colour of the lid", "Blue", "Blue"],
	])(
		"%s is headed %j, orders an item by %j and says %j",
		(id, header, value, text) => {
			const column = columnOf(id);

			expect(column.header).toBe(header);
			expect(column.valueOf(ITEM)).toBe(value);
			expect(column.textOf(ITEM)).toBe(text);
		},
	);

	it.each([
		"tags",
		"estimate",
		"startedDate",
		"closedDate",
		"cycleTime",
		"workItemAge",
		"sleRisk",
		"blockedSince",
		"size",
		"forecasts",
		"field:12",
	])("%s says nothing of an item that has none", (id) => {
		const column = columnOf(id);

		expect(column.textOf(NOTHING_SET)).toBe("");
		expect(column.valueOf(NOTHING_SET)).toBeNull();
	});

	it("says that an item cannot be forecast, whatever dates came with it", () => {
		const column = columnOf("forecasts");
		const heldBack = { ...ITEM, teamsWithoutForecast: ["Payments"] };

		expect(column.textOf(heldBack)).toBe("Cannot forecast");
		expect(column.valueOf(heldBack)).toBeNull();
	});
});

describe("The risk column", () => {
	it("says the risk of each item under the name the risk goes by", () => {
		const column = columnOf("sleRisk", { sleRisk });

		expect(column.header).toBe("Risk of missing it");
		expect([ITEM, NOTHING_SET].map(column.valueOf)).toEqual([86, null]);
		expect([ITEM, NOTHING_SET].map(column.textOf)).toEqual([
			"86%",
			"Not enough history",
		]);
	});

	it("is headed by the word for the target where no risk was worked out", () => {
		expect(columnOf("sleRisk").header).toBe("<sle> Risk");
	});
});
