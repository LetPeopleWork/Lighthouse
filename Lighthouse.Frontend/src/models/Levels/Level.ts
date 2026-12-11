import { z } from "zod";
import { UnitLevelSchema } from "../Mapping/UnitLevel";

/**
 * One level of the organisation's structure, in the words the organisation gave its unit and its item.
 * `level` is the number (1, 2) a later write addresses the level by; `ordinal` is 1 for the
 * level where the work is done and 2 for the level that groups it. `unitCount` is how many units the level
 * holds; a level is removed only while it holds none. It is optional because a reader that only
 * needs a level's names, such as the rename dialog, is handed a level without one.
 */
export const LevelSchema = z.object({
	level: UnitLevelSchema,
	ordinal: z.number().int().positive(),
	unitSingular: z.string(),
	unitPlural: z.string(),
	itemSingular: z.string(),
	itemPlural: z.string(),
	unitCount: z.number().int().nonnegative().optional(),
});

export type ILevel = z.infer<typeof LevelSchema>;

/** The levels from the one where the work is done upward, whatever order they arrive in. */
export const inOrdinalOrder = (levels: readonly ILevel[]): ILevel[] =>
	[...levels].sort((a, b) => a.ordinal - b.ordinal);
