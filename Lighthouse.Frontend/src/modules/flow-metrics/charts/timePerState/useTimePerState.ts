import { useQuery } from "@tanstack/react-query";
import { useMemo } from "react";
import { dialogRowsOf } from "../../../../components/Common/WorkItemsDialog/workItemsDialogRows";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange, UnitAsked } from "../../reads/metricRead";
import {
	timeInStateRead,
	timePerStateCandidatesRead,
	timePerStateRead,
} from "../../reads/timePerStateRead";
import { useMetricRead } from "../../reads/useMetricRead";

export const everyState = timePerStateRead();

/**
 * Time per state narrowed to chosen items or a Cycle Time of the unit's own. While the narrowed answer is on its
 * way, the answer for every item stays drawn, and the status says it is not the current one.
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

/**
 * The items behind one bar. It does not go through useMetricRead: that one shows the previous answer while the
 * next is on its way, and a list must never hold the rows of another range.
 */
export function useItemsInState(
	unit: UnitAsked,
	range: DayRange,
	state: string | null,
	itemIds: number[] | undefined,
) {
	const live = timeInStateRead(state ?? "", itemIds).live(unit, range);
	const query = useQuery({
		...live,
		enabled: state === null ? false : live.enabled,
	});
	return dialogRowsOf(query);
}

/** The items the picker offers, asked for only once it is opened. A failure leaves the list empty. */
export function useTimePerStateCandidates(
	unit: UnitAsked,
	range: DayRange,
	isOpened: boolean,
) {
	const live = timePerStateCandidatesRead.live(unit, range);
	return useQuery({ ...live, enabled: isOpened ? live.enabled : false });
}
