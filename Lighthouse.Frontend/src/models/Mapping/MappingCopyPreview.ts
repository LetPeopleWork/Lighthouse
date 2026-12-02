import { z } from "zod";
import { MappedLevelSchema } from "./ConnectionMapping";

/** A type the copy takes off a level of the target, named by the stored key of the level. */
const RemovedTypeSchema = z.object({
	level: z.string(),
	type: z.string(),
});

/** A unit that stops reading types once the copy is done. */
const UnitStoppingReadingSchema = z.object({
	level: z.string(),
	id: z.number().int(),
	name: z.string(),
	types: z.array(z.string()),
});

const UnitLeftWithNoneSchema = z.object({
	level: z.string(),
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
