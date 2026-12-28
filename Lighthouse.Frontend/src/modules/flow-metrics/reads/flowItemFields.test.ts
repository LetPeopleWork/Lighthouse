import { describe, expect, it } from "vitest";
import { WhenForecast } from "../../../models/Forecasts/WhenForecast";
import {
	closedItemOf,
	featureRowOf,
	itemInProgressOf,
	itemOf,
	outlookReasonKinds,
} from "./flowItemFields";

type Answer = Parameters<typeof itemInProgressOf>[0];

const bare = {
	id: 1,
	referenceId: "ZEN-1",
	stateCategory: "TODO",
	parentReferenceId: "",
	isFeature: false,
	startedDate: null,
	closedDate: null,
	currentStateEnteredAt: null,
	blockedSince: null,
	staleness: { isStale: false, reasons: [] },
	forecasts: null,
} as unknown as Answer;

const rich = {
	...bare,
	stateCategory: "DOING",
	isFeature: true,
	size: null,
	owningUnitName: null,
	blockedSince: "2026-01-02",
	staleness: {
		isStale: true,
		reasons: [
			{ kind: "TIME_IN_STATE", days: 3, stateName: "Review" },
			{ kind: "BLOCKED_DURATION", days: 4, stateName: null },
			{ kind: "TIME_IN_STATE_WHILE_BLOCKED", days: 5, stateName: "Doing" },
		],
	},
	forecasts: {
		dates: [
			{
				percentile: 85,
				expectedDate: "2026-02-03T00:00:00.000Z",
				beyondHorizon: false,
				horizonYears: 2,
				filterApplied: true,
				excludedSummary: "Bugs",
			},
			{
				percentile: 95,
				expectedDate: "2026-03-04T00:00:00.000Z",
				beyondHorizon: true,
				horizonYears: 2,
				filterApplied: false,
				excludedSummary: null,
			},
		],
		unitsWithoutForecast: ["Zenith"],
		outlookReasons: [
			{
				kind: "UNIT_HAS_NO_FORECAST",
				count: 2,
				names: ["Zenith"],
				level: null,
			},
			{ kind: "ITEM_HAS_NO_WORK_ITEMS", count: 1, names: [], level: 2 },
			{ kind: "ITEM_HAS_NO_CHILDREN", count: 1, names: [], level: 3 },
		],
	},
} as unknown as Answer;

describe("A row that is a Feature", () => {
	it("names the unit that owns it", () => {
		const row = featureRowOf({ ...rich, owningUnitName: "Zenith" } as Answer);

		expect(row.owningTeam).toBe("Zenith");
	});
});

describe("An item in progress as the schema answers it", () => {
	it("carries why it is stale, since when it is blocked and when it is expected", () => {
		const item = itemInProgressOf(rich);

		expect(item).toMatchObject({
			stateCategory: "Doing",
			blockedSince: "2026-01-02",
			isStale: true,
			size: 0,
			owningTeam: "",
			teamsWithoutForecast: ["Zenith"],
		});
		expect(item.staleReasons).toStrictEqual([
			{ kind: "TimeInState", days: 3, stateName: "Review" },
			{ kind: "BlockedDuration", days: 4, stateName: undefined },
			{ kind: "TimeInStateWhileBlocked", days: 5, stateName: "Doing" },
		]);
		expect(item).toHaveProperty("outlookReasons", [
			{
				kind: "TeamHasNoForecast",
				count: 2,
				names: ["Zenith"],
				level: null,
			},
			{ kind: "ItemHasNoWorkItems", count: 1, names: [], level: 2 },
			{ kind: "ItemHasNoChildren", count: 1, names: [], level: 3 },
		]);
		const [filtered, beyond] = (item as { forecasts?: WhenForecast[] })
			.forecasts as WhenForecast[];
		expect(filtered).toBeInstanceOf(WhenForecast);
		expect(filtered).toMatchObject({
			probability: 85,
			expectedDate: new Date("2026-02-03T00:00:00.000Z"),
			beyondHorizon: false,
			horizonYears: 2,
			filterApplied: true,
			excludedSummary: "Bugs",
		});
		expect(beyond).toMatchObject({ probability: 95, beyondHorizon: true });
		expect(beyond.excludedSummary).toBeUndefined();
	});

	it("has nothing about blocking, staleness or forecasts that the answer does not say", () => {
		const item = itemInProgressOf(bare);

		expect(item).toMatchObject({
			stateCategory: "ToDo",
			isStale: false,
			staleReasons: [],
		});
		expect(item.blockedSince).toBeUndefined();
		expect(item).not.toHaveProperty("forecasts");
		expect(item).not.toHaveProperty("owningTeam");
	});

	it("keeps an empty forecast apart from none", () => {
		const item = itemInProgressOf({
			...bare,
			forecasts: {
				dates: [],
				unitsWithoutForecast: [],
				outlookReasons: [],
			},
		});

		expect(item).toMatchObject({
			forecasts: [],
			teamsWithoutForecast: [],
			outlookReasons: [],
		});
	});

	it.each([
		["UNKNOWN", "Unknown"],
		["TODO", "ToDo"],
		["DOING", "Doing"],
		["DONE", "Done"],
	])("reads the state category %s as %s", (answered, shown) => {
		expect(
			itemOf({ ...bare, stateCategory: answered as Answer["stateCategory"] })
				.stateCategory,
		).toBe(shown);
	});

	it("gives each kind of reason without a forecast the word its text is chosen by", () => {
		expect(outlookReasonKinds).toStrictEqual({
			UNIT_HAS_NO_FORECAST: "TeamHasNoForecast",
			ITEM_HAS_NO_WORK_ITEMS: "ItemHasNoWorkItems",
			ITEM_HAS_NO_CHILDREN: "ItemHasNoChildren",
		});
	});
});

describe("The dates of an item", () => {
	it("are real dates, and stay empty where the item has none", () => {
		const dated = itemOf({
			...bare,
			startedDate: "2026-01-02T00:00:00.000Z",
			closedDate: "2026-01-09T14:30:00.000Z",
			currentStateEnteredAt: "2026-01-05T08:30:00.000Z",
		});

		expect(dated).toMatchObject({
			startedDate: new Date("2026-01-02T00:00:00.000Z"),
			closedDate: new Date("2026-01-09T14:30:00.000Z"),
			currentStateEnteredAt: new Date("2026-01-05T08:30:00.000Z"),
		});
		expect(itemOf(bare)).toMatchObject({
			startedDate: null,
			closedDate: null,
			currentStateEnteredAt: null,
		});
	});
});

describe("A closed item", () => {
	const closed = (forecasts: unknown) =>
		closedItemOf({
			...rich,
			forecasts,
			namedCycleTimes: [
				{ definitionId: 4, days: 6, endDate: "2026-01-09T14:30:00.000Z" },
			],
		} as unknown as Parameters<typeof closedItemOf>[0]);

	it("carries its named Cycle Times with the moment each one ended, and its forecasts", () => {
		expect(closed(rich.forecasts)).toMatchObject({
			id: 1,
			namedCycleTimes: [
				{
					definitionId: 4,
					days: 6,
					endDate: new Date("2026-01-09T14:30:00.000Z"),
				},
			],
			forecasts: [{ probability: 85 }, { probability: 95 }],
		});
	});

	it("has no forecasts when the server sends none", () => {
		expect(closed(null)).not.toHaveProperty("forecasts");
	});
});
