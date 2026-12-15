import { describe, expect, it } from "vitest";
import {
	type LevelItemWords,
	type OutlookReasonWords,
	outlookReasonLines,
} from "./outlookReasonLines";

const words: OutlookReasonWords = {
	feature: "Bet",
	features: "Bets",
	workItems: "Tasks",
	team: "Crew",
	teams: "Crews",
};

describe("outlookReasonLines", () => {
	it("says how many items have no work items, in the singular and the plural", () => {
		expect(
			outlookReasonLines(
				[{ kind: "ItemHasNoWorkItems", count: 1, names: [] }],
				words,
			),
		).toEqual(["1 Bet has no Tasks."]);
		expect(
			outlookReasonLines(
				[{ kind: "ItemHasNoWorkItems", count: 3, names: [] }],
				words,
			),
		).toEqual(["3 Bets have no Tasks."]);
	});

	it("says how many items have nothing below them, in the singular and the plural", () => {
		expect(
			outlookReasonLines(
				[{ kind: "ItemHasNoChildren", count: 1, names: [] }],
				words,
			),
		).toEqual(["1 Bet has no items below it."]);
		expect(
			outlookReasonLines(
				[{ kind: "ItemHasNoChildren", count: 2, names: [] }],
				words,
			),
		).toEqual(["2 Bets have no items below them."]);
	});

	it("names the Teams without a forecast when the reader may read them, and counts them when not", () => {
		expect(
			outlookReasonLines(
				[{ kind: "TeamHasNoForecast", count: 1, names: ["Atlas"] }],
				words,
			)[0],
		).toMatch(/^No throughput history for Atlas\./);
		expect(
			outlookReasonLines(
				[{ kind: "TeamHasNoForecast", count: 1, names: [] }],
				words,
			),
		).toEqual(["No throughput history for 1 Crew."]);
		expect(
			outlookReasonLines(
				[{ kind: "TeamHasNoForecast", count: 2, names: [] }],
				words,
			),
		).toEqual(["No throughput history for 2 Crews."]);
	});

	it("gives one line per reason, in the order given", () => {
		expect(
			outlookReasonLines(
				[
					{ kind: "ItemHasNoChildren", count: 1, names: [] },
					{ kind: "ItemHasNoWorkItems", count: 1, names: [] },
				],
				words,
			),
		).toHaveLength(2);
	});

	it("names the items of the level the reason is about and the items of the level below them", () => {
		const epics = { itemSingular: "Epic", itemPlural: "Epics" };
		const workItems = { itemSingular: "Work Item", itemPlural: "Work Items" };
		const levelWords = (level: number): LevelItemWords | undefined =>
			({
				2: { ...epics, below: workItems },
				3: { itemSingular: "Change", itemPlural: "Changes", below: epics },
			})[level];

		expect(
			outlookReasonLines(
				[
					{ kind: "ItemHasNoWorkItems", count: 1, names: [], level: 2 },
					{ kind: "ItemHasNoChildren", count: 2, names: [], level: 3 },
					{ kind: "ItemHasNoChildren", count: 1, names: [], level: 2 },
				],
				words,
				levelWords,
			),
		).toEqual([
			"1 Epic has no Work Items.",
			"2 Changes have no Epics.",
			"1 Epic has no Work Items.",
		]);
	});
});
