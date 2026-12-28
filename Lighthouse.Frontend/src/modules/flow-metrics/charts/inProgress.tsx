import { useAgingChart } from "./aging/useAgingChart";
import { useFeaturesWorkedOnTile } from "./featuresWorkedOn/useFeaturesWorkedOnTile";
import { StandAlone } from "./StandAlone";
import { useSleRiskTile } from "./sleRisk/useSleRiskTile";
import type { StandAloneChartProps } from "./standAloneChart";
import { useWipTile } from "./workInProgress/useWipTile";

export const SleRiskTile = (props: StandAloneChartProps) => (
	<StandAlone {...props} widgetKey="sleRisk" useChart={useSleRiskTile} />
);

export const FeaturesWorkedOnTile = (props: StandAloneChartProps) => (
	<StandAlone
		{...props}
		widgetKey="featuresWorkedOnOverview"
		useChart={useFeaturesWorkedOnTile}
	/>
);

export const AgingChart = (props: StandAloneChartProps) => (
	<StandAlone {...props} widgetKey="aging" useChart={useAgingChart} />
);

export const WipTile = (props: StandAloneChartProps) => (
	<StandAlone {...props} widgetKey="wipOverview" useChart={useWipTile} />
);
