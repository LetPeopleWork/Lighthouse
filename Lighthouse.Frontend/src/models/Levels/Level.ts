import { z } from "zod";

/** One level of the organisation's structure, in the words the organisation gave its unit and its item. */
export interface ILevel {
	/** The stored key a later write addresses the level by, such as Team or Portfolio. */
	level: string;
	/** 1 for the level where the work is done, 2 for the level that groups it. */
	ordinal: number;
	unitSingular: string;
	unitPlural: string;
	itemSingular: string;
	itemPlural: string;
}

export const LevelSchema = z.object({
	level: z.string(),
	ordinal: z.number().int().positive(),
	unitSingular: z.string(),
	unitPlural: z.string(),
	itemSingular: z.string(),
	itemPlural: z.string(),
});
