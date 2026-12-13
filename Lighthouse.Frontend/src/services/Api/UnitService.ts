import { parseBlockedStalenessThreshold } from "../../models/Common/BaseSettings";
import { TEAM_LEVEL, type UnitLevel } from "../../models/Mapping/UnitLevel";
import type { Portfolio } from "../../models/Portfolio/Portfolio";
import type { IPortfolioSettings } from "../../models/Portfolio/PortfolioSettings";
import type { Team } from "../../models/Team/Team";
import type { ITeamSettings } from "../../models/Team/TeamSettings";
import { ApiError } from "./ApiError";
import { BaseApiService } from "./BaseApiService";

/** The unit a level holds: a leaf unit on the Teams level, an upper unit above it. */
export type UnitOfLevel<L extends UnitLevel> = L extends typeof TEAM_LEVEL
	? Team
	: Portfolio;

/** The settings of the unit a level holds. */
export type UnitSettingsOfLevel<L extends UnitLevel> =
	L extends typeof TEAM_LEVEL ? ITeamSettings : IPortfolioSettings;

export interface IUnitService {
	/** The unit, or nothing when it is not there or the caller may not read it. */
	getUnit<L extends UnitLevel>(
		level: L,
		unit: number,
	): Promise<UnitOfLevel<L> | null>;
	getUnitSettings<L extends UnitLevel>(
		level: L,
		unit: number,
	): Promise<UnitSettingsOfLevel<L>>;
	saveUnit<L extends UnitLevel>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<UnitSettingsOfLevel<L>>;
	refreshUnit(level: UnitLevel, unit: number): Promise<void>;
	deleteUnit(level: UnitLevel, unit: number): Promise<void>;
}

const addressOf = (level: UnitLevel, unit: number): string =>
	`/levels/${level}/units/${unit}`;

const dayOrNull = (value: Date | string | null | undefined): Date | null =>
	value ? new Date(value) : null;

/** Reads and changes any unit through the one set of routes every level answers. */
export class UnitService extends BaseApiService implements IUnitService {
	async getUnit<L extends UnitLevel>(
		level: L,
		unit: number,
	): Promise<UnitOfLevel<L> | null> {
		try {
			return await this.withErrorHandling(async () => {
				const response = await this.apiService.get<unknown>(
					addressOf(level, unit),
				);
				return (
					level === TEAM_LEVEL
						? BaseApiService.deserializeTeam(response.data)
						: BaseApiService.deserializePortfolio(response.data)
				) as UnitOfLevel<L> | null;
			});
		} catch (error) {
			if (error instanceof ApiError && error.code === 404) {
				return null;
			}

			throw error;
		}
	}

	getUnitSettings<L extends UnitLevel>(
		level: L,
		unit: number,
	): Promise<UnitSettingsOfLevel<L>> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<
				ITeamSettings | IPortfolioSettings
			>(`${addressOf(level, unit)}/settings`);
			const settings = response.data;

			settings.blockedStalenessThresholdDays = parseBlockedStalenessThreshold(
				settings.blockedStalenessThresholdDays,
			);
			settings.processBehaviourChartBaselineStartDate = dayOrNull(
				settings.processBehaviourChartBaselineStartDate,
			);
			settings.processBehaviourChartBaselineEndDate = dayOrNull(
				settings.processBehaviourChartBaselineEndDate,
			);

			if (level === TEAM_LEVEL) {
				const leaf = settings as ITeamSettings;
				leaf.throughputHistoryStartDate = new Date(
					leaf.throughputHistoryStartDate,
				);
				leaf.throughputHistoryEndDate = new Date(leaf.throughputHistoryEndDate);
			}

			return settings as UnitSettingsOfLevel<L>;
		});
	}

	saveUnit<L extends UnitLevel>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<UnitSettingsOfLevel<L>> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<UnitSettingsOfLevel<L>>(
				addressOf(level, settings.id),
				settings,
			);
			return response.data;
		});
	}

	async refreshUnit(level: UnitLevel, unit: number): Promise<void> {
		await this.withErrorHandling(async () => {
			await this.apiService.post<void>(`${addressOf(level, unit)}/refresh`);
		});
	}

	deleteUnit(level: UnitLevel, unit: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete<void>(addressOf(level, unit));
		});
	}
}
