import { z } from "zod";
import { MappedLevelSchema } from "./ConnectionMapping";
import { UnitLevelSchema } from "./UnitLevel";

/** A type the copy takes off a level of the target, named by the number of the level. */
const RemovedTypeSchema = z.object({
	level: UnitLevelSchema,
	type: z.string(),
});

/** A unit that stops reading types once the copy is done. */
const UnitStoppingReadingSchema = z.object({
	level: UnitLevelSchema,
	id: z.number().int(),
	name: z.string(),
	types: z.array(z.string()),
});

const UnitLeftWithNoneSchema = z.object({
	level: UnitLevelSchema,
	id: z.number().int(),
	name: z.string(),
});

/**
 * What copying a source connection's mapping onto the target would change. The two versions go back with the copy,
 * and `stopReading` names every unit the admin has to confirm.
 */
export const MappingCopyPreviewSchema = z.object({
	targetConnectionId: z.number().int(),
	sourceConnectionId: z.number().int(),
	targetVersion: z.string(),
	sourceVersion: z.string(),
	levels: z.array(MappedLevelSchema),
	removed: z.array(RemovedTypeSchema),
	stopReading: z.array(UnitStoppingReadingSchema),
	leftWithNone: z.array(UnitLeftWithNoneSchema),
	alreadyTheSame: z.boolean(),
});

export type IMappingCopyPreview = z.infer<typeof MappingCopyPreviewSchema>;
