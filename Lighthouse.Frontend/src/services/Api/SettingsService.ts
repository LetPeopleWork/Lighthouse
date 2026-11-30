import {
	type ILevelDataFreshness,
	LevelDataFreshnessListSchema,
} from "../../models/AppSettings/DataFreshness";
import {
	type IRefreshSettings,
	RefreshSettingsSchema,
} from "../../models/AppSettings/RefreshSettings";
import {
	type FeatureOrderingPolicy,
	FeatureOrderingSchema,
} from "../../models/FeatureOrdering";
import { BaseApiService } from "./BaseApiService";

export interface ISettingsService {
	getRefreshSettings(settingName: string): Promise<IRefreshSettings>;
	updateRefreshSettings(
		settingName: string,
		refreshSettings: IRefreshSettings,
	): Promise<void>;
	getDataFreshness(): Promise<ILevelDataFreshness[]>;
	updateDataFreshness(freshness: ILevelDataFreshness): Promise<void>;
	getFeatureOrdering(): Promise<FeatureOrderingPolicy>;
	updateFeatureOrdering(policy: FeatureOrderingPolicy): Promise<void>;
}

export class SettingsService
	extends BaseApiService
	implements ISettingsService
{
	getRefreshSettings(settingName: string): Promise<IRefreshSettings> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<unknown>(
				`/appsettings/${settingName}Refresh`,
			);

			return BaseApiService.parse(RefreshSettingsSchema, response.data);
		});
	}

	updateRefreshSettings(
		settingName: string,
		refreshSettings: IRefreshSettings,
	): Promise<void> {
		this.withErrorHandling(async () => {
			await this.apiService.put<IRefreshSettings>(
				`/appsettings/${settingName}Refresh`,
				refreshSettings,
			);
		}).catch((error: unknown) => {
			console.error("Error updating refresh settings:", error);
		});
		return Promise.resolve();
	}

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
