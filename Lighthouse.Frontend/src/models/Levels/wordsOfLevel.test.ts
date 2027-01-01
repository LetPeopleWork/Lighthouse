import { describe, expect, it } from "vitest";
import type { ILevel } from "./Level";
import {
	countedUnitsPerLevel,
	itemNounOfLevel,
	itemWordsOfLevel,
	unitNounOfEveryLevel,
	unitNounOfLevel,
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
			possessiveOr: "Crew's",
			lowerCase: { plurals: ["crews"], and: "crews", or: "crews" },
		});
	});

	it("lists all levels from the leaf unit upward", () => {
		expect(unitWordsOfEveryLevel([STRATEGY, CREW, PROGRAMME])).toEqual({
			plural: "Crews, Programmes and Strategies",
			singularOr: "Crew, Programme or Strategy",
			singularAnd: "Crew, Programme and Strategy",
			possessiveOr: "Crew's, Programme's or Strategy's",
			lowerCase: {
				plurals: ["crews", "programmes", "strategies"],
				and: "crews, programmes and strategies",
				or: "crews, programmes or strategies",
			},
		});
	});

	it("has none while the levels are not read", () => {
		expect(unitWordsOfEveryLevel(undefined)).toBeUndefined();
	});

	it("says Unit where a text cannot leave the noun out and the levels are not read", () => {
		expect(unitNounOfEveryLevel(undefined)).toMatchObject({
			plural: "Units",
			singularOr: "Unit",
			possessiveOr: "Unit's",
		});
		expect(unitNounOfEveryLevel([CREW]).plural).toBe("Crews");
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

describe("the noun for a text that cannot leave it out", () => {
	const nounsOf = (levels: ILevel[] | undefined, level: number) => [
		unitNounOfLevel(levels, level, theTermItself),
		itemNounOfLevel(levels, level, theTermItself),
	];

	it("is the neutral one for a higher level that is not read", () => {
		expect(nounsOf(undefined, 3)).toMatchObject([
			{ unitSingular: "Unit", unitPlural: "Units" },
			{ itemSingular: "item", itemPlural: "items" },
		]);
	});

	it("is the level's own once the higher level is read", () => {
		expect(nounsOf([CREW, PROGRAMME, STRATEGY], 3)).toMatchObject([
			{ unitSingular: "Strategy", unitPlural: "Strategies" },
			{ itemSingular: "Strategy item", itemPlural: "Strategy items" },
		]);
	});

	it("is the Terminology's for a low level that is not read", () => {
		expect(nounsOf(undefined, 2)).toMatchObject([
			{ unitSingular: "term:portfolio", unitPlural: "term:portfolios" },
			{ itemSingular: "term:feature", itemPlural: "term:features" },
		]);
	});
});

describe("the units counted level by level", () => {
	it.each([
		{
			because: "a counted level is not among the levels read",
			levels: [CREW, PROGRAMME],
			countedLevels: [1, 3],
		},
		{
			because: "the levels are not read, even on the leaf units alone",
			levels: undefined,
			countedLevels: [1],
		},
	])("are not named when $because", ({ levels, countedLevels }) => {
		const perLevel = countedLevels.map((level) => ({ level, unitCount: 3 }));

		expect(
			countedUnitsPerLevel(levels, perLevel, theTermItself),
		).toBeUndefined();
	});
});
