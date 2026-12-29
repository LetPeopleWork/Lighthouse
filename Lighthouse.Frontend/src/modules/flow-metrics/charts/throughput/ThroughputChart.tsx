import { useState } from "react";
import { useChartChoice } from "../../../../components/Common/Charts/chartSettings";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { StandAlone } from "../StandAlone";
import type { ChartView, StandAloneChartProps } from "../standAloneChart";
import { useForecastFilterStillThere } from "../useLostSource";
import { useThroughputChart } from "./useThroughputChart";

/** The chart with its own choice of what the forecast filter lets through. */
export function useThroughputWithFilter(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [filtered, setFiltered] = useChartChoice("filtered", useState(false));
	const view = useThroughputChart(unit, range, {
		filtered,
		onFilteredChange: setFiltered,
	});
	return useForecastFilterStillThere(
		view,
		filtered && setFiltered === undefined,
		unit,
	);
}

/** The throughput of a unit in a range, for any page. */
const ThroughputChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="throughput"
		useChart={useThroughputWithFilter}
	/>
);

export default ThroughputChart;
