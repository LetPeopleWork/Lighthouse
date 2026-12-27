import BarRunChart from "../../../../components/Common/Charts/BarRunChart";
import { dayOf } from "../../../../hooks/useMetricsQuery";
import { computeArrivalsRunChartRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { fetchKeyStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { startedItemsOf, startedTitle } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { useStartedAndClosed } from "../useStartedAndClosed";

export { startedAndClosedReads as arrivalsChartReads } from "../useStartedAndClosed";

export function useArrivalsChart(unit: ChartUnit, range: DayRange): ChartView {
	const { started, totals, terms, progress } = useStartedAndClosed(unit, range);
	const { status, hasData } = fetchKeyStateOf(progress, true);

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && started && (
			<BarRunChart
				title={startedTitle(unit)}
				startDate={dayOf(range.from)}
				chartData={started}
				displayTotal={true}
				dialogContext="arrivals"
				ownerKind={ownerKindOf(unit)}
			/>
		),
		header: computeArrivalsRunChartRag(
			started?.valuesPerDay() ?? [],
			started?.blackoutDayIndices ?? [],
			totals.started,
			totals.closed,
			unit.wipLimit,
			terms,
		),
		viewData: startedItemsOf(unit, started),
	};
}
