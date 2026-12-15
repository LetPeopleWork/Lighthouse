import type { ILevel } from "../../../models/Levels/Level";

/** The words a note on an upper unit's page counts and names in: the items of the unit's level, and its units. */
export interface NoteWords {
	readonly items: string;
	readonly unit: string;
}

/**
 * The words of the unit's own level as the organisation named them. Until the levels are read, or for a page that does
 * not know its level, the stand-in words are used, so a note never waits for the levels to say something.
 */
export const noteWordsOf = (
	levels: readonly ILevel[] | undefined,
	unitLevel: number | undefined,
	standIn: NoteWords,
): NoteWords => {
	const named = levels?.find((each) => each.level === unitLevel);
	return named
		? { items: named.itemPlural, unit: named.unitSingular }
		: standIn;
};
