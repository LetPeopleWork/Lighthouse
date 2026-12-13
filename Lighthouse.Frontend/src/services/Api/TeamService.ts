import { parseBlockedStalenessThreshold } from "../../models/Common/BaseSettings";
import type { ITeam, Team } from "../../models/Team/Team";
import type { ITeamSettings } from "../../models/Team/TeamSettings";
import type { IWorkItemRuleSchema } from "../../models/WorkItemRules";
import { ApiError } from "./ApiError";
import { BaseApiService } from "./BaseApiService";

export interface ITeamService {
	getTeams(): Promise<Team[]>;
	getTeam(id: number): Promise<Team | null>;
	getTeamSettings(id: number): Promise<ITeamSettings>;
	validateTeamSettings(teamSettings: ITeamSettings): Promise<boolean>;
	createTeam(teamSettings: ITeamSettings): Promise<ITeamSettings>;
	updateAllTeamData(): Promise<void>;
	updateForecastsForTeamPortfolios(teamId: number): Promise<void>;
	getForecastFilterSchema(teamId: number): Promise<IWorkItemRuleSchema>;
}

export class TeamService extends BaseApiService implements ITeamService {
	getTeams(): Promise<Team[]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<ITeam[]>("/teams");
			return BaseApiService.asArray(response.data, "/teams")
				.map((element) => BaseApiService.deserializeTeam(element))
				.filter((team): team is Team => team !== null);
		});
	}

	async getTeam(id: number): Promise<Team | null> {
		try {
			return await this.withErrorHandling(async () => {
				const response = await this.apiService.get<ITeam>(`/teams/${id}`);
				return BaseApiService.deserializeTeam(response.data);
			});
		} catch (error) {
			if (error instanceof ApiError && error.code === 404) {
				return null;
			}

			throw error;
		}
	}

	getTeamSettings(id: number): Promise<ITeamSettings> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<ITeamSettings>(
				`/teams/${id}/settings`,
			);
			const teamSettings = response.data;

			teamSettings.blockedStalenessThresholdDays =
				parseBlockedStalenessThreshold(
					response.data.blockedStalenessThresholdDays,
				);

			teamSettings.throughputHistoryStartDate = new Date(
				response.data.throughputHistoryStartDate,
			);

			teamSettings.throughputHistoryEndDate = new Date(
				response.data.throughputHistoryEndDate,
			);

			teamSettings.processBehaviourChartBaselineStartDate = response.data
				.processBehaviourChartBaselineStartDate
				? new Date(response.data.processBehaviourChartBaselineStartDate)
				: null;

			teamSettings.processBehaviourChartBaselineEndDate = response.data
				.processBehaviourChartBaselineEndDate
				? new Date(response.data.processBehaviourChartBaselineEndDate)
				: null;

			return teamSettings;
		});
	}

	async createTeam(teamSettings: ITeamSettings): Promise<ITeamSettings> {
		return await this.withErrorHandling(async () => {
			const response = await this.apiService.post<ITeamSettings>(
				"/teams",
				teamSettings,
			);
			return response.data;
		});
	}

	validateTeamSettings(teamSettings: ITeamSettings): Promise<boolean> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<
				boolean | { isValid?: boolean }
			>("/teams/validate", teamSettings);

			if (typeof response.data === "boolean") {
				return response.data;
			}

			return response.data.isValid === true;
		});
	}

	updateAllTeamData(): Promise<void> {
		this.withErrorHandling(async () => {
			await this.apiService.post(`/teams/update-all`);
		}).catch((error: unknown) => {
			console.error("Error requesting a data update for all teams:", error);
		});
		return Promise.resolve();
	}

	async updateForecastsForTeamPortfolios(teamId: number): Promise<void> {
		await this.withErrorHandling(async () => {
			await this.apiService.post<void>(
				`/forecast/update-portfolios-for-team/${teamId}`,
			);
		});
	}

	getForecastFilterSchema(teamId: number): Promise<IWorkItemRuleSchema> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IWorkItemRuleSchema>(
				`/teams/${teamId}/forecast-filter/schema`,
			);
			return response.data;
		});
	}
}
