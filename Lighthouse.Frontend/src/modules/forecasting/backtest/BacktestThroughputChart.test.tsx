import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import BacktestThroughputChart from "./BacktestThroughputChart";

vi.mock("../../../components/Common/Charts/BarRunChart", () => ({
	default: ({
		title,
		startDate,
		displayTotal,
	}: {
		title: string;
		startDate: Date;
		displayTotal: boolean;
	}) => (
		<div data-testid="bar-run-chart">
			{`${title} from ${startDate.getDate()}, total ${displayTotal}`}
		</div>
	),
}));

const chartOf = (
	chartData: RunChartData | null,
	isLoading: boolean,
	errorMessage: string | null,
) => (
	<BacktestThroughputChart
		title="Actual Throughput"
		chartData={chartData}
		startDate={new Date(2026, 4, 3)}
		isLoading={isLoading}
		errorMessage={errorMessage}
		loadingTestId="spinner"
	/>
);

describe("The Throughput of one period of a backtest", () => {
	it("is a spinner while it loads, the reason when it failed, and otherwise the chart with its total", () => {
		const data = new RunChartData({}, 30, 15);
		const chart = () => screen.queryByTestId("bar-run-chart");

		const { rerender } = render(chartOf(data, true, null));
		expect(screen.getByTestId("spinner")).toBeInTheDocument();
		expect(chart()).not.toBeInTheDocument();

		rerender(chartOf(null, false, "Could not load"));
		expect(screen.getByText("Could not load")).toBeInTheDocument();
		expect(screen.queryByTestId("spinner")).not.toBeInTheDocument();
		expect(chart()).not.toBeInTheDocument();

		rerender(chartOf(data, false, null));
		expect(chart()).toHaveTextContent("Actual Throughput from 3, total true");
		expect(screen.queryByTestId("spinner")).not.toBeInTheDocument();
		expect(screen.queryByText("Could not load")).not.toBeInTheDocument();
	});
});
