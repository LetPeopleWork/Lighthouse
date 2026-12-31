import { describe, expect, it } from "vitest";
import { freeUpdateSentence, unitsFreeUsersMayUpdate } from "./freeUpdateLimit";

const crews = { unitSingular: "Crew", unitPlural: "Crews" };

describe("what a free license lets refresh", () => {
	it.each([
		{ level: 1, units: 3 },
		{ level: 2, units: 1 },
		{ level: 3, units: 0 },
		{ level: 7, units: 0 },
	])("is $units units on level $level", ({ level, units }) => {
		expect(unitsFreeUsersMayUpdate(level)).toBe(units);
	});

	it.each([
		{ level: 1, sentence: "Free users can only update up to 3 crews" },
		{ level: 2, sentence: "Free users can only update up to 1 crew" },
		{ level: 3, sentence: "Free users cannot update crews" },
	])("is said as $sentence on level $level", ({ level, sentence }) => {
		expect(freeUpdateSentence(level, crews)).toBe(sentence);
	});

	it("is said without a unit word where the level has none", () => {
		expect(freeUpdateSentence(3, undefined)).toBe(
			"Free users cannot update at this level",
		);
	});
});
