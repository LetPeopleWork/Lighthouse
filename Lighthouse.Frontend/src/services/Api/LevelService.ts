import { z } from "zod";
import { type ILevel, LevelSchema } from "../../models/Levels/Level";
import type { ILevelNames } from "../../models/Levels/LevelNames";
import {
	type IUpgradeNotes,
	UpgradeNotesSchema,
} from "../../models/Levels/UpgradeNotes";
import {
	PORTFOLIO_LEVEL,
	type UnitLevel,
} from "../../models/Mapping/UnitLevel";
import { BaseApiService } from "./BaseApiService";

/** What the upgrade left for a System Admin to act on, and the dismissal of a type line. */
export interface IUpgradeNotesService {
	getUpgradeNotes(): Promise<IUpgradeNotes>;
	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void>;
}

/** The levels of the organisation's structure, and what the upgrade left for a System Admin to act on. */
export interface ILevelService extends IUpgradeNotesService {
	getLevels(): Promise<ILevel[]>;
	/** Renames the level with the number `level` (1, 2) to the four names given. */
	renameLevel(level: UnitLevel, names: ILevelNames): Promise<void>;
	/** Removes the level above the one where the work is done; it must hold no unit. */
	removeLevelAbove(): Promise<void>;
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

	public renameLevel(level: UnitLevel, names: ILevelNames): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.put(`/levels/${level}/names`, names);
		});
	}

	public removeLevelAbove(): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete(`/levels/${PORTFOLIO_LEVEL}`);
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
