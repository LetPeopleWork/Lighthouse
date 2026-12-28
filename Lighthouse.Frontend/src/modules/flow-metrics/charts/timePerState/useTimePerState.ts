import { useMemo } from "react";
import { dialogRowsOf } from "../../../../components/Common/WorkItemsDialog/workItemsDialogRows";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange, UnitAsked } from "../../reads/metricRead";
import {
	timeInStateRead,
	timePerStateCandidatesRead,
	timePerStateRead,
} from "../../reads/timePerStateRead";
import { useMetricRead, useQuestionOnScreen } from "../../reads/useMetricRead";

export const everyState = timePerStateRead();

/**
 * A reader may narrow time per state to chosen items, to a Cycle Time of the unit's own, or by both at once. While
 * the narrowed answer is on its way, the answer for every item stays drawn, and the status says it is not the
 * current one. The rating stays that of every item.
 */
export function useNarrowedTimePerState(
	unit: UnitAsked,
	range: DayRange,
	itemIds: number[] | undefined,
	definitionId: number | null,
) {
	const narrowed = useMemo(
		() =>
			itemIds === undefined && definitionId === null
				? everyState
				: timePerStateRead({
						itemIds,
						definitionId: definitionId ?? undefined,
					}),
		[itemIds, definitionId],
	);
	const every = useMetricRead(everyState, unit, range);
	const chosen = useMetricRead(narrowed, unit, range);

	return {
		every: every.answer,
		displayed: chosen.answer ?? every.answer,
		status: fetchKeyStateOf([every.progress, chosen.progress], true).status,
	};
}

/** The items behind one bar. A list must never hold the rows of another range, so no earlier answer stands in. */
export function useItemsInState(
	unit: UnitAsked,
	range: DayRange,
	state: string | null,
	itemIds: number[] | undefined,
) {
	const query = useQuestionOnScreen(
		timeInStateRead(state ?? "", itemIds),
		unit,
		range,
		state !== null,
	);
	return dialogRowsOf(query);
}

/** The items the picker offers, asked for only once it is opened. A failure leaves the list empty. */
export function useTimePerStateCandidates(
	unit: UnitAsked,
	range: DayRange,
	isOpened: boolean,
) {
	return useQuestionOnScreen(timePerStateCandidatesRead, unit, range, isOpened);
}
