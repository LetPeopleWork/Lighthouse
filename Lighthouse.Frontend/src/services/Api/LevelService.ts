import { z } from "zod";
import { type ILevel, LevelSchema } from "../../models/Levels/Level";
import { BaseApiService } from "./BaseApiService";

export interface ILevelService {
	getLevels(): Promise<ILevel[]>;
}

export class LevelService extends BaseApiService implements ILevelService {
	public getLevels(): Promise<ILevel[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>("/levels");
			return BaseApiService.parse(z.array(LevelSchema), response.data);
		});
	}
}
