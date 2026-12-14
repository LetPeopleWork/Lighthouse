import { z } from "zod";
import { type ILevel, LevelSchema } from "../../models/Levels/Level";
import type { ILevelNames } from "../../models/Levels/LevelNames";
import {
	type IUpgradeNotes,
	UpgradeNotesSchema,
} from "../../models/Levels/UpgradeNotes";
import { PORTFOLIO_LEVEL } from "../../models/Mapping/UnitLevel";
import { BaseApiService } from "./BaseApiService";

/** What the upgrade left for a System Admin to act on, and the dismissal of a type line. */
export interface IUpgradeNotesService {
	getUpgradeNotes(): Promise<IUpgradeNotes>;
	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void>;
}

/** The levels of the organisation's structure, and what the upgrade left for a System Admin to act on. */
export interface ILevelService extends IUpgradeNotesService {
	getLevels(): Promise<ILevel[]>;
	/** Renames the level with the id `level` to the four names given. */
	renameLevel(level: number, names: ILevelNames): Promise<void>;
	/** Removes the top level, by default the one above the level where the work is done; it must hold no unit. */
	removeLevelAbove(level?: number): Promise<void>;
	/**
	 * Adds a level. Without arguments, the level above the one where the work is done comes back in its
	 * seeded words; with them, a level named `names` goes directly above the level `below`.
	 */
	addLevelAbove(below?: number, names?: ILevelNames): Promise<void>;
}

export class LevelService extends BaseApiService implements ILevelService {
	public getLevels(): Promise<ILevel[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/levels");
			return BaseApiService.parse(z.array(LevelSchema), response.data);
		});
	}

	public renameLevel(level: number, names: ILevelNames): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.put(`/levels/${level}/names`, names);
		});
	}

	public removeLevelAbove(level?: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(`/levels/${level ?? PORTFOLIO_LEVEL}`);
		});
	}

	public addLevelAbove(below?: number, names?: ILevelNames): Promise<void> {
		return this.withErrorHandling(async () => {
			if (below === undefined || names === undefined) {
				await this.apiService.post("/levels");
				return;
			}
			await this.apiService.post("/levels", { below, ...names });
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
