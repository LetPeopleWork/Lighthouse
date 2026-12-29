import type { WorkItemsDialogOwnerKind } from "../../../components/Common/WorkItemsDialog/workItemsDialogContexts";
import { metricsOwnerKeyOf } from "../../../hooks/metricsOwnerKey";
import type { IStateMapping } from "../../../models/Common/StateMapping";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { IPercentileValue } from "../../../models/PercentileValue";
import type { UnitAsked } from "../reads/metricRead";

export type UnitKey = Pick<UnitAsked, "level" | "number">;

/** A unit on the lowest level has nothing below its items, so its items have no size. */
export const hasSizedItems = (unit: Pick<UnitAsked, "level">) =>
	unit.level !== TEAM_LEVEL;

export type ChartUnitSettings = {
	/** What the unit calls its items. */
	readonly itemsWord: string;
	readonly hasThroughputFilter: boolean;
	/** How many Features the unit means to work on at once; only the lowest level says so. */
	readonly featureWip?: number;
	/** The columns in which the unit's items are being worked on. */
	readonly doingStates?: readonly string[];
	/** The columns in which the unit's items are waiting. */
	readonly waitStates?: readonly string[];
	readonly stateMappings?: IStateMapping[];
	/** Whether the unit says what makes an item blocked. */
	readonly hasBlockedConfig?: boolean;
	readonly blockedStalenessThresholdDays?: number;
	/** Whether the unit says when an item counts as stale. */
	readonly hasStaleConfig?: boolean;
	/** Whether the unit says where the estimates of its items come from. */
	readonly hasEstimates?: boolean;
	/** The Cycle Times of the unit's own that a reader may choose. */
	readonly cycleTimeDefinitions?: INamedCycleTimeDefinition[];
};

const NO_CYCLE_TIMES: INamedCycleTimeDefinition[] = [];

/** Choosing a Cycle Time of the unit's own takes a premium licence. */
export const offeredCycleTimes = (
	definitions: INamedCycleTimeDefinition[] | undefined,
	isPremium: boolean,
): INamedCycleTimeDefinition[] =>
	isPremium && definitions ? definitions : NO_CYCLE_TIMES;

/** What the charts know about the unit they are drawn for. */
export type ChartUnit = UnitAsked &
	ChartUnitSettings & {
		/** Undefined while the unit sets no limit, which the ratings ask for. */
		readonly wipLimit: number | undefined;
		/** The days of the unit's Service Level Expectation, whether or not it names a probability. */
		readonly sleRangeInDays?: number;
		/** Null unless the unit publishes both the days and the probability. */
		readonly sle?: IPercentileValue | null;
	};

/** What a read is asked about: the unit, and when its data last changed. */
export const unitAskedOf = (
	entity: Pick<IFeatureOwner, "id" | "lastUpdated">,
	level: number,
): UnitAsked => {
	const { ownerId, ownerUpdatedAt } = metricsOwnerKeyOf(entity);
	return { level, number: ownerId, updatedAt: ownerUpdatedAt };
};

export const chartUnitOf = (
	entity: Pick<IFeatureOwner, "id" | "lastUpdated" | "systemWIPLimit"> &
		Partial<
			Pick<
				IFeatureOwner,
				"serviceLevelExpectationProbability" | "serviceLevelExpectationRange"
			>
		>,
	level: number,
	settings: ChartUnitSettings,
): ChartUnit => {
	const days = entity.serviceLevelExpectationRange ?? 0;
	const probability = entity.serviceLevelExpectationProbability ?? 0;
	return {
		...settings,
		...unitAskedOf(entity, level),
		sleRangeInDays: days > 0 ? days : undefined,
		sle:
			days > 0 && probability > 0
				? { percentile: probability, value: days }
				: null,
		wipLimit: entity.systemWIPLimit > 0 ? entity.systemWIPLimit : undefined,
	};
};

export const ownerKindOf = ({ level }: UnitKey): WorkItemsDialogOwnerKind =>
	level === TEAM_LEVEL ? "team" : "portfolio";

/** Whether the unit says after how long an item is stale; without that none is. */
export const hasStaleConfigOf = (settings: {
	readonly stalenessThresholdDays?: number;
	readonly blockedStalenessThresholdDays?: number;
}): boolean =>
	(settings.stalenessThresholdDays ?? 0) > 0 ||
	(settings.blockedStalenessThresholdDays ?? 0) > 0;
