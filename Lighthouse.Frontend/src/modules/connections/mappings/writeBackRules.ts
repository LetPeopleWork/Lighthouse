import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWriteBackMappingDefinition,
	takesWriteBack,
	type WriteBackAppliesTo,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";

export const mappingsOfLevel = (
	mappings: IWriteBackMappingDefinition[],
	appliesTo: WriteBackAppliesTo,
): IWriteBackMappingDefinition[] =>
	mappings.filter((mapping) => mapping.appliesTo === appliesTo);

/** A field the tracker supplies itself is never written to. */
export const targetFields = (
	fields: IAdditionalFieldDefinition[],
): IAdditionalFieldDefinition[] =>
	fields.filter((field) => !field.isPredefined);

// The API stores a mapping on any tracker, so one that cannot take write-back still has to let it be removed.
export const showsWriteBack = (
	tracker: WorkTrackingSystemType,
	stored: IWriteBackMappingDefinition[] | undefined,
	appliesTo: WriteBackAppliesTo,
): boolean =>
	takesWriteBack(tracker) ||
	mappingsOfLevel(stored ?? [], appliesTo).length > 0;

/** The wanted list after an add or an edit: a mapping the list already holds keeps its place. */
export const withMapping = (
	mappings: IWriteBackMappingDefinition[],
	saved: IWriteBackMappingDefinition,
): IWriteBackMappingDefinition[] =>
	mappings.some((mapping) => mapping.id === saved.id)
		? mappings.map((mapping) => (mapping.id === saved.id ? saved : mapping))
		: [...mappings, saved];

export const withoutMapping = (
	mappings: IWriteBackMappingDefinition[],
	gone: IWriteBackMappingDefinition,
): IWriteBackMappingDefinition[] =>
	mappings.filter((mapping) => mapping.id !== gone.id);
