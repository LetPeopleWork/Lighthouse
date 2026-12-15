import { describe, expect, it } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { noteWordsOf } from "./levelNoteWords";

const programs: ILevel = {
	level: 3,
	ordinal: 3,
	unitSingular: "Program",
	unitPlural: "Programs",
	itemSingular: "Objective",
	itemPlural: "Objectives",
};

const portfolios: ILevel = {
	level: 2,
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
};

const standIn = { items: "Changes", unit: "Tribe" };

describe("the words a note on an upper unit's page uses", () => {
	it("are the items and the unit of the unit's own level", () => {
		expect(
			noteWordsOf([portfolios, programs], programs.level, standIn),
		).toEqual({
			items: "Objectives",
			unit: "Program",
		});
	});

	it("are the stand-in words while the levels are not read", () => {
		expect(noteWordsOf(undefined, programs.level, standIn)).toEqual(standIn);
	});

	it("are the stand-in words for a page that does not know its level", () => {
		expect(noteWordsOf([portfolios, programs], undefined, standIn)).toEqual(
			standIn,
		);
	});
});
