import { describe, expect, it } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { levelsSentence } from "./levelsSentence";

const squads: ILevel = {
	level: "Team",
	ordinal: 1,
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Task",
	itemPlural: "Tasks",
};

const initiatives: ILevel = {
	level: "Portfolio",
	ordinal: 2,
	unitSingular: "Initiative",
	unitPlural: "Initiatives",
	itemSingular: "Deliverable",
	itemPlural: "Deliverables",
};

const portfolios: ILevel = {
	level: "Portfolio",
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
};

describe("The sentence that names the levels", () => {
	it("names both levels in their configured plurals", () => {
		expect(levelsSentence([squads, initiatives])).toBe(
			"Squads work on Tasks, which roll up into Deliverables of Initiatives.",
		);
	});

	it("reads the same when the upper level arrives first", () => {
		expect(levelsSentence([portfolios, squads])).toBe(
			"Squads work on Tasks, which roll up into Features of Portfolios.",
		);
	});

	it("names only the level where the work is done when there is one level", () => {
		expect(levelsSentence([squads])).toBe("Squads work on Tasks.");
	});
});
