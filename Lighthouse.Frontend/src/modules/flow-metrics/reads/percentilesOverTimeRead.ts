import { graphql } from "../../../generated";
import type {
	OverTimePercentileMetric,
	PercentilesOverTimeQuery,
} from "../../../generated/graphql";
import type { PercentilesSelection } from "../../../models/Metrics/PercentilesOverTimeSnapshot";
import { type MetricRead, metricRead } from "./metricRead";

const document = graphql(`
	query PercentilesOverTime(
		$level: Int!
		$number: Int!
		$from: LocalDate!
		$to: LocalDate!
		$metric: OverTimePercentileMetric!
		$horizon: Int
	) {
		unit(level: $level, number: $number) {
			flowMetrics(from: $from, to: $to) {
				percentilesOverTime(metric: $metric, horizon: $horizon) {
					recordedAt
					p50
					p70
					p85
					p95
				}
			}
		}
	}
`);

export type RecordedPercentiles = NonNullable<
	PercentilesOverTimeQuery["unit"]
>["flowMetrics"]["percentilesOverTime"][number];

const readOf = (
	metric: OverTimePercentileMetric,
	horizon: number | null,
): MetricRead<readonly RecordedPercentiles[]> =>
	metricRead({
		name: "percentilesOverTime",
		document,
		choices: { metric, horizon },
		answerOf: ({ percentilesOverTime }) => percentilesOverTime,
		failureMessage: "Error fetching percentiles over time:",
	});

/** The age is as of each day, so it has no horizon. */
export const percentilesOverTimeReads: Record<
	PercentilesSelection,
	MetricRead<readonly RecordedPercentiles[]>
> = {
	age: readOf("WORK_ITEM_AGE", null),
	30: readOf("CYCLE_TIME", 30),
	60: readOf("CYCLE_TIME", 60),
	90: readOf("CYCLE_TIME", 90),
};
