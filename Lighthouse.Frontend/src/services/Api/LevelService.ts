import { z } from "zod";
import { type ILevel, LevelSchema } from "../../models/Levels/Level";
import {
	type ILevelMappedOn,
	LevelMappedOnSchema,
} from "../../models/Levels/LevelMappedOn";
import type { ILevelNames } from "../../models/Levels/LevelNames";
import {
	type IUpgradeNotes,
	UpgradeNotesSchema,
} from "../../models/Levels/UpgradeNotes";
import { LEVEL_ABOVE_THE_LEAF_UNITS } from "../../models/Mapping/UnitLevel";
import { BaseApiService } from "./BaseApiService";

/** What the upgrade left for a System Admin to act on, and the dismissal of a type line. */
export interface IUpgradeNotesService {
	getUpgradeNotes(): Promise<IUpgradeNotes>;
	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void>;
}

/** The levels of the organisation's structure, and what the upgrade left for a System Admin to act on. */
export interface ILevelService extends IUpgradeNotesService {
	getLevels(): Promise<ILevel[]>;
	/** The connections that map each level, by the level's id; a level no connection maps has none. */
	getLevelsMappedOn(): Promise<ILevelMappedOn[]>;
	/** Renames the level with the id `level` to the four names given. */
	renameLevel(level: number, names: ILevelNames): Promise<void>;
	/** Removes the top level, by default the one above the level where the work is done; it must hold no unit. */
	removeLevelAbove(level?: number): Promise<void>;
	/** Adds a level named `names` on top of the levels the organization holds. */
	addLevelOnTop(names: ILevelNames): Promise<void>;
	/** Queues a refresh of every unit of every level, from the lowest level up. */
	refreshEveryLevel(): Promise<void>;
}

export class LevelService extends BaseApiService implements ILevelService {
	public getLevels(): Promise<ILevel[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/levels");
			return BaseApiService.parse(z.array(LevelSchema), response.data);
		});
	}

	public getLevelsMappedOn(): Promise<ILevelMappedOn[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/levels/mapped-on");
			return BaseApiService.parse(z.array(LevelMappedOnSchema), response.data);
		});
	}

	public renameLevel(level: number, names: ILevelNames): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.put(`/levels/${level}/names`, names);
		});
	}

	public removeLevelAbove(level?: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(
				`/levels/${level ?? LEVEL_ABOVE_THE_LEAF_UNITS}`,
			);
		});
	}

	public addLevelOnTop(names: ILevelNames): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post("/levels", names);
		});
	}

	public refreshEveryLevel(): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post("/levels/refresh");
		});
	}

	public getUpgradeNotes(): Promise<IUpgradeNotes> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				"/levels/upgrade-notes",
			);
			return BaseApiService.parse(UpgradeNotesSchema, response.data);
		});
	}

	public dismissTypeOnBothLevels(
		connectionId: number,
		type: string,
	): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post("/levels/upgrade-notes/dismissals", {
				connectionId,
				type,
			});
		});
	}
}
