import { graphql } from "../../../generated";
import type {
	WithinSleOrigin as AnsweredOrigin,
	WithinSleVerdict as AnsweredVerdict,
	WithinSleOverTimeQuery,
} from "../../../generated/graphql";
import type {
	IWithinSleDay,
	IWithinSleOverTime,
	WithinSleDayOrigin,
	WithinSleHorizon,
} from "../../../models/Metrics/WithinSleOverTime";
import { type MetricRead, metricRead } from "./metricRead";

const document = graphql(`
	query WithinSleOverTime(
		$level: Int!
		$number: Int!
		$from: LocalDate!
		$to: LocalDate!
		$horizon: Int!
	) {
		unit(level: $level, number: $number) {
			flowMetrics(from: $from, to: $to) {
				withinSleOverTime(horizon: $horizon) {
					currentSlePercentile
					currentSleDays
					minimumClosed
					days {
						recordedAt
						horizon
						closedCount
						withinCount
						slePercentile
						sleDays
						origin
						verdict
						sharePercent
					}
				}
			}
		}
	}
`);

const origins: Record<AnsweredOrigin, WithinSleDayOrigin> = {
	RECORDED: "Recorded",
	FILLED_IN: "FilledIn",
};

// A day is only ever recorded for a unit with an SLE, so it cannot say there is none.
const verdicts: Record<AnsweredVerdict, IWithinSleDay["verdict"]> = {
	NO_SLE: "TooFew",
	TOO_FEW: "TooFew",
	MEASURED: "Measured",
};

type AnsweredShares = NonNullable<
	WithinSleOverTimeQuery["unit"]
>["flowMetrics"]["withinSleOverTime"];

const sharesOf = ({
	days,
	...current
}: AnsweredShares): IWithinSleOverTime => ({
	...current,
	days: days.map(({ origin, verdict, ...day }) => ({
		...day,
		sharePercent: day.sharePercent ?? null,
		origin: origins[origin],
		verdict: verdicts[verdict],
	})),
});

const readOf = (horizon: WithinSleHorizon): MetricRead<IWithinSleOverTime> =>
	metricRead({
		name: "withinSleOverTime",
		document,
		choices: { horizon },
		answerOf: ({ withinSleOverTime }) => sharesOf(withinSleOverTime),
		failureMessage: "Error fetching the share within the SLE over time:",
	});

export const withinSleOverTimeReads: Record<
	WithinSleHorizon,
	MetricRead<IWithinSleOverTime>
> = { 30: readOf(30), 60: readOf(60), 90: readOf(90) };
