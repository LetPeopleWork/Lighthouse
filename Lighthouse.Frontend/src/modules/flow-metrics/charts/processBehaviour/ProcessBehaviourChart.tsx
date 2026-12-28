import type { ProcessBehaviourMetric } from "../../../../generated/graphql";
import { StandAlone } from "../StandAlone";
import type { StandAloneChartProps } from "../standAloneChart";
import { processBehaviourWidgets } from "./useProcessBehaviourChart";

/** How one metric of a unit behaved in a range, for any page. */
const ProcessBehaviourChart = ({
	metric,
	...props
}: StandAloneChartProps & { readonly metric: ProcessBehaviourMetric }) => {
	const { widgetKey, useChart } = processBehaviourWidgets[metric];
	return <StandAlone {...props} widgetKey={widgetKey} useChart={useChart} />;
};

export default ProcessBehaviourChart;
