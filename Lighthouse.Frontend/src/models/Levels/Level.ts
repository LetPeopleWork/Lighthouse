import { z } from "zod";

/**
 * One level of the organisation's structure, in the words the organisation gave its unit and its item.
 * `level` is the stored key (Team, Portfolio) a later write addresses the level by; `ordinal` is 1 for the
 * level where the work is done and 2 for the level that groups it.
 */
export const LevelSchema = z.object({
	level: z.string(),
	ordinal: z.number().int().positive(),
	unitSingular: z.string(),
	unitPlural: z.string(),
	itemSingular: z.string(),
	itemPlural: z.string(),
});

export type ILevel = z.infer<typeof LevelSchema>;
