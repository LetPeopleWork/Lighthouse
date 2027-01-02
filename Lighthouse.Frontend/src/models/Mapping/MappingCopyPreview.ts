import type { IMappedLevel, IUnitReading } from "./ConnectionMapping";

/** A type the copy takes off a level of the target, named by the number of the level. */
interface IRemovedType {
	level: number;
	type: string;
}

/** A unit that stops reading types once the copy is done. */
interface IUnitStoppingReading extends IUnitReading {
	types: string[];
}

/**
 * What copying a source connection's mapping onto the target would change. The two versions go back with the copy,
 * and `stopReading` names every unit the admin has to confirm.
 */
export interface IMappingCopyPreview {
	targetConnectionId: number;
	sourceConnectionId: number;
	targetVersion: string;
	sourceVersion: string;
	levels: IMappedLevel[];
	removed: IRemovedType[];
	stopReading: IUnitStoppingReading[];
	leftWithNone: IUnitReading[];
	alreadyTheSame: boolean;
}
