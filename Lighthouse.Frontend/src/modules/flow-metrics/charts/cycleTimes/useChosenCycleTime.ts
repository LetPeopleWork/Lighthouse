import { useMemo, useRef } from "react";
import {
	fetchKeyStateOf,
	type WidgetStatus,
} from "../../../../pages/Common/MetricsView/widgetStatus";
import type { CycleTimeRead } from "../../reads/cycleTimeRead";
import type { DayRange } from "../../reads/metricRead";
import { useMetricRead } from "../../reads/useMetricRead";
import type { ChartUnit } from "../chartUnit";

type ChosenAnswer<V> = { readonly definitionId: number; readonly answer: V };

export type ChosenCycleTime<V> = {
	readonly status: WidgetStatus;
	/** What the chosen Cycle Time answered or, while it has not, what the one chosen before it did. */
	readonly shown: ChosenAnswer<V> | null;
	/** Null until the chosen Cycle Time answered for this range. */
	readonly current: V | null;
};

/** What a Cycle Time of the unit's own answers; nothing is asked while the default one, null, is chosen. */
export function useChosenCycleTime<V>(
	read: CycleTimeRead<V>,
	unit: ChartUnit,
	range: DayRange,
	definitionId: number | null,
): ChosenCycleTime<V> {
	const isChosen = definitionId !== null;
	const { answer, progress } = useMetricRead(
		read(definitionId),
		unit,
		range,
		isChosen,
	);
	const { status } = fetchKeyStateOf([progress], isChosen);

	const answered = useMemo(
		() => (isChosen && answer !== null ? { definitionId, answer } : null),
		[isChosen, definitionId, answer],
	);
	const lastShown = useRef<ChosenAnswer<V> | null>(null);
	if (!isChosen || status === "error") lastShown.current = null;
	else if (answered) lastShown.current = answered;

	return {
		status,
		shown: lastShown.current,
		current: isChosen && status === "ready" ? answer : null,
	};
}
