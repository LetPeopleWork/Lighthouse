import * as fc from "fast-check";
import { describe, expect, it } from "vitest";
import {
	keepMappedTypes,
	offeredFromSentence,
	partitionBoardTypes,
	typeChoices,
	typesOnLevel,
} from "./mappedTypes";

const POOL = [
	"Story",
	"Bug",
	"Task",
	"Sub-task",
	"Epic",
	"Feature",
	"Spike",
	"Change",
] as const;

const SPELLINGS = [
	(name: string) => name,
	(name: string) => name.toLowerCase(),
	(name: string) => name.toUpperCase(),
] as const;

const spelled = (poolIndex: number, spelling: number) =>
	SPELLINGS[spelling](POOL[poolIndex]);

/** A list of up to eight type names from the pool, each type once whatever its case, as a board answers and as a level lists them. */
const aTypeList = fc
	.uniqueArray(
		fc.record({
			type: fc.integer({ min: 0, max: POOL.length - 1 }),
			spelling: fc.integer({ min: 0, max: SPELLINGS.length - 1 }),
		}),
		{ selector: (entry) => entry.type, maxLength: POOL.length },
	)
	.map((entries) =>
		entries.map((entry) => spelled(entry.type, entry.spelling)),
	);

const aBoardAndALevel = fc.record({
	boardTypes: aTypeList,
	levelTypes: aTypeList,
});

/** Always tried first: the board spells a type the level lists in another case. */
const aBoardSpellingAListedTypeInAnotherCase = {
	boardTypes: ["story", "Sub-task"],
	levelTypes: ["Story", "Bug", "Task"],
};

/** The partition worked out the plain way: a board type is ticked in the level's spelling when the level lists it in any case. */
const theExpectedPartition = (
	boardTypes: readonly string[],
	levelTypes: readonly string[],
) => {
	const levelSpelling = new Map(
		levelTypes.map((name) => [name.toLowerCase(), name]),
	);
	return {
		ticked: boardTypes
			.filter((name) => levelSpelling.has(name.toLowerCase()))
			.map((name) => levelSpelling.get(name.toLowerCase()) as string),
		named: boardTypes.filter((name) => !levelSpelling.has(name.toLowerCase())),
	};
};

const sorted = (names: readonly string[]) =>
	[...names].sort((a, b) => a.localeCompare(b));

describe("Load from board ticks the types the level lists and names the others", () => {
	it("L7: ticks exactly the board types the level lists, in the level's spelling even when the board spells one in another case, and names every other board type once", async () => {
		await fc.assert(
			fc.property(aBoardAndALevel, ({ boardTypes, levelTypes }) => {
				const expected = theExpectedPartition(boardTypes, levelTypes);

				const { ticked, named } = partitionBoardTypes(boardTypes, levelTypes);

				expect(
					sorted(ticked),
					`WHAT: board ${JSON.stringify(boardTypes)} on a level listing ${JSON.stringify(levelTypes)} ticked ${JSON.stringify(ticked)}. WHY: a unit may tick only the types its level lists, spelled as the level lists them. HOW: tick each board type the level lists ignoring case, in the level's spelling, and nothing else.`,
				).toEqual(sorted(expected.ticked));
				expect(
					sorted(named),
					`WHAT: board ${JSON.stringify(boardTypes)} on a level listing ${JSON.stringify(levelTypes)} named ${JSON.stringify(named)}. WHY: every board type the level does not list must be named, so none is lost silently. HOW: name each board type the level does not list, once.`,
				).toEqual(sorted(expected.named));
			}),
			{ examples: [[aBoardSpellingAListedTypeInAnotherCase]] },
		);
	});
});

/** The connection change worked out the plain way: a ticked type is kept in the level's spelling when the level lists it in any case. */
const theExpectedChange = (
	tickedTypes: readonly string[],
	levelTypes: readonly string[],
) => {
	const levelSpelling = new Map(
		levelTypes.map((name) => [name.toLowerCase(), name]),
	);
	return {
		kept: tickedTypes
			.filter((name) => levelSpelling.has(name.toLowerCase()))
			.map((name) => levelSpelling.get(name.toLowerCase()) as string),
		dropped: tickedTypes.filter(
			(name) => !levelSpelling.has(name.toLowerCase()),
		),
	};
};

const aTickedListAndALevel = fc.record({
	tickedTypes: aTypeList,
	levelTypes: aTypeList,
});

/** Always tried first: a ticked type the level spells in another case, and a level listing none of the ticked types. */
const aTickedTypeTheLevelSpellsInAnotherCase = {
	tickedTypes: ["Story", "Bug"],
	levelTypes: ["story", "Task"],
};
const aLevelListingNoneOfTheTickedTypes = {
	tickedTypes: ["Story", "Bug"],
	levelTypes: ["Epic"],
};

describe("Changing a unit's connection keeps the ticked types the new connection maps to its level", () => {
	it("L8: keeps exactly the ticked types the level lists, in the level's spelling even when it spells one in another case, and drops every other ticked type once, in its own spelling", async () => {
		await fc.assert(
			fc.property(aTickedListAndALevel, ({ tickedTypes, levelTypes }) => {
				const expected = theExpectedChange(tickedTypes, levelTypes);

				const { kept, dropped } = keepMappedTypes(tickedTypes, levelTypes);

				expect(
					sorted(kept),
					`WHAT: ticked ${JSON.stringify(tickedTypes)} on a level listing ${JSON.stringify(levelTypes)} kept ${JSON.stringify(kept)}. WHY: a connection change keeps the ticked types the new level lists, spelled as it lists them, and loses none over a case difference. HOW: keep each ticked type the level lists ignoring case, in the level's spelling.`,
				).toEqual(sorted(expected.kept));
				expect(
					sorted(dropped),
					`WHAT: ticked ${JSON.stringify(tickedTypes)} on a level listing ${JSON.stringify(levelTypes)} dropped ${JSON.stringify(dropped)}. WHY: every ticked type the new level does not list is unticked and must be named, once. HOW: drop each other ticked type, in its own spelling.`,
				).toEqual(sorted(expected.dropped));
			}),
			{
				examples: [
					[aTickedTypeTheLevelSpellsInAnotherCase],
					[aLevelListingNoneOfTheTickedTypes],
				],
			},
		);
	});
});

describe("A form offers the types its connection maps to the unit's level", () => {
	const story = { name: "Story", onBothLevels: true };
	const bug = { name: "Bug", onBothLevels: false };

	it("ticks a type whatever the case the unit spells it in, and keeps that spelling so unticking finds it", () => {
		expect(typeChoices([story, bug], ["STORY", "Epic"])).toEqual([
			{ type: story, tickedAs: "STORY" },
			{ type: bug, tickedAs: undefined },
		]);
	});

	it("offers nothing on a level the connection maps nothing to", () => {
		const mapping = {
			connectionId: 1,
			usesItemTypes: true,
			version: "v1",
			levels: [{ level: 1, unitCount: 1, types: [story] }],
		};

		expect(typesOnLevel(mapping, 3)).toEqual([]);
	});

	it.each([
		["Squad", "From the Squad level on this connection"],
		[undefined, "From this level on this connection"],
	])("with the level's word %s says: %s", (unitWord, sentence) => {
		expect(offeredFromSentence(unitWord)).toBe(sentence);
	});
});
