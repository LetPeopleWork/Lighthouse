import { z } from "zod";

export interface ITerminology {
	id: number;
	key: string;
	defaultValue: string;
	description: string;
	value: string;
	/** True for the words that name a level; they are renamed with the level, not in the Terminology list. */
	namesALevel?: boolean;
}

export const TerminologySchema = z.object({
	id: z.number(),
	key: z.string(),
	defaultValue: z.string(),
	description: z.string(),
	value: z.string(),
	namesALevel: z.boolean().optional(),
});
