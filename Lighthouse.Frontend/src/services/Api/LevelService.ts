import { z } from "zod";
import { type ILevel, LevelSchema } from "../../models/Levels/Level";
import {
	type IUpgradeNotes,
	UpgradeNotesSchema,
} from "../../models/Levels/UpgradeNotes";
import { BaseApiService } from "./BaseApiService";

/** What the upgrade left for a System Admin to act on, and the dismissal of a type line. */
export interface IUpgradeNotesService {
	getUpgradeNotes(): Promise<IUpgradeNotes>;
	dismissTypeOnBothLevels(connectionId: number, type: string): Promise<void>;
}

/**
 * The levels, and the upgrade notes where the service offers them: a level service that offers no notes, such as
 * a double that only answers the levels, has nothing for the After the upgrade box to show.
 */
export interface ILevelService extends Partial<IUpgradeNotesService> {
	getLevels(): Promise<ILevel[]>;
}

export const offersUpgradeNotes = (
	levelService: ILevelService,
): levelService is ILevelService & IUpgradeNotesService =>
	levelService.getUpgradeNotes !== undefined &&
	levelService.dismissTypeOnBothLevels !== undefined;

export class LevelService
	extends BaseApiService
	implements ILevelService, IUpgradeNotesService
{
	public getLevels(): Promise<ILevel[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/levels");
			return BaseApiService.parse(z.array(LevelSchema), response.data);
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
