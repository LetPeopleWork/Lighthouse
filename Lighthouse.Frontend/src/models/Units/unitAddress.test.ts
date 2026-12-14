import { describe, expect, it } from "vitest";
import {
	addressOfOldLink,
	levelOfAddress,
	levelOfCollection,
	newUnitAddress,
	unitAddress,
	upperLevelOfAddress,
} from "./unitAddress";

describe("unitAddress", () => {
	it.each([
		[1, 7, undefined, undefined, "/levels/1/units/7"],
		[2, 7, "deliveries", undefined, "/levels/2/units/7/deliveries"],
		[1, 7, "reports", 3, "/levels/1/units/7/reports/3"],
		[1, 7, undefined, 3, "/levels/1/units/7"],
	] as const)("builds %i/%i/%s/%s as %s", (level, unit, tab, report, want) => {
		expect(unitAddress(level, unit, tab, report)).toBe(want);
	});

	it("builds the create address, with the unit to copy when there is one", () => {
		expect(newUnitAddress(2)).toBe("/levels/2/units/new");
		expect(newUnitAddress(1, 3)).toBe("/levels/1/units/new?cloneFrom=3");
	});

	it.each([
		[1, "7", "", "/levels/1/units/7"],
		[1, "7/settings", "", "/levels/1/units/7/settings"],
		[2, "7/reports/3", "", "/levels/2/units/7/reports/3"],
		[2, "edit/7", "", "/levels/2/units/7/settings"],
		[1, "edit/7", "", "/levels/1/units/7/settings"],
		[1, "new", "?cloneFrom=3", "/levels/1/units/new?cloneFrom=3"],
		[2, "new", "", "/levels/2/units/new"],
		[1, "", "", "/"],
	] as const)(
		"sends old link of level %i, rest '%s' to %s",
		(level, rest, search, want) => {
			expect(addressOfOldLink(level, rest, search)).toBe(want);
		},
	);

	it("knows the levels an address can name, and the level of a list", () => {
		expect(levelOfAddress("1")).toBe(1);
		expect(levelOfAddress("2")).toBe(2);
		expect(levelOfAddress("3")).toBe(3);
		expect(levelOfAddress("0")).toBeUndefined();
		expect(levelOfAddress("zero")).toBeUndefined();
		expect(levelOfAddress(undefined)).toBeUndefined();
		expect(levelOfCollection("teams")).toBe(1);
		expect(levelOfCollection("portfolios")).toBe(2);
	});

	it.each([
		["1", 1],
		["12", 12],
		["0", undefined],
		[" 3", undefined],
		["3 ", undefined],
		["x", undefined],
		[undefined, undefined],
	])(
		"reads the level %j from an address as %j, and only a plain number names one",
		(address, level) => {
			expect(levelOfAddress(address)).toBe(level);
		},
	);

	it.each([
		["1", undefined],
		["2", 2],
		["5", 5],
		["x", undefined],
		[undefined, undefined],
	])(
		"reads the upper level %j from an address as %j, never the Teams",
		(address, level) => {
			expect(upperLevelOfAddress(address)).toBe(level);
		},
	);
});
