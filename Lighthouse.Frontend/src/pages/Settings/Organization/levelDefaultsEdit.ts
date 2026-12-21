import type { ILevelDefaults } from "../../../models/Mapping/ConnectionMapping";

/** What an admin sends for one level's defaults; a setting left out is kept as stored. */
export type ILevelDefaultsEdit = ILevelDefaults;

/** One row of a level's defaults block: the setting and what the level holds for it. */
export interface ILevelDefaultRow {
	setting: string;
	value: string;
}

export function rowsOfLevel(
	_defaults: ILevelDefaults | undefined,
	_fieldNames: Record<number, string>,
): ILevelDefaultRow[] {
	return [];
}

export function savedSeveralParentSources(
	_stored: ILevelDefaults | undefined,
	_sent: ILevelDefaultsEdit,
): boolean {
	return false;
}
