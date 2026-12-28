import { graphql } from "../../../generated";
import type {
	WithinSleVerdict as AnsweredVerdict,
	WithinSleQuery,
} from "../../../generated/graphql";
import type {
	IWithinSleInfo,
	WithinSleVerdict,
} from "../../../models/Metrics/WithinSleInfo";
import { metricRead } from "./metricRead";
import { trendOf } from "./metricTotal";

const verdicts: Record<AnsweredVerdict, WithinSleVerdict> = {
	NO_SLE: "NoSle",
	TOO_FEW: "TooFew",
	MEASURED: "Measured",
};

type AnsweredShare = NonNullable<
	WithinSleQuery["unit"]
>["flowMetrics"]["withinSle"];

// The server sends the days, the target and the share together with the verdict that needs them.
export const withinSleOf = ({
	verdict,
	comparison,
	...share
}: AnsweredShare): IWithinSleInfo =>
	({
		...share,
		verdict: verdicts[verdict],
		comparison: trendOf(comparison),
	}) as IWithinSleInfo;

export const withinSleRead = metricRead({
	name: "withinSle",
	document: graphql(`
		query WithinSle($level: Int!, $number: Int!, $from: LocalDate!, $to: LocalDate!) {
			unit(level: $level, number: $number) {
				flowMetrics(from: $from, to: $to) {
					withinSle {
						verdict
						closedCount
						withinCount
						slePercentile
						sleDays
						sharePercent
						minimumClosed
						comparison {
							...MetricComparisonFields
						}
					}
				}
			}
		}
	`),
	choices: {},
	answerOf: ({ withinSle }) => withinSleOf(withinSle),
	failureMessage: "Error fetching within SLE info:",
});
