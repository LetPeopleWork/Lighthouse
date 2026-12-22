import type { UseQueryResult } from "@tanstack/react-query";
import type { WorkItemsDialogStatus } from "./WorkItemsDialog";

const NO_ROWS: never[] = [];

export interface WorkItemsDialogRows<T> {
	readonly status: WorkItemsDialogStatus;
	readonly items: T[];
}

export interface WorkItemsDialogAnswer<T> {
	readonly status: WorkItemsDialogStatus;
	/** Null until the dialog is ready to show it. */
	readonly answer: T | null;
}

/**
 * What a dialog shows for the query behind it. While the query is still fetching, the dialog counts
 * as loading even if an earlier answer is in hand, so it never passes off an old answer as the
 * current one.
 */
export function dialogAnswerOf<T>(
	query: UseQueryResult<T>,
): WorkItemsDialogAnswer<T> {
	if (query.isError) {
		return { status: "error", answer: null };
	}
	if (query.isSuccess && !query.isFetching) {
		return { status: "ready", answer: query.data };
	}
	return { status: "loading", answer: null };
}

/** The same for a query whose answer is the rows themselves. */
export function dialogRowsOf<T>(
	query: UseQueryResult<T[]>,
): WorkItemsDialogRows<T> {
	const { status, answer } = dialogAnswerOf(query);
	return { status, items: answer ?? NO_ROWS };
}
