import { parseLocalDate } from "../utils/date/localDate";

/**
 * What a widget needs to know about one request: is it still on its way, did it fail, and which
 * answer its chart has meanwhile, if any.
 */
export type QueryProgress = {
	readonly isPending: boolean;
	readonly isError: boolean;
	readonly isPlaceholderData: boolean;
	readonly data: unknown;
};

/**
 * Every metrics request is asked fresh for the window on screen and forgotten once nothing shows
 * it: a dashboard answer is only true for the moment it was asked, so caching it, retrying it or
 * refetching it behind the reader's back would show numbers the reader did not ask for.
 */
export const metricsQueryOptions = {
	staleTime: 0,
	gcTime: 0,
	retry: false,
	refetchOnWindowFocus: false,
	refetchOnReconnect: false,
} as const;

export function dayOf(localDay: string): Date {
	const day = parseLocalDate(localDay);
	if (day === null) {
		throw new TypeError(`${localDay} is not a calendar day.`);
	}
	return day;
}

export type MetricsQuery<V> = {
	readonly progress: QueryProgress;
	/** The answer for the selected window or, while it has none, the previous window's answer. */
	readonly answer: V | null;
};
