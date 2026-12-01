import { z } from "zod";
import { type ILevel, LevelSchema } from "../../models/Levels/Level";
import type { ILevelNames } from "../../models/Levels/LevelNames";
import {
	type IUpgradeNotes,
	UpgradeNotesSchema,
} from "../../models/Levels/UpgradeNotes";
import { BaseApiService } from "./BaseApiService";

// Lighthouse holds at most one level above the one where the work is done, and it is stored under this key.
const LEVEL_ABOVE = "Portfolio";

/** What the upgrade left for a System Admin to act on, and the dismissal of a type line. */
export interface IUpgradeNotesService {
	getUpgradeNotes(): Promise<IUpgradeNotes>;
	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void>;
}

/** The levels of the organisation's structure, and what the upgrade left for a System Admin to act on. */
export interface ILevelService extends IUpgradeNotesService {
	getLevels(): Promise<ILevel[]>;
	/** Renames the level with the stored key `level` (Team, Portfolio) to the four names given. */
	renameLevel(level: string, names: ILevelNames): Promise<void>;
	/** Removes the level above the one where the work is done; it must hold no unit. */
	removeLevelAbove(): Promise<void>;
	/** Adds the level above the one where the work is done back, in its seeded words. */
	addLevelAbove(): Promise<void>;
}

export class LevelService extends BaseApiService implements ILevelService {
	public getLevels(): Promise<ILevel[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/levels");
			return BaseApiService.parse(z.array(LevelSchema), response.data);
		});
	}

	public renameLevel(level: string, names: ILevelNames): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.put(
				`/levels/${encodeURIComponent(level)}/names`,
				names,
			);
		});
	}

	public removeLevelAbove(): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(`/levels/${LEVEL_ABOVE}`);
		});
	}

	public addLevelAbove(): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.post("/levels");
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
