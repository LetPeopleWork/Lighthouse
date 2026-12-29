import type { MetricsQuery } from "../../../hooks/metricsQuery";

type ForgivenRead<V> = MetricsQuery<V> & {
	/** Whether what stands in is shown, because the read has failed. */
	readonly isMissing: boolean;
};

/** A read a chart can do without: once it has failed the chart is drawn with what stands in, as if that were the answer. */
export const forgiven = <V>(
	query: MetricsQuery<V>,
	standIn: V,
): ForgivenRead<V> =>
	query.progress.isError
		? {
				answer: standIn,
				progress: {
					isPending: false,
					isError: false,
					isPlaceholderData: false,
					data: standIn,
				},
				isMissing: true,
			}
		: { ...query, isMissing: false };
