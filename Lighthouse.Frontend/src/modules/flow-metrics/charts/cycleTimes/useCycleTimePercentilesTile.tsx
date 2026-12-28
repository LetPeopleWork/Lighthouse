import { useEffect } from "react";
import CycleTimePercentiles from "../../../../components/Common/Charts/CycleTimePercentiles";
import { computeCycleTimePercentilesRag } from "../../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import type { RagTerms } from "../../../../pages/Common/MetricsView/ragTypes";
import { useRagTerms } from "../../../../pages/Common/MetricsView/useRagTerms";
import {
	combineWidgetStatuses,
	fetchKeyStateOf,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import { closedItemsRead } from "../../reads/closedItemsRead";
import { cycleTimeComparisonRead } from "../../reads/cycleTimeComparisonRead";
import { cycleTimePercentilesRead } from "../../reads/cycleTimePercentilesRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";
import { closedCycleTimesOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { useChosenCycleTime } from "./useChosenCycleTime";

const readsOf = (definitionId?: number | null) =>
	[
		cycleTimePercentilesRead(definitionId),
		closedItemsRead(definitionId),
		cycleTimeComparisonRead(definitionId),
	] as const;

/** Those of the default Cycle Time, and those of the chosen one if there is one. */
export const cycleTimePercentilesTileReads = (definitionId: number | null) =>
	definitionId === null ? readsOf() : [...readsOf(), ...readsOf(definitionId)];

export type CycleTimePercentilesSettings = {
	/** Which Cycle Time the percentiles are of; without it only the default one is offered. */
	readonly percentilesOf?: {
		readonly definitionId: number | null;
		readonly onDefinitionChange: (definitionId: number | null) => void;
	};
};

/** What the tile shows of the chosen Cycle Time; it goes back to the default one when any of that fails. */
function useAnswersOfChosen(
	unit: ChartUnit,
	range: DayRange,
	definitionId: number | null,
	onDefinitionChange?: (definitionId: number | null) => void,
) {
	const percentiles = useChosenCycleTime(
		cycleTimePercentilesRead,
		unit,
		range,
		definitionId,
	);
	const items = useChosenCycleTime(closedItemsRead, unit, range, definitionId);
	const comparison = useChosenCycleTime(
		cycleTimeComparisonRead,
		unit,
		range,
		definitionId,
	);

	// The default numbers must never stand under the name of a Cycle Time that could not be loaded.
	const failed =
		combineWidgetStatuses([
			percentiles.status,
			items.status,
			comparison.status,
		]) === "error";
	useEffect(() => {
		if (failed) onDefinitionChange?.(null);
	}, [failed, onDefinitionChange]);

	return { percentiles, items, comparison };
}

/** The unit's expectation is about the default Cycle Time, so only that one is rated. */
const headerOf = (
	definitionId: number | null,
	unit: ChartUnit,
	closedItems: readonly { readonly cycleTime: number }[],
	terms: RagTerms,
) =>
	definitionId === null
		? computeCycleTimePercentilesRag(
				unit.sle ?? null,
				closedItems.map(({ cycleTime }) => cycleTime),
				terms,
			)
		: {
				ragStatus: "none" as const,
				tipText: `${terms.sle} applies to the Default ${terms.cycleTime}. Named ${terms.cycleTime}s have no ${terms.sle} target.`,
			};

export function useCycleTimePercentilesTile(
	unit: ChartUnit,
	range: DayRange,
	{ percentilesOf }: CycleTimePercentilesSettings = {},
): ChartView {
	const definitionId = percentilesOf?.definitionId ?? null;
	const onDefinitionChange = percentilesOf?.onDefinitionChange;
	const terms = useRagTerms();
	const [percentilesOfDefault, closedByDefault, comparisonOfDefault] =
		readsOf();
	const percentiles = useMetricRead(percentilesOfDefault, unit, range);
	const closed = useMetricRead(closedByDefault, unit, range);
	const comparison = useMetricRead(comparisonOfDefault, unit, range);
	const chosen = useAnswersOfChosen(
		unit,
		range,
		definitionId,
		onDefinitionChange,
	);

	const definitions = percentilesOf && unit.cycleTimeDefinitions;
	const definition = definitions?.find(({ id }) => id === definitionId);
	const closedItems = closedCycleTimesOf(unit, closed.answer, terms);
	const state = fetchKeyStateOf(
		[percentiles.progress, closed.progress, comparison.progress],
		true,
	);

	return {
		status: state.status,
		hasContentToDim: state.hasData,
		body: state.hasData && (
			<CycleTimePercentiles
				percentileValues={
					chosen.percentiles.shown?.answer ?? percentiles.answer ?? []
				}
				namedCycleTimeDefinitions={definitions}
				scopeDefinitionId={definitionId}
				onScopeChange={onDefinitionChange}
			/>
		),
		header: headerOf(definitionId, unit, closedItems.items, terms),
		trend: chosen.comparison.shown?.answer ?? comparison.answer ?? undefined,
		viewData: definition
			? {
					title: `${terms.workItems} that reached ${definition.endState}`,
					// Other items must not be listed under this title while its own are on their way.
					items: chosen.items.current ?? [],
					context: closedItems.context,
					ownerKind: closedItems.ownerKind,
					cycleTimeScope: definition.id,
					namedCycleTimeDefinitions: definitions,
				}
			: closedItems,
	};
}
