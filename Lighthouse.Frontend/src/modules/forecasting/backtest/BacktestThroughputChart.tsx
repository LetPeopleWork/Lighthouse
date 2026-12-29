import { Box, CircularProgress } from "@mui/material";
import type React from "react";
import BarRunChart from "../../../components/Common/Charts/BarRunChart";
import type { RunChartData } from "../../../models/Metrics/RunChartData";

interface BacktestThroughputChartProps {
	title: string;
	chartData: RunChartData | null;
	startDate: Date;
	isLoading: boolean;
	errorMessage: string | null;
	loadingTestId: string;
}

/** The Throughput of one period of a backtest, or why it is not there yet. */
const BacktestThroughputChart: React.FC<BacktestThroughputChartProps> = ({
	title,
	chartData,
	startDate,
	isLoading,
	errorMessage,
	loadingTestId,
}) => (
	<>
		{isLoading && (
			<Box sx={{ display: "flex", justifyContent: "center", p: 4 }}>
				<CircularProgress data-testid={loadingTestId} />
			</Box>
		)}
		{errorMessage && (
			<Box sx={{ color: "error.main", p: 2 }}>{errorMessage}</Box>
		)}
		{chartData && !isLoading && (
			<Box sx={{ height: 550 }}>
				<BarRunChart
					chartData={chartData}
					startDate={startDate}
					title={title}
					displayTotal={true}
					dialogContext="closedItems"
					ownerKind="team"
				/>
			</Box>
		)}
	</>
);

export default BacktestThroughputChart;
