import type { ILevel } from "../../models/Levels/Level";
import type { ILevelMappedOn } from "../../models/Levels/LevelMappedOn";
import type { ILevelNames } from "../../models/Levels/LevelNames";
import type { IUpgradeNotes } from "../../models/Levels/UpgradeNotes";
import { LEVEL_ABOVE_THE_LEAF_UNITS } from "../../models/Mapping/UnitLevel";
import {
	addLevel,
	readLevels,
	readLevelsMappedOn,
	removeLevel,
	renameLevel,
} from "./levels/levelOperations";
import {
	dismissTypeOnBothLevels,
	readUpgradeNotes,
} from "./levels/upgradeNoteOperations";

/** What the upgrade left for a System Admin to act on, and the dismissal of a type line. */
export interface IUpgradeNotesApi {
	getUpgradeNotes(): Promise<IUpgradeNotes>;
	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void>;
}

/** The levels of the organisation's structure, and what the upgrade left for a System Admin to act on. */
export interface ILevelsApi extends IUpgradeNotesApi {
	getLevels(): Promise<ILevel[]>;
	/** The connections that map each level, by the level's id; a level no connection maps has none. */
	getLevelsMappedOn(): Promise<ILevelMappedOn[]>;
	/** Renames the level with the id `level` to the four names given. */
	renameLevel(level: number, names: ILevelNames): Promise<void>;
	/** Removes the top level, by default the one above the level where the work is done; it must hold no unit. */
	removeLevelAbove(level?: number): Promise<void>;
	/** Adds a level named `names` on top of the levels the organization holds. */
	addLevelOnTop(names: ILevelNames): Promise<void>;
}

export class LevelsApi implements ILevelsApi {
	getLevels(): Promise<ILevel[]> {
		return readLevels();
	}

	getLevelsMappedOn(): Promise<ILevelMappedOn[]> {
		return readLevelsMappedOn();
	}

	renameLevel(level: number, names: ILevelNames): Promise<void> {
		return renameLevel(level, names);
	}

	removeLevelAbove(level?: number): Promise<void> {
		return removeLevel(level ?? LEVEL_ABOVE_THE_LEAF_UNITS);
	}

	addLevelOnTop(names: ILevelNames): Promise<void> {
		return addLevel(names);
	}

	getUpgradeNotes(): Promise<IUpgradeNotes> {
		return readUpgradeNotes();
	}

	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void> {
		return dismissTypeOnBothLevels(connectionId, type);
	}
}
