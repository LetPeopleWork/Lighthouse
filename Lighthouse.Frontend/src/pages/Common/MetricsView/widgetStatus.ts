import type { QueryProgress } from "../../../hooks/useMetricsQuery";
import {
	combineWidgetStatuses,
	type WidgetStatus,
} from "../../../hooks/useReportWidgetStatus";

export {
	type ChartReport,
	combineWidgetStatuses,
	useReportWidgetStatus,
	type WidgetStatus,
	WidgetStatusReporterContext,
} from "../../../hooks/useReportWidgetStatus";

export type FetchKeyState = {
	readonly status: WidgetStatus;
	/** True once every query has answered some window, so there is an older chart to dim. */
	readonly hasData: boolean;
};

const notAskedFor: FetchKeyState = { status: "ready", hasData: true };

/** Where a view's one query stands; a refetch reads as loading even after an earlier failure. */
export function queryStatusOf(
	isFetching: boolean,
	isError: boolean,
): WidgetStatus {
	if (isFetching) return "loading";
	return isError ? "error" : "ready";
}

function isBehind(query: QueryProgress): boolean {
	return query.isPending || query.isPlaceholderData;
}

// A failed request can still hold the answer its chart last drew. Keeping that chart mounted
// behind the could-not-load note is what lets it come back with the settings the reader made in it.
function holdsAnAnswer(query: QueryProgress): boolean {
	return query.data !== undefined;
}

function statusOfOne(query: QueryProgress): WidgetStatus {
	if (query.isError) return "error";
	if (isBehind(query)) return "loading";
	return "ready";
}

function statusOf(queries: readonly QueryProgress[]): WidgetStatus {
	return combineWidgetStatuses(queries.map(statusOfOne));
}

// A query on placeholder data is still loading: it shows the previous window's answer while the
// selected window has none yet, and that answer is the older picture a chart dims.
export function fetchKeyStateOf(
	queries: readonly QueryProgress[],
	applicable: boolean,
): FetchKeyState {
	if (!applicable) return notAskedFor;
	return { status: statusOf(queries), hasData: queries.every(holdsAnAnswer) };
}
