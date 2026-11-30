import {
	type ILevelDataFreshness,
	LevelDataFreshnessListSchema,
} from "../../models/AppSettings/DataFreshness";
import {
	type FeatureOrderingPolicy,
	FeatureOrderingSchema,
} from "../../models/FeatureOrdering";
import { BaseApiService } from "./BaseApiService";

export interface ISettingsService {
	getDataFreshness(): Promise<ILevelDataFreshness[]>;
	updateDataFreshness(freshness: ILevelDataFreshness): Promise<void>;
	getFeatureOrdering(): Promise<FeatureOrderingPolicy>;
	updateFeatureOrdering(policy: FeatureOrderingPolicy): Promise<void>;
}

export class SettingsService
	extends BaseApiService
	implements ISettingsService
{
	getDataFreshness(): Promise<ILevelDataFreshness[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				"/appsettings/DataFreshness",
			);

			return BaseApiService.parse(LevelDataFreshnessListSchema, response.data);
		});
	}

	updateDataFreshness(freshness: ILevelDataFreshness): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.put<ILevelDataFreshness>(
				"/appsettings/DataFreshness",
				freshness,
			);
		});
	}

	getFeatureOrdering(): Promise<FeatureOrderingPolicy> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				"/appsettings/FeatureOrdering",
			);

			return BaseApiService.parse(FeatureOrderingSchema, response.data).policy;
		});
	}

	async updateFeatureOrdering(policy: FeatureOrderingPolicy): Promise<void> {
		await this.withErrorHandling(async () => {
			await this.apiService.put("/appsettings/FeatureOrdering", { policy });
		});
	}
}
