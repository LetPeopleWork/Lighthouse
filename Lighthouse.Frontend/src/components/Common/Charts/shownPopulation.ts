import type { WidgetStatus } from "../../../hooks/useReportWidgetStatus";
import type { INamedCycleTimeDefinition } from "../../../models/Metrics/NamedCycleTime";
import type { IWorkItem } from "../../../models/WorkItem";
import {
	type CycleTimeMeasure,
	DefaultCycleTimeMeasure,
	NamedCycleTimeMeasure,
} from "./cycleTimeMeasure";

/** The Work Items one named Cycle Time measured, tagged with that definition. */
export interface NamedPopulation {
	readonly definitionId: number;
	readonly items: IWorkItem[];
}

export interface NamedPopulationState {
	/** The answer to show: the selected definition's, or while it loads the one shown before it. */
	readonly answer: NamedPopulation | null;
	readonly status: WidgetStatus;
}

const DEFAULT_MEASURE = new DefaultCycleTimeMeasure();

interface ShownPopulation {
	readonly measure: CycleTimeMeasure;
	readonly items: readonly IWorkItem[];
}

/**
 * What the chart plots: the default Cycle Time's closed Work Items, or a named measure's own
 * population. While a named answer is on its way the previous dots stay, for the frame to dim; after
 * a failure none are shown as if they were the answer.
 */
export function shownPopulation(
	defaultItems: readonly IWorkItem[],
	definitions: readonly INamedCycleTimeDefinition[],
	named: NamedPopulationState | null,
): ShownPopulation {
	if (named?.status === "error") {
		return { measure: DEFAULT_MEASURE, items: [] };
	}
	const answer = named?.answer;
	const definition =
		answer &&
		definitions.find((candidate) => candidate.id === answer.definitionId);
	if (!answer || !definition) {
		return { measure: DEFAULT_MEASURE, items: defaultItems };
	}
	return {
		measure: new NamedCycleTimeMeasure(definition),
		items: answer.items,
	};
}
