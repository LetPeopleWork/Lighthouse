import { z } from "zod";

/**
 * One level of the organisation's structure, in the words the organisation gave its unit and its item.
 * `level` is the id a later write addresses the level by, given once and never following the place; `ordinal` is the
 * level's place counted from the level where the work is done, which is 1. `unitCount` is how many units the level
 * holds; a level is removed only while it holds none. It is optional because a reader that only
 * needs a level's names, such as the rename dialog, is handed a level without one.
 */
export const LevelSchema = z.object({
	level: z.number().int().positive(),
	ordinal: z.number().int().positive(),
	unitSingular: z.string(),
	unitPlural: z.string(),
	itemSingular: z.string(),
	itemPlural: z.string(),
	unitCount: z.number().int().nonnegative().optional(),
});

export type ILevel = z.infer<typeof LevelSchema>;

/** The place of the level where the work is done, the level of the leaf units. */
export const LEAF_UNITS_PLACE = 1;

/** The place right above the leaf units, the first a level can be added on or removed from. */
export const PLACE_RIGHT_ABOVE_THE_LEAF_UNITS = LEAF_UNITS_PLACE + 1;

/** The place of the level with the given id, which is not the id once a level has been removed and another added. */
export const placeOfLevel = (
	levels: readonly ILevel[],
	level: number,
): number | undefined => levels.find((each) => each.level === level)?.ordinal;

/** The levels from the one where the work is done upward, whatever order they arrive in. */
export const inOrdinalOrder = (levels: readonly ILevel[]): ILevel[] =>
	[...levels].sort((a, b) => a.ordinal - b.ordinal);
