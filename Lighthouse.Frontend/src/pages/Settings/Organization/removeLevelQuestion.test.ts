import { describe, expect, it } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { removeLevelQuestion } from "./removeLevelQuestion";

const levelOf = (
	level: number,
	ordinal: number,
	unitSingular: string,
	unitPlural: string,
): ILevel => ({
	level,
	ordinal,
	unitSingular,
	unitPlural,
	itemSingular: "Item",
	itemPlural: "Items",
});

const squads = levelOf(1, 1, "Squad", "Squads");
const tribes = levelOf(2, 2, "Tribe", "Tribes");
const programs = levelOf(7, 3, "Program", "Programs");

describe("the question before a level is removed", () => {
	it("says only the leaf units are left when the level right above them goes", () => {
		expect(removeLevelQuestion(tribes, [programs, squads, tribes])).toBe(
			"Remove the Tribe level? Lighthouse then shows Squads only.",
		);
	});

	it("says the levels below stay when a higher level goes", () => {
		expect(removeLevelQuestion(programs, [squads, tribes, programs])).toBe(
			"Remove the Program level? The Tribe level and the levels below it stay.",
		);
	});
});
