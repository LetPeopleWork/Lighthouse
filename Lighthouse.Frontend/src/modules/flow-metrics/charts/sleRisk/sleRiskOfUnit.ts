import type { ISleRisk } from "../../../../models/Metrics/SleRisk";
import type { DayRange, MetricRead } from "../../reads/metricRead";
import { sleRiskRead } from "../../reads/sleRiskRead";
import { useQuestionOnScreen } from "../../reads/useMetricRead";
import { type ChartUnit, hasSizedItems } from "../chartUnit";

const NO_RISK: ISleRisk[] = [];

/** Only a leaf unit has an SLE risk, so for an upper one nothing is asked beside the other reads of a chart. */
export const withSleRiskOf = (
	unit: ChartUnit,
	reads: readonly MetricRead<unknown>[],
): readonly MetricRead<unknown>[] =>
	hasSizedItems(unit) ? reads : [...reads, sleRiskRead];

/** The risk of the items for a chart that shows them with or without it, so it never waits for the answer. */
export function useSleRiskOfItems(
	unit: ChartUnit,
	range: DayRange,
): ISleRisk[] {
	const { data } = useQuestionOnScreen(
		sleRiskRead,
		unit,
		range,
		!hasSizedItems(unit),
	);
	return data ?? NO_RISK;
}
