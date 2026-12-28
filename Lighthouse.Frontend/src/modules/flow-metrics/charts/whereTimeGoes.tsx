import {
	useBlockedOverTimeChart,
	useBlockedTile,
} from "./blocked/useBlockedCharts";
import { useFlowEfficiencyTile } from "./flowEfficiency/useFlowEfficiencyTile";
import { StandAlone } from "./StandAlone";
import type { StandAloneChartProps } from "./standAloneChart";
import { useTimePerStateChart } from "./timePerState/useTimePerStateChart";

export const BlockedTile = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="blockedOverview"
		useChart={useBlockedTile}
	/>
);

export const BlockedOverTimeChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="blockedCountHistory"
		useChart={useBlockedOverTimeChart}
	/>
);

export const TimePerStateChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="stateTimeCumulative"
		useChart={useTimePerStateChart}
	/>
);

export const FlowEfficiencyTile = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="flowEfficiency"
		useChart={useFlowEfficiencyTile}
	/>
);
