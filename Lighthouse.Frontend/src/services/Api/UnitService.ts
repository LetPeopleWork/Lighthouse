import type { IBaseSettings } from "../../models/Common/BaseSettings";
import { parseBlockedStalenessThreshold } from "../../models/Common/BaseSettings";
import { TEAM_LEVEL } from "../../models/Mapping/UnitLevel";
import type { Portfolio } from "../../models/Portfolio/Portfolio";
import type { IPortfolioSettings } from "../../models/Portfolio/PortfolioSettings";
import type { IPortfolioSize } from "../../models/Portfolio/PortfolioSize";
import type { Team } from "../../models/Team/Team";
import type { ITeamSettings } from "../../models/Team/TeamSettings";
import { ApiError } from "./ApiError";
import { BaseApiService } from "./BaseApiService";

/** What a level holds: a leaf unit on the Teams level, an upper unit on any level above it, either when the level is not known. */
type HeldOn<L extends number, Leaf, Upper> = number extends L
	? Leaf | Upper
	: L extends typeof TEAM_LEVEL
		? Leaf
		: Upper;

export type UnitOfLevel<L extends number> = HeldOn<L, Team, Portfolio>;
export type UnitSettingsOfLevel<L extends number> = HeldOn<
	L,
	ITeamSettings,
	IPortfolioSettings
>;

export interface IUnitService {
	/** Every unit of a level the caller may read. */
	listUnits<L extends number>(level: L): Promise<UnitOfLevel<L>[]>;
	createUnit<L extends number>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<UnitSettingsOfLevel<L>>;
	/** Whether the settings would be accepted for a unit on this level, saving nothing; the item types are checked against the ones the level lists. */
	validateUnit<L extends number>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<boolean>;
	/** The unit, or nothing when it is not there or the caller may not read it. */
	getUnit<L extends number>(
		level: L,
		unit: number,
	): Promise<UnitOfLevel<L> | null>;
	getUnitSettings<L extends number>(
		level: L,
		unit: number,
	): Promise<UnitSettingsOfLevel<L>>;
	saveUnit<L extends number>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<UnitSettingsOfLevel<L>>;
	/** How many Features an upper unit held after its last update. */
	getUnitSize(level: number, unit: number): Promise<IPortfolioSize>;
	refreshUnit(level: number, unit: number): Promise<void>;
	deleteUnit(level: number, unit: number): Promise<void>;
}

const addressOf = (level: number, unit: number): string =>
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

/** A leaf unit's settings also carry the dates of its throughput history. */
const leafSettings = (answer: ITeamSettings): ITeamSettings => {
	const settings = withBaseValues(answer);
	settings.throughputHistoryStartDate = new Date(
		settings.throughputHistoryStartDate,
	);
	settings.throughputHistoryEndDate = new Date(
		settings.throughputHistoryEndDate,
	);
	return settings;
};

/** How a level's answer becomes its settings: the leaf unit's on the Teams level, an upper unit's on any level above. */
const settingsOfLevel = <L extends number>(
	level: L,
	answer: UnitSettingsOfLevel<L>,
): UnitSettingsOfLevel<L> =>
	(level === TEAM_LEVEL
		? leafSettings(answer as ITeamSettings)
		: withBaseValues(answer as IPortfolioSettings)) as UnitSettingsOfLevel<L>;

/** Reads and changes any unit through the one set of routes every level answers. */
export class UnitService extends BaseApiService implements IUnitService {
	private static unitOfLevel<L extends number>(
		level: L,
		answer: unknown,
	): UnitOfLevel<L> | null {
		return (
			level === TEAM_LEVEL
				? BaseApiService.deserializeTeam(answer)
				: BaseApiService.deserializePortfolio(answer)
		) as UnitOfLevel<L> | null;
	}

	private static listOfLevel<L extends number>(
		level: L,
		answer: unknown[],
	): UnitOfLevel<L>[] {
		if (level === TEAM_LEVEL) {
			return answer
				.map((element) => BaseApiService.deserializeTeam(element))
				.filter((team): team is Team => team !== null) as UnitOfLevel<L>[];
		}

		return answer.map((element) =>
			BaseApiService.deserializePortfolio(element),
		) as UnitOfLevel<L>[];
	}

	listUnits<L extends number>(level: L): Promise<UnitOfLevel<L>[]> {
		return this.withErrorHandling(async () => {
			const endpoint = `/levels/${level}/units`;
			const response = await this.apiService.get<unknown[]>(endpoint);
			return UnitService.listOfLevel(
				level,
				BaseApiService.asArray(response.data, endpoint),
			);
		});
	}

	createUnit<L extends number>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<UnitSettingsOfLevel<L>> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<UnitSettingsOfLevel<L>>(
				`/levels/${level}/units`,
				settings,
			);
			return response.data;
		});
	}

	validateUnit<L extends number>(
		level: L,
		settings: UnitSettingsOfLevel<L>,
	): Promise<boolean> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.post<
				boolean | { isValid?: boolean }
			>(`/levels/${level}/units/validate`, settings);

			if (typeof response.data === "boolean") {
				return response.data;
			}

			return response.data.isValid === true;
		});
	}

	async getUnit<L extends number>(
		level: L,
		unit: number,
	): Promise<UnitOfLevel<L> | null> {
		try {
			return await this.withErrorHandling(async () => {
				const response = await this.apiService.get<unknown>(
					addressOf(level, unit),
				);
				return UnitService.unitOfLevel(level, response.data);
			});
		} catch (error) {
			if (error instanceof ApiError && error.code === 404) {
				return null;
			}

			throw error;
		}
	}

	getUnitSettings<L extends number>(
		level: L,
		unit: number,
	): Promise<UnitSettingsOfLevel<L>> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<UnitSettingsOfLevel<L>>(
				`${addressOf(level, unit)}/settings`,
			);
			return settingsOfLevel(level, response.data);
		});
	}

	saveUnit<L extends number>(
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

	getUnitSize(level: number, unit: number): Promise<IPortfolioSize> {
		return this.withErrorHandling(async () => {
			const response = await this.apiService.get<IPortfolioSize>(
				`${addressOf(level, unit)}/size`,
			);
			return response.data;
		});
	}

	async refreshUnit(level: number, unit: number): Promise<void> {
		await this.withErrorHandling(async () => {
			await this.apiService.post<void>(`${addressOf(level, unit)}/refresh`);
		});
	}

	deleteUnit(level: number, unit: number): Promise<void> {
		return this.withErrorHandling(async () => {
			await this.apiService.delete<void>(addressOf(level, unit));
		});
	}
}
