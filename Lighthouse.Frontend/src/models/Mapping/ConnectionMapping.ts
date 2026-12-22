import { z } from "zod";
import { UnitLevelSchema } from "./UnitLevel";

/** A type a level lists; `onBothLevels` is true when the connection maps it onto both levels, which is allowed and warned about. */
export const MappedTypeSchema = z.object({
	name: z.string(),
	onBothLevels: z.boolean(),
});

/**
 * One level's shared defaults. A setting the level does not offer is absent; one it offers but that is not set is null.
 */
export const LevelDefaultsSchema = z.object({
	parentSources: z
		.array(
			z.object({
				kind: z.enum(["TrackerParent", "AdditionalField"]),
				additionalFieldDefinitionId: z.number().int().nullish(),
			}),
		)
		.nullish(),
	estimation: z
		.object({
			additionalFieldDefinitionId: z.number().int().nullish(),
			unit: z.string().nullish(),
			useNonNumericEstimation: z.boolean().nullish(),
			estimationCategoryValues: z.array(z.string()).nullish(),
		})
		.nullish(),
	dependencyField: z.number().int().nullish(),
	sizeEstimateField: z.number().int().nullish(),
	featureOwnerField: z.number().int().nullish(),
});

/**
 * One level of a connection's mapping. `level` is the number of the level (1, 2); `unitCount` is how many units of
 * the level are on the connection and could read a type mapped here; `types` are in the order and spelling the level lists them.
 */
export const MappedLevelSchema = z.object({
	level: UnitLevelSchema,
	unitCount: z.number().int().nonnegative(),
	types: z.array(MappedTypeSchema),
	defaults: LevelDefaultsSchema.optional(),
	defaultsVersion: z.string().optional(),
	writeBackScope: z.enum(["Team", "Portfolio"]).optional(),
});

/**
 * How one connection's item types are mapped onto the levels. `version` is opaque and goes back with every write,
 * so a write is refused when the mapping moved since it was read.
 */
export const ConnectionMappingSchema = z.object({
	connectionId: z.number().int(),
	usesItemTypes: z.boolean(),
	version: z.string(),
	levels: z.array(MappedLevelSchema),
});

/** A unit that ticks a type, named by the number of its level and its id, since Team and Portfolio ids overlap. */
export const UnitReadingSchema = z.object({
	level: UnitLevelSchema,
	id: z.number().int(),
	name: z.string(),
});

export type IMappedType = z.infer<typeof MappedTypeSchema>;

export type IMappedLevel = z.infer<typeof MappedLevelSchema>;

export type ILevelDefaults = z.infer<typeof LevelDefaultsSchema>;

export type IConnectionMapping = z.infer<typeof ConnectionMappingSchema>;

export type IUnitReading = z.infer<typeof UnitReadingSchema>;

/** A level lists each item type once whatever its case, so two spellings that differ only in case name one type. */
export const itemTypeSpellingKey = (name: string): string => name.toLowerCase();

/** A unit as a removal names the ones the admin confirmed. */
export interface IUnitKey {
	level: number;
	id: number;
}
