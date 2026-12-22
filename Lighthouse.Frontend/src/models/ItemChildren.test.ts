import { describe, expect, it } from "vitest";
import { ItemChildrenSchema } from "./ItemChildren";

const child = (overrides: Record<string, unknown> = {}) => ({
	id: 1,
	name: "Pay by invoice",
	referenceId: "ST-1",
	type: "Story",
	state: "In Progress",
	stateCategory: "Doing",
	url: null,
	startedDate: null,
	closedDate: null,
	cycleTime: 0,
	workItemAge: 3,
	parentWorkItemReference: "EP-1",
	isBlocked: false,
	blockedSince: null,
	...overrides,
});

const read = (...items: ReturnType<typeof child>[]) =>
	ItemChildrenSchema.parse({ items, hiddenCount: 0 }).items;

describe("the children of an item as they arrive", () => {
	it("keeps the day a child has been blocked since, and has none for a child that is not blocked", () => {
		const children = read(
			child({ isBlocked: true, blockedSince: "2026-10-01T12:00:00Z" }),
			child(),
		);

		expect(children.map((each) => each.blockedSince)).toEqual([
			"2026-10-01T12:00:00Z",
			undefined,
		]);
	});

	it("reads a child whatever its state counts as", () => {
		const categories = ["Unknown", "ToDo", "Doing", "Done"];

		const children = read(
			...categories.map((stateCategory) => child({ stateCategory })),
		);

		expect(children.map((each) => each.stateCategory)).toEqual(categories);
	});
});
