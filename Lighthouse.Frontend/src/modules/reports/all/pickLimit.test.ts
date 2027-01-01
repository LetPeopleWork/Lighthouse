import { describe, expect, it } from "vitest";
import { unitWordsOfEveryLevel } from "../../../models/Levels/wordsOfLevel";
import {
	exportBlockedBecause,
	removeBlockedBecause,
	TOO_MANY_PICKED,
} from "./pickLimit";

const aLevel = (level: number, unitSingular: string) => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural: `${unitSingular}s`,
	itemSingular: "Goal",
	itemPlural: "Goals",
});
const everyUnit = unitWordsOfEveryLevel([
	aLevel(1, "Crew"),
	aLevel(2, "Programme"),
]);
const removeWith = (picked: number, permissionsFailed = false, notAdmin = 0) =>
	removeBlockedBecause(picked, permissionsFailed, notAdmin, everyUnit);

describe("The most reports that may be picked", () => {
	it("is stated as picking at most 50 reports", () => {
		expect(TOO_MANY_PICKED).toBe("Pick at most 50 reports.");
	});

	describe("Remove", () => {
		it.each([1, 50])("gives no reason to hold back at %i picked", (picked) => {
			expect(removeWith(picked)).toBe("");
		});

		it.each([51, 101])("is held back above 50, at %i picked", (picked) => {
			expect(removeWith(picked)).toBe(TOO_MANY_PICKED);
		});

		it("names too many picked before permissions that never arrived or owners she cannot change", () => {
			expect(removeWith(51, true, 3)).toBe(TOO_MANY_PICKED);
		});

		it("names permissions that never arrived before owners she cannot change", () => {
			expect(removeWith(4, true, 2)).toBe(
				"Your permissions couldn't be loaded. Reload the page to try again.",
			);
		});

		it("says one of the picked reports is on an owner she is not Admin of", () => {
			expect(removeWith(4, false, 1)).toBe(
				"1 of the 4 selected reports is on a Crew or Programme you are not Admin of.",
			);
		});

		it("says several picked reports are on owners she is not Admin of", () => {
			expect(removeWith(3, false, 2)).toBe(
				"2 of the 3 selected reports are on a Crew or Programme you are not Admin of.",
			);
		});
	});

	describe("Export PDF", () => {
		const reports = (count: number, templateKey = "then-and-now") =>
			Array.from({ length: count }, (_, index) => ({
				name: `Report ${index + 1}`,
				templateKey,
			}));

		it("asks for at least one report when none is picked", () => {
			expect(exportBlockedBecause([])).toBe("Select at least one report.");
		});

		it("names the one picked report no PDF can be made of", () => {
			expect(
				exportBlockedBecause([
					...reports(2),
					...reports(1, "a-type-from-a-later-version"),
				]),
			).toBe(`"Report 1" can't be exported as a PDF. Unselect it.`);
		});

		it("counts several picked reports no PDF can be made of", () => {
			expect(
				exportBlockedBecause([
					...reports(3),
					...reports(2, "a-type-from-a-later-version"),
				]),
			).toBe(
				"2 of the 5 selected reports can't be exported as a PDF. Unselect them.",
			);
		});

		it("names too many picked before reports no PDF can be made of", () => {
			expect(
				exportBlockedBecause(reports(51, "a-type-from-a-later-version")),
			).toBe(TOO_MANY_PICKED);
		});

		it("gives no reason to hold back when reports of both types are picked", () => {
			expect(
				exportBlockedBecause([...reports(1), ...reports(1, "metrics")]),
			).toBe("");
		});

		it.each([1, 50])("gives no reason to hold back at %i picked", (picked) => {
			expect(exportBlockedBecause(reports(picked))).toBe("");
		});

		it.each([51, 101])("is held back above 50, at %i picked", (picked) => {
			expect(exportBlockedBecause(reports(picked))).toBe(TOO_MANY_PICKED);
		});
	});
});
