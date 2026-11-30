import { z } from "zod";

export interface ILevelDataFreshness {
	levelId: string;
	maxAgeMinutes: number;
}

export const LevelDataFreshnessListSchema = z.array(
	z.object({
		levelId: z.string(),
		maxAgeMinutes: z.number(),
	}),
);
