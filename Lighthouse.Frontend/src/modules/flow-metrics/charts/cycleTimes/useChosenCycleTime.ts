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
	/**
	 * What the chosen Cycle Time answered or, while it has not, an older answer: its own for another range or unit, or
	 * that of the one chosen before it. Only for a chart that is dimmed while the status is not ready.
	 */
	readonly shown: ChosenAnswer<V> | null;
	/** The same, but never an answer for another range or unit, so it may stand on a chart that is not dimmed. */
	readonly held: V | null;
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

	const asked = `${unit.level}:${unit.number}:${range.from}:${range.to}`;
	const lastCurrent = useRef<{ asked: string; answer: V } | null>(null);
	if (!isChosen || status === "error") lastCurrent.current = null;
	else if (status === "ready" && answer !== null) {
		lastCurrent.current = { asked, answer };
	}

	return {
		status,
		shown: lastShown.current,
		held:
			lastCurrent.current?.asked === asked ? lastCurrent.current.answer : null,
		current: isChosen && status === "ready" ? answer : null,
	};
}
