import { useQuery } from "@tanstack/react-query";
import type { MetricsQuery } from "../../../hooks/useMetricsQuery";
import { useLastAnswers } from "./lastAnswers";
import type { DayRange, MetricRead, UnitAsked } from "./metricRead";

/**
 * The answer of a read for exactly what is asked, and nothing while that is on its way. For what must never
 * hold an earlier answer, such as a list of items somebody opens.
 */
export function useQuestionOnScreen<V>(
	read: MetricRead<V>,
	unit: UnitAsked,
	range: DayRange,
	isWanted: boolean,
) {
	const question = read.live(unit, range);
	return useQuery<V>({
		...question,
		enabled: isWanted ? question.enabled : false,
	});
}

/** The answer of a read for the unit and range on screen or, while it has none, the latest one there was. */
export function useMetricRead<V>(
	read: MetricRead<V>,
	unit: UnitAsked,
	range: DayRange,
	isWanted = true,
): MetricsQuery<V> {
	const lastAnswers = useLastAnswers();
	const query = useQuestionOnScreen(read, unit, range, isWanted);

	const hasAnswered = query.isSuccess;
	if (hasAnswered) {
		lastAnswers.record(read, unit, query.data);
	}
	// A failure keeps the answer last drawn for this unit, so the chart stays mounted out of sight behind
	// the could-not-load note and comes back with whatever the reader set inside it.
	const older = query.isError
		? lastAnswers.of(read, unit)
		: lastAnswers.ofAnyUnit(read);
	const data = hasAnswered ? query.data : older;

	return {
		progress: {
			isPending: query.isPending,
			isError: query.isError,
			isPlaceholderData: query.isPending && data !== undefined,
			data,
		},
		answer: data ?? null,
	};
}
