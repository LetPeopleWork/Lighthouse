import { StandAlone } from "../StandAlone";
import type { StandAloneChartProps } from "../standAloneChart";
import { useWorkInProgressChart } from "./useWorkInProgressChart";

/** The work in progress of a unit over a range, for any page. */
const WorkInProgressChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="wipOverTime"
		useChart={useWorkInProgressChart}
	/>
);

export default WorkInProgressChart;
