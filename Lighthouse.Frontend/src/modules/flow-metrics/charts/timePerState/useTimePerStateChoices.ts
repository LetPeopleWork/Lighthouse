import { useState } from "react";
import { metricsOwnerKeyOf } from "../../../../hooks/metricsOwnerKey";
import type { IFeature } from "../../../../models/Feature";
import type { IFeatureOwner } from "../../../../models/IFeatureOwner";
import type { IWorkItem } from "../../../../models/WorkItem";
import type { IMetricsService } from "../../../../services/Api/MetricsService";
import {
	useCumulativeStateTimeCandidates,
	useScopeChoice,
} from "./useCumulativeStateTimeChoices";
import { useStateDrillDown } from "./useStateDrillDown";

type Request<T extends IWorkItem | IFeature> = {
	readonly metricsService: IMetricsService<T>;
	readonly ownerType: "team" | "portfolio";
	readonly entity: IFeatureOwner;
	readonly startDate: Date;
	readonly endDate: Date;
	readonly selectedQuestion: string;
};

/** What a reader chooses on the time per state chart, and what it opens. */
export function useTimePerStateChoices<T extends IWorkItem | IFeature>({
	metricsService,
	ownerType,
	entity,
	startDate,
	endDate,
	selectedQuestion,
}: Request<T>) {
	const [selectedItemIds, setSelectedItemIds] = useState<number[]>([]);
	const { scopeDefinitionId, chooseScope } = useScopeChoice(selectedQuestion);
	const picker = useCumulativeStateTimeCandidates({
		metricsService,
		ownerType,
		owner: metricsOwnerKeyOf(entity),
		startDate,
		endDate,
		selectedQuestion,
	});
	const drillDown = useStateDrillDown<T, IFeatureOwner>({
		metricsService,
		ownerType,
		entity,
		startDate,
		endDate,
		selectedItemIds,
	});

	return {
		selectedItemIds,
		setSelectedItemIds,
		scopeDefinitionId,
		chooseScope,
		picker,
		drillDown,
	};
}
