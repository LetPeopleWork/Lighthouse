import { createContext, useContext, useState } from "react";
import type { ProcessBehaviourMetric } from "../../../../generated/graphql";
import type { DayRange } from "../../reads/metricRead";
import type { ChartUnit } from "../chartUnit";
import { StandAlone } from "../StandAlone";
import type { StandAloneChartProps } from "../standAloneChart";
import { useProcessBehaviourChart } from "./useProcessBehaviourChart";

const widgetKeys: Record<ProcessBehaviourMetric, string> = {
	THROUGHPUT: "throughputPbc",
	ARRIVALS: "arrivalsPbc",
	WORK_IN_PROGRESS: "wipPbc",
	TOTAL_WORK_ITEM_AGE: "totalWorkItemAgePbc",
	CYCLE_TIME: "cycleTimePbc",
	FEATURE_SIZE: "featureSizePbc",
};

const MetricAsked = createContext<ProcessBehaviourMetric>("THROUGHPUT");

/** The chart with its own choice of what the forecast filter lets through. */
function useChartOfMetricAsked(unit: ChartUnit, range: DayRange) {
	const metric = useContext(MetricAsked);
	const [filtered, setFiltered] = useState(false);
	return useProcessBehaviourChart(unit, range, {
		metric,
		filtered,
		onFilteredChange: setFiltered,
	});
}

/** How one metric of a unit behaved in a range, for any page. */
const ProcessBehaviourChart = ({
	metric,
	...props
}: StandAloneChartProps & { readonly metric: ProcessBehaviourMetric }) => (
	<MetricAsked.Provider value={metric}>
		<StandAlone
			{...props}
			widgetKey={widgetKeys[metric]}
			useChart={useChartOfMetricAsked}
		/>
	</MetricAsked.Provider>
);

export default ProcessBehaviourChart;
