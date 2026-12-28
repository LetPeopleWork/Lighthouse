import { useEstimationChart } from "./estimation/useEstimationChart";
import {
	useFeatureSizeChart,
	useFeatureSizePercentilesTile,
} from "./featureSize/useFeatureSizeCharts";
import { StandAlone } from "./StandAlone";
import type { StandAloneChartProps } from "./standAloneChart";
import { useWorkDistributionChart } from "./workDistribution/useWorkDistributionChart";

export const FeatureSizeChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="featureSize"
		useChart={useFeatureSizeChart}
	/>
);

export const FeatureSizePercentilesTile = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="featureSizePercentiles"
		useChart={useFeatureSizePercentilesTile}
	/>
);

export const EstimateAgainstCycleTimeChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="estimationVsCycleTime"
		useChart={useEstimationChart}
	/>
);

export const WorkDistributionChart = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="workDistribution"
		useChart={useWorkDistributionChart}
	/>
);
