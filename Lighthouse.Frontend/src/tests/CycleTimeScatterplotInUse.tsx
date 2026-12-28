import { type ComponentProps, useMemo, useState } from "react";
import CycleTimeScatterPlotChart, {
	type CycleTimeScatterplotSettings,
} from "../components/Common/Charts/CycleTimeScatterPlotChart";
import type { ICycleTimeOutliers } from "../models/Metrics/CycleTimeOutliers";
import type { IPercentileValue } from "../models/PercentileValue";
import type { IWorkItem } from "../models/WorkItem";

type InUseProps = Omit<
	ComponentProps<typeof CycleTimeScatterPlotChart>,
	keyof CycleTimeScatterplotSettings | "named" | "outliers"
> & {
	/** What each Cycle Time of the unit's own measured. */
	readonly itemsOf?: (definitionId: number) => IWorkItem[];
	readonly percentilesOf?: (definitionId: number) => IPercentileValue[];
	/** Which items are outliers for the default Cycle Time, null, or one of the unit's own. */
	readonly outliersOf?: (definitionId: number | null) => ICycleTimeOutliers;
};

/** The scatterplot with somebody who keeps its settings and hands it every answer at once. */
export const CycleTimeScatterplotInUse = ({
	itemsOf = () => [],
	percentilesOf = () => [],
	outliersOf,
	...chart
}: InUseProps) => {
	const [definitionId, setDefinitionId] = useState<number | null>(null);
	const [hideOutliers, setHideOutliers] = useState(true);
	const named = useMemo(
		() =>
			definitionId === null
				? null
				: {
						answer: { definitionId, items: itemsOf(definitionId) },
						status: "ready" as const,
						percentiles: percentilesOf(definitionId),
					},
		[definitionId, itemsOf, percentilesOf],
	);
	return (
		<CycleTimeScatterPlotChart
			{...chart}
			definitionId={definitionId}
			onDefinitionChange={setDefinitionId}
			hideOutliers={hideOutliers}
			onHideOutliersChange={setHideOutliers}
			named={named}
			outliers={outliersOf?.(definitionId)}
		/>
	);
};

/** Judges the items whose Cycle Time, the default one or one of the unit's own, is above a limit. */
export const outliersAbove =
	(limit: number, items: readonly IWorkItem[]) =>
	(definitionId: number | null): ICycleTimeOutliers => ({
		status: "Ready",
		upperNaturalProcessLimit: limit,
		outlierWorkItemIds: items
			.filter(
				(item) =>
					(definitionId === null
						? item.cycleTime
						: (item.namedCycleTimes?.find(
								(named) => named.definitionId === definitionId,
							)?.days ?? 0)) > limit,
			)
			.map((item) => item.id),
	});

export const noLimits = (): ICycleTimeOutliers => ({
	status: "NoLimits",
	upperNaturalProcessLimit: null,
	outlierWorkItemIds: [],
});
