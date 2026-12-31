import { describe, expect, it } from "vitest";
import type { ILevel } from "./Level";
import {
	itemWordsOfLevel,
	unitWordsOfEveryLevel,
	unitWordsOfLevel,
} from "./wordsOfLevel";

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular: `${unitSingular} item`,
	itemPlural: `${unitSingular} items`,
});

const CREW = aLevel(1, "Crew", "Crews");
const PROGRAMME = aLevel(2, "Programme", "Programmes");
const STRATEGY = aLevel(3, "Strategy", "Strategies");

const theTermItself = (key: string) => `term:${key}`;

describe("the unit words of every level", () => {
	it("one level only", () => {
		expect(unitWordsOfEveryLevel([CREW])).toEqual({
			plural: "Crews",
			singularOr: "Crew",
			singularAnd: "Crew",
		});
	});

	it("lists all levels from the leaf unit upward", () => {
		expect(unitWordsOfEveryLevel([STRATEGY, CREW, PROGRAMME])).toEqual({
			plural: "Crews, Programmes and Strategies",
			singularOr: "Crew, Programme or Strategy",
			singularAnd: "Crew, Programme and Strategy",
		});
	});

	it("has none while the levels are not read", () => {
		expect(unitWordsOfEveryLevel(undefined)).toBeUndefined();
	});
});

describe("the words of a level that is not read", () => {
	it("are the Terminology's for the two lowest levels and none above them", () => {
		const unread = [1, 2, 3].map((level) => [
			unitWordsOfLevel(undefined, level, theTermItself)?.unitSingular,
			itemWordsOfLevel(undefined, level, theTermItself)?.itemPlural,
		]);

		expect(unread).toEqual([
			["term:team", "term:workItems"],
			["term:portfolio", "term:features"],
			[undefined, undefined],
		]);
	});
});

describe("the words of a level that is read", () => {
	it("are the leaf unit's own, not the Terminology's", () => {
		expect(unitWordsOfLevel([CREW], 1, theTermItself)).toEqual({
			unitSingular: "Crew",
			unitPlural: "Crews",
		});
	});
});
