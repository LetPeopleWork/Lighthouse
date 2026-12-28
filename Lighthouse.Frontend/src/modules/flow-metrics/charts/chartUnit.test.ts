import { describe, expect, it } from "vitest";
import { chartUnitOf, hasStaleConfigOf, offeredCycleTimes } from "./chartUnit";

describe("The unit a chart is drawn for", () => {
	it("is told apart by level, number and its last update, and carries what the charts show of it", () => {
		const entity = { id: 7, lastUpdated: new Date(5), systemWIPLimit: 4 };

		const unit = chartUnitOf(entity, 3, {
			itemsWord: "Stories",
			hasThroughputFilter: true,
		});

		expect(unit).toEqual({
			level: 3,
			number: 7,
			updatedAt: 5,
			itemsWord: "Stories",
			hasThroughputFilter: true,
			wipLimit: 4,
			sle: null,
		});
	});

	it.each([
		["both", 14, 85, { percentile: 85, value: 14 }, 14],
		["the days only", 14, 0, null, 14],
		["the probability only", 0, 85, null, undefined],
	])(
		"publishes a Service Level Expectation only with days and probability: %s",
		(_has, days, probability, sle, sleRangeInDays) => {
			const unit = chartUnitOf(
				{
					id: 7,
					lastUpdated: new Date(5),
					systemWIPLimit: 0,
					serviceLevelExpectationRange: days,
					serviceLevelExpectationProbability: probability,
				},
				1,
				{ itemsWord: "Stories", hasThroughputFilter: false },
			);

			expect(unit.sle).toEqual(sle);
			expect(unit.sleRangeInDays).toBe(sleRangeInDays);
		},
	);
});

describe("Whether a unit says when an item is stale", () => {
	it.each([
		[{}, false],
		[{ stalenessThresholdDays: 0, blockedStalenessThresholdDays: 0 }, false],
		[{ stalenessThresholdDays: 1 }, true],
		[{ blockedStalenessThresholdDays: 1 }, true],
	])("reads it off the days it sets: %o", (settings, hasStaleConfig) => {
		expect(hasStaleConfigOf(settings)).toBe(hasStaleConfig);
	});
});

describe("The Cycle Times of a unit's own", () => {
	const own = [{ id: 4, name: "To Review" }] as Parameters<
		typeof offeredCycleTimes
	>[0];

	it.each([
		["with a premium licence", own, true, own],
		["without one", own, false, []],
		["when the unit has none", undefined, true, []],
	])(
		"are offered as they should be %s",
		(_when, definitions, isPremium, offered) => {
			expect(offeredCycleTimes(definitions, isPremium)).toEqual(offered);
		},
	);
});
