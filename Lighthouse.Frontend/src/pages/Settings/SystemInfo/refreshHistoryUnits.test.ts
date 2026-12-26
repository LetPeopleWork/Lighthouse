import { describe, expect, it } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";
import { refreshHistoryUnits, rowsOf } from "./refreshHistoryUnits";

const aLevel = (level: number, ordinal: number): ILevel => ({
	level,
	ordinal,
	unitSingular: "",
	unitPlural: "",
	itemSingular: "",
	itemPlural: "",
});

// The level numbered 5 sits below the level numbered 3.
const theLevels = [aLevel(1, 1), aLevel(3, 3), aLevel(5, 2)];

const words: Record<number, string> = {
	1: "Squad",
	3: "Area",
	5: "Tribe",
	9: "Unit",
};

const wordOf = (level: number) => words[level];

const aRow = (
	type: RefreshLog["type"],
	level: number,
	entityId: number,
	entityName: string,
): RefreshLog => ({
	id: 1,
	type,
	level,
	entityId,
	entityName,
	itemCount: 0,
	durationMs: 0,
	executedAt: "2026-10-16T09:00:00Z",
	success: true,
	cancelled: false,
});

const labelsOf = (rows: RefreshLog[], levels?: ILevel[]) =>
	refreshHistoryUnits(rows, levels, wordOf).map((unit) => unit.label);

describe("the units a refresh history shows", () => {
	it("run from the lowest place up, whatever number the level has, and by name within a level", () => {
		expect(
			labelsOf(
				[
					aRow("Portfolio", 3, 1, "Alpha"),
					aRow("Portfolio", 5, 2, "Zulu"),
					aRow("Team", 1, 1, "otter"),
					aRow("Team", 1, 2, "Ärger"),
				],
				theLevels,
			),
		).toEqual(["Squad: Ärger", "Squad: otter", "Tribe: Zulu", "Area: Alpha"]);
	});

	it("place a unit whose level the list of levels lacks by the number of its level", () => {
		expect(
			labelsOf(
				[
					aRow("Portfolio", 9, 1, "Alpha"),
					aRow("Portfolio", 3, 2, "Bravo"),
					aRow("Team", 1, 1, "Charlie"),
				],
				theLevels,
			),
		).toEqual(["Squad: Charlie", "Area: Bravo", "Unit: Alpha"]);
	});

	it("are ordered by the number of their level while the levels cannot be read", () => {
		expect(
			labelsOf([
				aRow("Portfolio", 5, 2, "Alpha"),
				aRow("Portfolio", 3, 1, "Bravo"),
			]),
		).toEqual(["Area: Bravo", "Tribe: Alpha"]);
	});

	it("keep two units of one name on different levels apart, each with its own word", () => {
		expect(
			labelsOf(
				[
					aRow("Portfolio", 3, 4, "Banking"),
					aRow("Portfolio", 5, 6, "Banking"),
				],
				theLevels,
			),
		).toEqual(["Tribe: Banking", "Area: Banking"]);
	});

	it("name a renamed unit once, by the name of its newest refresh, which the history lists first", () => {
		expect(
			labelsOf(
				[aRow("Team", 1, 7, "Falcon"), aRow("Team", 1, 7, "Old Falcon")],
				theLevels,
			),
		).toEqual(["Squad: Falcon"]);
	});

	it("keep a leaf unit and an upper unit with one number as two entries, each with its own rows", () => {
		const rows = [
			aRow("Team", 1, 7, "Falcon"),
			aRow("Portfolio", 3, 7, "Banking"),
			aRow("Team", 1, 7, "Falcon"),
		];

		const units = refreshHistoryUnits(rows, theLevels, wordOf);

		expect(units).toEqual([
			{
				key: "Team:7",
				label: "Squad: Falcon",
				level: 1,
			},
			{
				key: "Portfolio:7",
				label: "Area: Banking",
				level: 3,
			},
		]);
		expect(units.map((unit) => rowsOf(rows, unit).length)).toEqual([2, 1]);
	});

	it("list the forecasts last and by name, whatever level their units are on", () => {
		expect(
			labelsOf(
				[
					aRow("Forecast", 5, 2, "Zulu"),
					aRow("Forecast", 3, 1, "Alpha"),
					aRow("Portfolio", 3, 1, "Alpha"),
				],
				theLevels,
			),
		).toEqual(["Area: Alpha", "Forecast: Alpha", "Forecast: Zulu"]);
	});
});
