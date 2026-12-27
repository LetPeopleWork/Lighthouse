import { useState } from "react";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { StandAlone } from "../StandAlone";
import type { ChartView, StandAloneChartProps } from "../standAloneChart";
import { useThroughputChart } from "./useThroughputChart";

/** The chart with its own choice of what the forecast filter lets through. */
export function useThroughputWithFilter(
	unit: ChartUnit,
	range: DayRange,
): ChartView {
	const [filtered, setFiltered] = useState(false);
	return useThroughputChart(unit, range, {
		filtered,
		onFilteredChange: setFiltered,
	});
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
