import { createContext } from "react";
import type { AgingBackground } from "../../../hooks/useAgingBackground";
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
}

export const ChartSettingsContext = createContext<ChartSettings | null>(null);

/**
 * One choice a chart offers its reader. Without a way to change it there is no control to draw,
 * so a caller draws one only when it is handed a setter.
 */
export function useChartChoice<Member extends keyof ChartSettings, Setter>(
	_member: Member,
	own: readonly [Required<ChartSettings>[Member], Setter],
): readonly [Required<ChartSettings>[Member], Setter | undefined] {
	return own;
}
