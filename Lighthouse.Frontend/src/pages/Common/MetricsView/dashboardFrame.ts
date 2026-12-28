import type { ReactNode } from "react";
import {
	combineWidgetStatuses,
	type FetchKeyStates,
	type WidgetStatus,
	widgetHasData,
	widgetStatusFor,
} from "./widgetStatus";

// The aging chart lays its columns out from the Doing states. Drawn before they arrive, it would
// be an empty chart that reads as "nothing in progress".
export function columnsStatusOf(
	widgetKey: string,
	doingStatesStatus: WidgetStatus,
): WidgetStatus {
	return widgetKey === "aging" ? doingStatesStatus : "ready";
}

export function frameStateOf(
	widgetKey: string,
	fetchStates: FetchKeyStates,
	isCommitPending: boolean,
	columnsStatus: WidgetStatus,
) {
	return {
		status: combineWidgetStatuses([
			widgetStatusFor(widgetKey, fetchStates, isCommitPending),
			columnsStatus,
		]),
		hasContentToDim:
			columnsStatus === "ready" && widgetHasData(widgetKey, fetchStates),
	};
}

// Until a chart's data has arrived once, its frame shows the lone spinner rather than a chart
// drawn from empty defaults.
export function bodyOf(
	widgetKey: string,
	node: ReactNode,
	fetchStates: FetchKeyStates,
	columnsStatus: WidgetStatus,
): ReactNode {
	return columnsStatus === "ready" && widgetHasData(widgetKey, fetchStates)
		? node
		: null;
}
