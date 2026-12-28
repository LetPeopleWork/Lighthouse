import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { ComponentProps } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../../models/Metrics/RunChartData";
import { COULD_NOT_LOAD_MESSAGE } from "../../../../pages/Common/MetricsView/WidgetShell";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import { ChartWidget } from "../../dashboard/ChartWidget";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

vi.mock("../../../../components/Common/Charts/BarRunChart", () => ({
	default: ({
		title,
		chartData,
		displayTotal,
		filterToggle,
	}: {
		title: string;
		chartData: RunChartData;
		displayTotal?: boolean;
		filterToggle?: React.ReactNode;
	}) => (
		<div data-testid={`bar-run-chart-${title}`}>
			<div data-testid="chart-history">{chartData.history}</div>
			<div data-testid="chart-total">{chartData.total}</div>
			<div data-testid="chart-shows-total">{String(displayTotal)}</div>
			{filterToggle}
		</div>
	),
}));

const mockCanUsePremiumFeatures = vi.fn(() => true);
vi.mock("../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: mockCanUsePremiumFeatures() },
	}),
}));

vi.mock("../../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "throughput" ? "Throughput" : key),
	}),
}));

const rawData = new RunChartData({ 0: [], 1: [] }, 2, 5, []);
const filteredData = new RunChartData({ 0: [], 1: [] }, 2, 3, []);

const march = { from: "2026-03-01", to: "2026-03-10" };

const service = { getThroughput: vi.fn() };

type Drawn = Partial<
	Pick<ComponentProps<typeof ChartWidget>, "range" | "isCommitPending">
>;

/** The chart as the Metrics tab draws it. */
function drawTheChart(hasThroughputFilter = true) {
	const chart = (drawn: Drawn = {}) => (
		<ChartWidget
			widgetKey="throughput"
			unit={{ ...leafUnit, itemsWord: "Work Items", hasThroughputFilter }}
			range={january}
			isCommitPending={false}
			showTips
			info={undefined}
			{...drawn}
		/>
	);
	const { rerender } = render(chart(), { wrapper: surroundings() });
	return (drawn: Drawn) => rerender(chart(drawn));
}

/** The chart once its first answer is there. */
async function openTheChart(hasThroughputFilter = true) {
	const redraw = drawTheChart(hasThroughputFilter);
	await screen.findByTestId("bar-run-chart-Work Items Completed");
	return redraw;
}

const theFilteredCalls = () =>
	service.getThroughput.mock.calls.filter(([, , , view]) => view);

beforeEach(() => {
	mockCanUsePremiumFeatures.mockReturnValue(true);
	service.getThroughput.mockReset();
	service.getThroughput.mockImplementation(async (_unit, _from, _to, view) =>
		view ? filteredData : rawData,
	);
	flowMetricsComeFrom(service);
});

describe("The throughput chart in its frame", () => {
	it("draws the unfiltered series and its total first", async () => {
		await openTheChart();

		expect(screen.getByTestId("chart-total")).toHaveTextContent("5");
		expect(screen.getByTestId("chart-shows-total")).toHaveTextContent("true");
	});

	it("offers the filter where the unit has one and the license allows it", async () => {
		await openTheChart();

		expect(
			screen.getByLabelText("Use filtered Throughput"),
		).toBeInTheDocument();
	});

	it.each([
		["the unit has no filter", false, true],
		["the license does not allow it", true, false],
	])("offers no filter when %s", async (_why, hasFilter, isPremium) => {
		mockCanUsePremiumFeatures.mockReturnValue(isPremium);

		await openTheChart(hasFilter);

		expect(screen.queryByLabelText("Use filtered Throughput")).toBeNull();
	});

	it("draws the filtered series once the reader turns the filter on", async () => {
		await openTheChart();

		fireEvent.click(screen.getByLabelText("Use filtered Throughput"));

		await waitFor(() =>
			expect(screen.getByTestId("chart-total")).toHaveTextContent("3"),
		);
		expect(screen.getByLabelText("Use filtered Throughput")).toBeChecked();
		expect(theFilteredCalls()).toEqual([
			[7, new Date(2026, 0, 1), new Date(2026, 0, 10), "filtered"],
		]);
	});

	it("keeps the unfiltered series when the filtered one cannot be loaded", async () => {
		const consoleError = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		await openTheChart();
		service.getThroughput.mockRejectedValue(new Error("filtered failed"));

		fireEvent.click(screen.getByLabelText("Use filtered Throughput"));

		expect(await screen.findByText(COULD_NOT_LOAD_MESSAGE)).toBeVisible();
		expect(screen.getByTestId("chart-total")).toHaveTextContent("5");
		consoleError.mockRestore();
	});

	it("does not let the reader switch the filter while a new range is on its way", async () => {
		const redraw = await openTheChart();
		service.getThroughput.mockReturnValue(new Promise(() => {}));

		redraw({ range: february });

		await expect(
			userEvent.setup().click(screen.getByLabelText("Use filtered Throughput")),
		).rejects.toThrow(/pointer-events: none/);
		expect(theFilteredCalls()).toEqual([]);
	});

	it("keeps the filter the reader turned on through a range that cannot be loaded", async () => {
		const consoleError = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		const redraw = await openTheChart();
		const filterSwitch = screen.getByLabelText("Use filtered Throughput");
		fireEvent.click(filterSwitch);
		await waitFor(() =>
			expect(screen.getByTestId("chart-total")).toHaveTextContent("3"),
		);

		service.getThroughput.mockRejectedValue(new Error("the server is gone"));
		redraw({ range: february });
		await screen.findByText(COULD_NOT_LOAD_MESSAGE);
		service.getThroughput.mockImplementation(async (_unit, _from, _to, view) =>
			view ? new RunChartData({}, 2, 4) : new RunChartData({}, 2, 9),
		);
		redraw({ range: march });

		await waitFor(() =>
			expect(screen.getByTestId("chart-total")).toHaveTextContent("4"),
		);
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		expect(filterSwitch).toBeInTheDocument();
		expect(filterSwitch).toBeChecked();
		consoleError.mockRestore();
	});

	it("reads as loading, even after a failure, while the range the reader chose is not asked for yet", async () => {
		const consoleError = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});
		service.getThroughput.mockRejectedValue(new Error("the server is gone"));
		const redraw = drawTheChart();
		await screen.findByText(COULD_NOT_LOAD_MESSAGE);

		redraw({ isCommitPending: true });

		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		consoleError.mockRestore();
	});
});
