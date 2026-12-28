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
