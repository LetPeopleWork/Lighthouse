import type { UseQueryResult } from "@tanstack/react-query";
import { createContext, useContext } from "react";
import type { DayRange, MetricRead, UnitAsked } from "./metricRead";

/** Since when answers count for paper, or null on screen. */
export const PrintedSinceContext = createContext<number | null>(null);

export const usePrintedSince = (): number | null =>
	useContext(PrintedSinceContext);

/** How a read is asked: for the screen or, where answers count only since a moment, for paper. */
export const questionFor = <V>(
	read: MetricRead<V>,
	unit: UnitAsked,
	range: DayRange,
	isWanted: boolean,
	printedSince: number | null,
) => {
	if (printedSince !== null) {
		return { ...read.print(unit, range), enabled: isWanted };
	}
	const live = read.live(unit, range);
	return { ...live, enabled: isWanted ? live.enabled : (false as const) };
};

/** The query as it is, unless what it holds is from before answers count for paper: then it has not answered yet. */
export const answeredSince = <V>(
	query: UseQueryResult<V>,
	printedSince: number | null,
): UseQueryResult<V> => {
	if (printedSince === null || query.isPending) return query;
	const answeredAt = query.isError ? query.errorUpdatedAt : query.dataUpdatedAt;
	if (answeredAt >= printedSince) return query;
	return {
		...query,
		status: "pending",
		data: undefined,
		error: null,
		isPending: true,
		isSuccess: false,
		isError: false,
		isLoading: query.isFetching,
	} as UseQueryResult<V>;
};
