import {
	type IConnectionMapping,
	type IMappedType,
	itemTypeSpellingKey,
} from "./ConnectionMapping";

/** The board's types split into those the level lists, in the level's spelling, and those it does not. */
export interface BoardTypesPartition {
	ticked: string[];
	named: string[];
}

/** The ticked types the new connection lists on the level, and those it does not. */
export interface ConnectionChangeOutcome {
	kept: string[];
	dropped: string[];
}

interface ListedSplit {
	listed: string[];
	unlisted: string[];
}

const splitByLevel = (
	names: readonly string[],
	levelTypes: readonly string[],
): ListedSplit => {
	const levelSpelling = new Map(
		levelTypes.map((name) => [itemTypeSpellingKey(name), name]),
	);
	const listed: string[] = [];
	const unlisted: string[] = [];
	for (const name of names) {
		const spelling = levelSpelling.get(itemTypeSpellingKey(name));
		if (spelling === undefined) {
			unlisted.push(name);
		} else {
			listed.push(spelling);
		}
	}
	return { listed, unlisted };
};

export const partitionBoardTypes = (
	boardTypes: readonly string[],
	levelTypes: readonly string[],
): BoardTypesPartition => {
	const { listed, unlisted } = splitByLevel(boardTypes, levelTypes);
	return { ticked: listed, named: unlisted };
};

export const keepMappedTypes = (
	tickedTypes: readonly string[],
	levelTypes: readonly string[],
): ConnectionChangeOutcome => {
	const { listed, unlisted } = splitByLevel(tickedTypes, levelTypes);
	return { kept: listed, dropped: unlisted };
};

/** The types a connection maps to one level; none when the connection holds no row for that level. */
export const typesOnLevel = (
	mapping: IConnectionMapping,
	level: number,
): IMappedType[] =>
	mapping.levels.find((mapped) => mapped.level === level)?.types ?? [];

/** A type a form offers; `tickedAs` is how the unit spells it, and is absent while the unit does not tick it. */
export interface TypeChoice {
	type: IMappedType;
	tickedAs: string | undefined;
}

export const typeChoices = (
	offered: readonly IMappedType[],
	tickedTypes: readonly string[],
): TypeChoice[] => {
	const tickedSpelling = new Map(
		tickedTypes.map((name) => [itemTypeSpellingKey(name), name]),
	);
	return offered.map((type) => ({
		type,
		tickedAs: tickedSpelling.get(itemTypeSpellingKey(type.name)),
	}));
};

/** Where a form says its types come from; the level goes unnamed until its word is known. */
export const offeredFromSentence = (unitWord: string | undefined): string =>
	unitWord
		? `From the ${unitWord} level on this connection`
		: "From this level on this connection";

const WHO_CAN_MAP_IT = "A System Admin can add it in Organization.";

/** How a form names a board type that Load from board left unticked. */
export const notMappedSentence = (type: string): string =>
	`${type} is not mapped on this connection. ${WHO_CAN_MAP_IT}`;

/** How a form names a ticked type that a connection change unticked. */
export const untickedSentence = (type: string): string =>
	`${type} is not mapped on this connection, so it was unticked. ${WHO_CAN_MAP_IT}`;
