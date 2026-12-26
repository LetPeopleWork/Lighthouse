import { useTheme } from "@mui/material";
import {
	BarPlot,
	ChartsContainer,
	ChartsXAxis,
	ChartsYAxis,
	LinePlot,
	MarkPlot,
} from "@mui/x-charts";
import type React from "react";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";
import { appColors } from "../../../utils/theme/colors";
import { refreshHistoryDataset } from "./refreshHistoryDataset";

interface RefreshHistoryChartProps {
	data: RefreshLog[];
	itemPlural: string;
}

const RefreshHistoryChart: React.FC<RefreshHistoryChartProps> = ({
	data,
	itemPlural,
}) => {
	const theme = useTheme();
	const dataset = refreshHistoryDataset(data);

	return (
		<ChartsContainer
			dataset={dataset}
			xAxis={[{ scaleType: "band", dataKey: "label" }]}
			yAxis={[
				{ id: "items", position: "left" },
				{ id: "duration", position: "right" },
			]}
			series={[
				{
					type: "bar",
					dataKey: "itemCount",
					label: itemPlural,
					yAxisId: "items",
					color: theme.palette.primary.main,
				},
				{
					type: "line",
					dataKey: "durationS",
					label: "Duration (s)",
					yAxisId: "duration",
					color: appColors.status.warning,
				},
			]}
			height={300}
			margin={{ left: 60, right: 80, top: 20, bottom: 80 }}
		>
			<BarPlot />
			<LinePlot />
			<MarkPlot />
			<ChartsXAxis />
			<ChartsYAxis axisId="items" label={itemPlural} />
			<ChartsYAxis axisId="duration" label="Duration (s)" />
		</ChartsContainer>
	);
};

export default RefreshHistoryChart;
