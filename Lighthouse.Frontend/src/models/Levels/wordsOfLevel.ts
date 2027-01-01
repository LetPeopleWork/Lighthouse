import { TEAM_LEVEL } from "../Mapping/UnitLevel";
import { TERMINOLOGY_KEYS } from "../TerminologyKeys";
import type { ItemWords } from "./ItemWords";
import { joinedWithOr, listedWithAnd } from "./joinedWords";
import {
	type ILevel,
	inOrdinalOrder,
	PLACE_RIGHT_ABOVE_THE_LEAF_UNITS,
} from "./Level";
import type { LevelWords } from "./LevelWords";

type TermReader = (key: string) => string;

/**
 * The two lowest levels are the only ones the Terminology has words for. Their ids are their places, because only
 * the top level can be removed and a new one gets the highest id plus one.
 */
const RIGHT_ABOVE_LEVEL = PLACE_RIGHT_ABOVE_THE_LEAF_UNITS;

const ownLevel = (
	levels: readonly ILevel[] | undefined,
	level: number,
): ILevel | undefined => levels?.find((each) => each.level === level);

/** The leaf unit always has a word: its own, or the Terminology's while the levels are not read. */
export const leafUnitWords = (
	levels: readonly ILevel[] | undefined,
	getTerm: TermReader,
): LevelWords => {
	const own = ownLevel(levels, TEAM_LEVEL);
	return own === undefined
		? {
				unitSingular: getTerm(TERMINOLOGY_KEYS.TEAM),
				unitPlural: getTerm(TERMINOLOGY_KEYS.TEAMS),
			}
		: { unitSingular: own.unitSingular, unitPlural: own.unitPlural };
};

/** The words of the units right above the leaf units, as the Terminology has them. */
export const rightAboveUnitWords = (getTerm: TermReader): LevelWords => ({
	unitSingular: getTerm(TERMINOLOGY_KEYS.PORTFOLIO),
	unitPlural: getTerm(TERMINOLOGY_KEYS.PORTFOLIOS),
});

/** For a text that cannot do without a noun while the words of its level are not there. */
const UNNAMED_UNIT_WORDS: LevelWords = {
	unitSingular: "Unit",
	unitPlural: "Units",
};

const UNNAMED_ITEM_WORDS: ItemWords = {
	itemSingular: "item",
	itemPlural: "items",
	childItemPlural: "items",
	hasDefaultSize: false,
	sizedBy: null,
};

/** The words of a level's units, or none for a higher level that is not read. */
export const unitWordsOfLevel = (
	levels: readonly ILevel[] | undefined,
	level: number,
	getTerm: TermReader,
): LevelWords | undefined => {
	if (level === TEAM_LEVEL) {
		return leafUnitWords(levels, getTerm);
	}
	const own = ownLevel(levels, level);
	if (own !== undefined) {
		return { unitSingular: own.unitSingular, unitPlural: own.unitPlural };
	}
	return level === RIGHT_ABOVE_LEVEL ? rightAboveUnitWords(getTerm) : undefined;
};

const levelBelow = (
	levels: readonly ILevel[],
	own: ILevel,
): ILevel | undefined =>
	inOrdinalOrder(levels).findLast((each) => each.ordinal < own.ordinal);

const wordsAsRead = (
	levels: readonly ILevel[],
	own: ILevel,
	getTerm: TermReader,
): ItemWords => {
	const below = levelBelow(levels, own);
	const hasDefaultSize = own.ordinal === PLACE_RIGHT_ABOVE_THE_LEAF_UNITS;
	return {
		itemSingular: own.itemSingular,
		itemPlural: own.itemPlural,
		childItemPlural: below?.itemPlural ?? getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
		hasDefaultSize,
		sizedBy:
			below === undefined || hasDefaultSize
				? null
				: { singular: below.itemSingular, plural: below.itemPlural },
	};
};

// A level whose place is not known makes no claim about a setting it may not have.
const wordsOfTheTerms = (
	itemSingular: string,
	itemPlural: string,
	getTerm: TermReader,
): ItemWords => ({
	itemSingular,
	itemPlural,
	childItemPlural: getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
	hasDefaultSize: false,
	sizedBy: null,
});

/** The leaf unit's items always have a word. */
export const leafItemWords = (
	levels: readonly ILevel[] | undefined,
	getTerm: TermReader,
): ItemWords => {
	const own = ownLevel(levels, TEAM_LEVEL);
	return levels === undefined || own === undefined
		? wordsOfTheTerms(
				getTerm(TERMINOLOGY_KEYS.WORK_ITEM),
				getTerm(TERMINOLOGY_KEYS.WORK_ITEMS),
				getTerm,
			)
		: wordsAsRead(levels, own, getTerm);
};

