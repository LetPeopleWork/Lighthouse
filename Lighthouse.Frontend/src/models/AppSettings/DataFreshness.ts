import { z } from "zod";
import { type UnitLevel, UnitLevelSchema } from "../Mapping/UnitLevel";

export interface ILevelDataFreshness {
	levelId: UnitLevel;
	maxAgeMinutes: number;
}

export const LevelDataFreshnessListSchema = z.array(
	z.object({
		levelId: UnitLevelSchema,
		maxAgeMinutes: z.number(),
	}),
);
