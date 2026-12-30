import { createContext, useContext, useState } from "react";
import type { AgingBackground } from "../../../hooks/useAgingBackground";
import type { PercentilesSelection } from "../../../models/Metrics/PercentilesOverTimeSnapshot";
import type { ProcessBehaviorMetricType } from "../../../models/Metrics/ProcessBehaviorSnapshot";
import type { WithinSleHorizon } from "../../../models/Metrics/WithinSleOverTime";
import type { StateCategory } from "../../../models/WorkItem";

export type PercentileSource = "cycleTime" | "workItemAge";

export type ChartMode = "cycleTime" | "estimation" | "closedDate";

/** What a chart is told to show, in the shape the chart itself holds it. An absent member is not set. */
export interface ChartSettings {
	readonly sleLine?: boolean;
	readonly percentileLines?: Readonly<Record<number, boolean>>;
	readonly hideOutliers?: boolean;
	readonly namedCycleTime?: number | null;
	readonly ageLinesFrom?: PercentileSource;
	readonly background?: AgingBackground;
	readonly sizeAgainst?: ChartMode;
	readonly states?: Readonly<Record<StateCategory, boolean>>;
	readonly filtered?: boolean;
	readonly wipLimitLine?: boolean;
	readonly trendLine?: boolean;
	readonly percentilesOf?: PercentilesSelection;
	readonly horizonDays?: WithinSleHorizon;
	readonly metric?: ProcessBehaviorMetricType;
}

/** What a chart shows before anyone chooses, on the Metrics tab and in a report that says nothing about it. */
export const AT_FIRST: Readonly<{
	sleLineOnScatterplot: boolean;
	sleLineOnAging: boolean;
	hideOutliers: boolean;
	states: Readonly<Record<StateCategory, boolean>>;
}> = {
	sleLineOnScatterplot: true,
	sleLineOnAging: false,
	hideOutliers: true,
	states: { ToDo: false, Doing: false, Done: true, Unknown: false },
};

export const ChartSettingsContext = createContext<ChartSettings | null>(null);

// The one choice a chart may start with that is not its own: the reader's browser remembers a background.
const ALWAYS_FRESH: Partial<Required<ChartSettings>> = { background: "off" };

/**
 * One choice a chart offers its reader. Without a way to change it there is no control to draw,
 * so a caller draws one only when it is handed a setter.
 */
export function useChartChoice<Member extends keyof ChartSettings, Setter>(
	member: Member,
	own: readonly [Required<ChartSettings>[Member], Setter],
): readonly [Required<ChartSettings>[Member], Setter | undefined] {
	const told = useContext(ChartSettingsContext);
	if (told === null) return own;
	// Nothing can change the chart's own state without a setter, so it is what a new chart starts with.
	const value = told[member] ?? ALWAYS_FRESH[member] ?? own[0];
	return [value as Required<ChartSettings>[Member], undefined];
}

/** A choice the chart keeps itself, starting with what it shows before anyone chooses. */
export function useChartState<Member extends keyof ChartSettings>(
	member: Member,
	atFirst: Required<ChartSettings>[Member],
) {
	const [own, setOwn] = useState(atFirst);
	return useChartChoice(member, [own, setOwn]);
}

/** A switch of a chart that no setting covers: it is the reader's on the Metrics tab, and nobody's in a report. */
export function useOwnToggle<Key>(
	toggle: (key: Key) => void,
): (key: Key) => (() => void) | undefined {
	const isToldWhatToShow = useContext(ChartSettingsContext) !== null;
	return (key) => (isToldWhatToShow ? undefined : () => toggle(key));
}
