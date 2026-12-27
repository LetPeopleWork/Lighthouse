import type { WorkItemsDialogOwnerKind } from "../../../components/Common/WorkItemsDialog/workItemsDialogContexts";
import { metricsOwnerKeyOf } from "../../../hooks/metricsOwnerKey";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import type { UnitAsked } from "../reads/metricRead";

export type UnitKey = Pick<UnitAsked, "level" | "number">;

export type ChartUnitSettings = {
	/** What the unit calls its items. */
	readonly itemsWord: string;
	readonly hasThroughputFilter: boolean;
};

/** What the charts know about the unit they are drawn for. */
export type ChartUnit = UnitAsked &
	ChartUnitSettings & {
		/** Undefined while the unit sets no limit, which the ratings ask for. */
		readonly wipLimit: number | undefined;
	};

export const chartUnitOf = (
	entity: Pick<IFeatureOwner, "id" | "lastUpdated" | "systemWIPLimit">,
	level: number,
	{ itemsWord, hasThroughputFilter }: ChartUnitSettings,
): ChartUnit => {
	const { ownerId, ownerUpdatedAt } = metricsOwnerKeyOf(entity);
	return {
		level,
		number: ownerId,
		updatedAt: ownerUpdatedAt,
		itemsWord,
		hasThroughputFilter,
		wipLimit: entity.systemWIPLimit > 0 ? entity.systemWIPLimit : undefined,
	};
};

export const ownerKindOf = ({ level }: UnitKey): WorkItemsDialogOwnerKind =>
	level === TEAM_LEVEL ? "team" : "portfolio";
