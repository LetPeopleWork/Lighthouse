import { z } from "zod";
import { UnitLevelSchema } from "../Mapping/UnitLevel";

/**
 * A unit that reads no Work Item types and so is not refreshed. `level` is the number of the level
 * the unit's settings page is found by. `connectionName` is null when the unit's connection no longer exists.
 */
export const NeedsItemTypesNoteSchema = z.object({
	level: UnitLevelSchema,
	unitId: z.number().int(),
	unitName: z.string(),
	connectionName: z.string().nullable(),
});

/** A type a connection lists on both levels, in the mapping's spelling; it is dismissed by connection and type. */
export const TypeOnBothLevelsNoteSchema = z.object({
	connectionId: z.number().int(),
	connectionName: z.string(),
	type: z.string(),
});

/** What the upgrade left for a System Admin to act on. */
export const UpgradeNotesSchema = z.object({
	needsItemTypes: z.array(NeedsItemTypesNoteSchema),
	typesOnBothLevels: z.array(TypeOnBothLevelsNoteSchema),
});

export type INeedsItemTypesNote = z.infer<typeof NeedsItemTypesNoteSchema>;

export type ITypeOnBothLevelsNote = z.infer<typeof TypeOnBothLevelsNoteSchema>;

export type IUpgradeNotes = z.infer<typeof UpgradeNotesSchema>;
