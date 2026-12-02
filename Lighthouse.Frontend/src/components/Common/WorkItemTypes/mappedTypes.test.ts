import fc from "fast-check";
import { describe, expect, it } from "vitest";
import { keepMappedTypes, partitionBoardTypes } from "./mappedTypes";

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
	it("L7: ticks exactly the board types the level lists, in the level's spelling even when the board spells one in another case, and names every other board type once", () => {
		fc.assert(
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

describe("Changing a unit's connection keeps the types the new connection maps to its level", () => {
	it("keeps every ticked type when the new connection maps them all", () => {
		const outcome = keepMappedTypes(["Story", "Bug"], ["Story", "Bug", "Task"]);

		expect(outcome).toEqual({ kept: ["Story", "Bug"], dropped: [] });
	});

	it("keeps the ticked types the new connection maps and names the others as dropped", () => {
		const outcome = keepMappedTypes(["Story", "Bug"], ["Story"]);

		expect(outcome).toEqual({ kept: ["Story"], dropped: ["Bug"] });
	});

	it("drops every ticked type when the new connection maps none to the level", () => {
		const outcome = keepMappedTypes(["Story", "Bug"], []);

		expect(outcome).toEqual({ kept: [], dropped: ["Story", "Bug"] });
	});
});