/** The words of the items right above the leaf units, as the Terminology has them. */
export const featureItemWords = (getTerm: TermReader): ItemWords =>
	wordsOfTheTerms(
		getTerm(TERMINOLOGY_KEYS.FEATURE),
		getTerm(TERMINOLOGY_KEYS.FEATURES),
		getTerm,
	);

/** The words of a level's items, or none for a higher level that is not read. */
export const itemWordsOfLevel = (
	levels: readonly ILevel[] | undefined,
	level: number,
	getTerm: TermReader,
): ItemWords | undefined => {
	if (level === TEAM_LEVEL) {
		return leafItemWords(levels, getTerm);
	}
	const own = ownLevel(levels, level);
	if (levels !== undefined && own !== undefined) {
		return wordsAsRead(levels, own, getTerm);
	}
	return level === RIGHT_ABOVE_LEVEL ? featureItemWords(getTerm) : undefined;
};

/** The words of a level's units for a text that cannot leave the noun out. */
export const unitNounOfLevel = (
	levels: readonly ILevel[] | undefined,
	level: number,
	getTerm: TermReader,
): LevelWords => unitWordsOfLevel(levels, level, getTerm) ?? UNNAMED_UNIT_WORDS;

/** The words of a level's items for a text that cannot leave the noun out. */
export const itemNounOfLevel = (
	levels: readonly ILevel[] | undefined,
	level: number,
	getTerm: TermReader,
): ItemWords => itemWordsOfLevel(levels, level, getTerm) ?? UNNAMED_ITEM_WORDS;

/** Units counted level by level, in words. */
export interface CountedUnits {
	/** "3 A, 2 B and 1 C". */
	readonly counts: string;
	/** "A, B and C", the singular of each counted level. */
	readonly singulars: string;
}

/**
 * Levels without units are left out. None while the levels are not read, or when a counted level is not among them,
 * because a list that names only some of the units would mislead.
 */
export const countedUnitsPerLevel = (
	levels: readonly ILevel[] | undefined,
	perLevel: readonly { level: number; unitCount: number }[],
	getTerm: TermReader,
): CountedUnits | undefined => {
	if (levels === undefined) {
		return undefined;
	}
	const counted = perLevel.flatMap(({ level, unitCount }) =>
		unitCount > 0
			? [{ unitCount, words: unitWordsOfLevel(levels, level, getTerm) }]
			: [],
	);
	const named = counted.flatMap(({ unitCount, words }) =>
		words === undefined ? [] : [{ unitCount, words }],
	);
	if (named.length < counted.length) {
		return undefined;
	}
	return {
		counts: listedWithAnd(
			named.map(
				({ unitCount, words }) =>
					`${unitCount} ${unitCount === 1 ? words.unitSingular : words.unitPlural}`,
			),
		),
		singulars: listedWithAnd(named.map(({ words }) => words.unitSingular)),
	};
};

/** The unit words of all levels at once, the leaf unit first. */
export interface UnitWordsOfEveryLevel {
	readonly plural: string;
	readonly singularOr: string;
	readonly singularAnd: string;
	/** "A's, B's or C's". */
	readonly possessiveOr: string;
	/** The plurals as they stand in the middle of a sentence. */
	readonly lowerCase: {
		readonly plurals: readonly string[];
		readonly and: string;
		readonly or: string;
	};
}

const listsOf = (units: readonly LevelWords[]): UnitWordsOfEveryLevel => {
	const plurals = units.map((unit) => unit.unitPlural);
	const lowerCasePlurals = plurals.map((plural) => plural.toLowerCase());
	const singulars = units.map((unit) => unit.unitSingular);
	return {
		plural: listedWithAnd(plurals),
		singularOr: joinedWithOr(singulars),
		singularAnd: listedWithAnd(singulars),
		possessiveOr: joinedWithOr(singulars.map((singular) => `${singular}'s`)),
		lowerCase: {
			plurals: lowerCasePlurals,
			and: listedWithAnd(lowerCasePlurals),
			or: joinedWithOr(lowerCasePlurals),
		},
	};
};

/** None while the levels are not read, because no list of them would be known to be complete. */
export const unitWordsOfEveryLevel = (
	levels: readonly ILevel[] | undefined,
): UnitWordsOfEveryLevel | undefined =>
	levels === undefined ? undefined : listsOf(inOrdinalOrder(levels));

/** The words of every level for a text that cannot leave the noun out. */
export const unitNounOfEveryLevel = (
	levels: readonly ILevel[] | undefined,
): UnitWordsOfEveryLevel =>
	unitWordsOfEveryLevel(levels) ?? listsOf([UNNAMED_UNIT_WORDS]);
