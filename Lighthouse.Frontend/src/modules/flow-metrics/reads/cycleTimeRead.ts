import { type MetricRead, metricRead, type RangeQuestion } from "./metricRead";

/** Which Cycle Time is asked for: nothing for the default one, which has no number to send. */
type CycleTimeChoice = { readonly definitionId?: number };

/** A question about one Cycle Time of a unit; asking for the same one twice gives the same read. */
export type CycleTimeRead<V> = (definitionId?: number | null) => MetricRead<V>;

export function cycleTimeRead<TMetrics, V>(
	question: Omit<RangeQuestion<TMetrics, CycleTimeChoice, V>, "choices">,
): CycleTimeRead<V> {
	const reads = new Map<number | null, MetricRead<V>>();
	return (definitionId = null) => {
		const known = reads.get(definitionId);
		if (known) return known;
		const read = metricRead({
			...question,
			choices: definitionId === null ? {} : { definitionId },
		});
		reads.set(definitionId, read);
		return read;
	};
}
