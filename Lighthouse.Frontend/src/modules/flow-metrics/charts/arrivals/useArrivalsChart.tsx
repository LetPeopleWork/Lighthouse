import BarRunChart from "../../../../components/Common/Charts/BarRunChart";
import { dayOf } from "../../../../hooks/metricsQuery";
import { useChartHeading } from "../../../../hooks/useChartHeading";
import { computeArrivalsRunChartRag } from "../../../../pages/Common/MetricsView/ragRulesVolumeAndFlow";
import { queriesStateOf } from "../../../../pages/Common/MetricsView/widgetStatus";
import type { DayRange } from "../../reads/metricRead";
import { type ChartUnit, ownerKindOf } from "../chartUnit";
import { startedItemsOf } from "../itemLists";
import type { ChartView } from "../standAloneChart";
import { useStartedAndClosed } from "../useStartedAndClosed";

export { startedAndClosedReads as arrivalsChartReads } from "../useStartedAndClosed";

export function useArrivalsChart(unit: ChartUnit, range: DayRange): ChartView {
	const heading = useChartHeading("arrivals", unit.itemsWord);
	const { started, totals, terms, progress } = useStartedAndClosed(unit, range);
	const { status, hasData } = queriesStateOf(progress, true);

	return {
		status,
		hasContentToDim: hasData,
		body: hasData && started && (
			<BarRunChart
				title={heading}
				startDate={dayOf(range.from)}
				chartData={started}
				displayTotal={true}
				totalItemsWord={unit.itemsWord}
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
