import { z } from "zod";
import { UnitLevelSchema } from "../Mapping/UnitLevel";

export interface ILevelDataFreshness {
	levelId: number;
	maxAgeMinutes: number;
}

export const LevelDataFreshnessListSchema = z.array(
	z.object({
		levelId: UnitLevelSchema,
		maxAgeMinutes: z.number(),
	}),
);
