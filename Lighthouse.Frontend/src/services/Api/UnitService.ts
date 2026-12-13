import type { IBaseSettings } from "../../models/Common/BaseSettings";
import { parseBlockedStalenessThreshold } from "../../models/Common/BaseSettings";
import {
	PORTFOLIO_LEVEL,
	TEAM_LEVEL,
	type UnitLevel,
} from "../../models/Mapping/UnitLevel";
import type { Portfolio } from "../../models/Portfolio/Portfolio";
import type { IPortfolioSettings } from "../../models/Portfolio/PortfolioSettings";
import type { Team } from "../../models/Team/Team";
import type { ITeamSettings } from "../../models/Team/TeamSettings";
import { ApiError } from "./ApiError";
import { BaseApiService } from "./BaseApiService";

/** What each level holds: a leaf unit on the Teams level, an upper unit above it. */
interface UnitsByLevel {
	[TEAM_LEVEL]: Team;
	[PORTFOLIO_LEVEL]: Portfolio;
}

/** The settings of what each level holds. */
interface SettingsByLevel {
	[TEAM_LEVEL]: ITeamSettings;
	[PORTFOLIO_LEVEL]: IPortfolioSettings;
}

export type UnitOfLevel<L extends UnitLevel> = UnitsByLevel[L];
export type UnitSettingsOfLevel<L extends UnitLevel> = SettingsByLevel[L];

export interface IUnitService {
	/** Every unit of a level the caller may read. */
	listUnits<L extends UnitLevel>(level: L): Promise<UnitsByLevel[L][]>;
	createUnit<L extends UnitLevel>(
		level: L,
		settings: SettingsByLevel[L],
	): Promise<SettingsByLevel[L]>;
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

/** Turns the answer's text into the dates and numbers every unit's settings carry. */
const withBaseValues = <S extends IBaseSettings>(settings: S): S => {
	settings.blockedStalenessThresholdDays = parseBlockedStalenessThreshold(
		settings.blockedStalenessThresholdDays,
	);
	settings.processBehaviourChartBaselineStartDate = dayOrNull(
		settings.processBehaviourChartBaselineStartDate,
	);
	settings.processBehaviourChartBaselineEndDate = dayOrNull(
		settings.processBehaviourChartBaselineEndDate,
	);
	return settings;
};

/** How each level's answers become its models; the pairing of level and type is the compiler's to check. */
type PerLevel = {
	[L in UnitLevel]: (answer: SettingsByLevel[L]) => SettingsByLevel[L];
};

const settingsOfLevel: PerLevel = {
	[TEAM_LEVEL]: (answer) => {
		const settings = withBaseValues(answer);
		settings.throughputHistoryStartDate = new Date(
			settings.throughputHistoryStartDate,
		);
		settings.throughputHistoryEndDate = new Date(
			settings.throughputHistoryEndDate,
		);
		return settings;
	},
	[PORTFOLIO_LEVEL]: (answer) => withBaseValues(answer),
};

/** Reads and changes any unit through the one set of routes every level answers. */
export class UnitService extends BaseApiService implements IUnitService {
	private static readonly unitOfLevel: {
		[L in UnitLevel]: (answer: unknown) => UnitsByLevel[L] | null;
	} = {
		[TEAM_LEVEL]: (answer) => BaseApiService.deserializeTeam(answer),
		[PORTFOLIO_LEVEL]: (answer) => BaseApiService.deserializePortfolio(answer),
	};

	private static readonly listOfLevel: {
		[L in UnitLevel]: (answer: unknown[]) => UnitsByLevel[L][];
	} = {
		[TEAM_LEVEL]: (answer) =>
			answer
				.map((element) => BaseApiService.deserializeTeam(element))
				.filter((team): team is Team => team !== null),
		[PORTFOLIO_LEVEL]: (answer) =>
			answer.map((element) => BaseApiService.deserializePortfolio(element)),
	};

	listUnits<L extends UnitLevel>(level: L): Promise<UnitsByLevel[L][]> {
		return this.withErrorHandling(async () => {
			const endpoint = `/levels/${level}/units`;
			const response = await this.apiService.get<unknown[]>(endpoint);
			return UnitService.listOfLevel[level](
				BaseApiService.asArray(response.data, endpoint),
			);
		});
	}

	createUnit<L extends UnitLevel>(
		level: L,
		settings: SettingsByLevel[L],
	): Promise<SettingsByLevel[L]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<SettingsByLevel[L]>(
				`/levels/${level}/units`,
				settings,
			);
			return response.data;
		});
	}

	async getUnit<L extends UnitLevel>(
		level: L,
		unit: number,
	): Promise<UnitsByLevel[L] | null> {
		try {
			return await this.withErrorHandling(async () => {
				const response = await this.apiService.get<unknown>(
					addressOf(level, unit),
				);
				return UnitService.unitOfLevel[level](response.data);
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
	): Promise<SettingsByLevel[L]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<SettingsByLevel[L]>(
				`${addressOf(level, unit)}/settings`,
			);
			return settingsOfLevel[level](response.data);
		});
	}

	saveUnit<L extends UnitLevel>(
		level: L,
		settings: SettingsByLevel[L],
	): Promise<SettingsByLevel[L]> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.put<SettingsByLevel[L]>(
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
