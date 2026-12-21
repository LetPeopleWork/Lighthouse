import { z } from "zod";

/** A level, by its id, and the names of the connections that map it; empty when no connection does. */
export const LevelMappedOnSchema = z.object({
	level: z.number().int().positive(),
	mappedOn: z.array(z.string()),
});

export type ILevelMappedOn = z.infer<typeof LevelMappedOnSchema>;
