import type { QueryProgress } from "../../../hooks/useMetricsQuery";
import { computeStartedVsClosedRag } from "../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { useRagTerms } from "../../../pages/Common/MetricsView/useRagTerms";
import { arrivalsRead } from "../reads/arrivalsRead";
import type { DayRange } from "../reads/metricRead";
import { throughputRead } from "../reads/throughputRead";
import { useMetricRead } from "../reads/useMetricRead";
import type { ChartUnit } from "./chartUnit";

export const startedAndClosedReads = [arrivalsRead, throughputRead] as const;

/** What the unit started and closed, for every chart that weighs the two against each other. */
export function useStartedAndClosed(unit: ChartUnit, range: DayRange) {
	const terms = useRagTerms();
	const started = useMetricRead(arrivalsRead, unit, range);
	const closed = useMetricRead(throughputRead, unit, range);
	const totals = {
		started: started.answer?.total ?? 0,
		closed: closed.answer?.total ?? 0,
	};
	const progress: readonly QueryProgress[] = [
		started.progress,
		closed.progress,
	];

	return {
		terms,
		started: started.answer,
		closed: closed.answer,
		totals,
		rating: computeStartedVsClosedRag(
			totals.started,
			totals.closed,
			unit.wipLimit,
			terms,
		),
		progress,
	};
}
