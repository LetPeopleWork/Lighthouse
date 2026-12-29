import type { ISleRisk } from "../../../../models/Metrics/SleRisk";
import type { WidgetStatus } from "../../../../pages/Common/MetricsView/widgetStatus";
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

/** The risk of the items a chart shows. Its status is never a failure: items without their risk are still worth showing, and it says apart when the risk is missing. */
export function useSleRiskOfItems(
	unit: ChartUnit,
	range: DayRange,
): {
	readonly sleRiskValues: ISleRisk[];
	readonly riskStatus: WidgetStatus;
	readonly isRiskMissing: boolean;
} {
	const { data, isLoading, isError } = useQuestionOnScreen(
		sleRiskRead,
		unit,
		range,
		!hasSizedItems(unit),
	);
	return {
		sleRiskValues: data ?? NO_RISK,
		riskStatus: isLoading ? "loading" : "ready",
		isRiskMissing: isError,
	};
}
