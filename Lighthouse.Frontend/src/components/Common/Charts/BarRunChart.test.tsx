import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import type { IWorkItem } from "../../../models/WorkItem";
import { generateWorkItemMapForRunChart } from "../../../tests/TestDataProvider";
import BarRunChart from "./BarRunChart";

// Mock the WorkItemsDialog component
vi.mock("../WorkItemsDialog/WorkItemsDialog", () => ({
	default: vi.fn(({ title, items, open, onClose }) => {
		if (!open) return null;
		return (
			<dialog open={open} aria-label={title} data-testid="work-items-dialog">
				<h2>{title}</h2>
				<table>
					<thead>
						<tr>
							<th>Name</th>
							<th>Type</th>
							<th>State</th>
							<th>Cycle Time</th>
						</tr>
					</thead>
					<tbody>
						{items.map((item: IWorkItem) => (
							<tr key={item.id}>
								<td>{item.name}</td>
								<td>{item.type}</td>
								<td>{item.state}</td>
								<td>{item.cycleTime} days</td>
							</tr>
						))}
					</tbody>
				</table>
				<button type="button" onClick={onClose}>
					Close
				</button>
			</dialog>
		);
	}),
}));

// Mock the MUI-X BarChart component
vi.mock("@mui/x-charts", async () => {
	const actual = await vi.importActual("@mui/x-charts");
	return {
		...actual,
		BarChart: vi.fn(({ onItemClick, dataset, series }) => (
			<div data-testid="mock-bar-chart">
				{dataset?.map(
					(
						item: { day: string; value: number; index: number },
						index: number,
					) => (
						<button
							type="button"
							key={`bar-item-${item.day}`}
							data-testid={`bar-${index}`}
							onClick={(e) => onItemClick?.(e, { dataIndex: index })}
						>
							Bar {index} - {item.day}: {item.value}
						</button>
					),
				)}
				<div data-testid="chartProps">
					{JSON.stringify({ seriesLength: series?.length })}
				</div>
			</div>
		)),
	};
});

// Mock BlackoutOverlay to avoid chart context dependency
vi.mock("./BlackoutOverlay", () => ({
	default: vi.fn(({ blackoutDayLabels }) =>
		blackoutDayLabels.length > 0 ? (
			<div data-testid="blackout-overlay">
				{blackoutDayLabels.map((label: string) => (
					<span key={label} data-testid={`blackout-day-${label}`}>
						{label}
					</span>
				))}
			</div>
		) : null,
	),
}));

// Function to generate mock work items
function generateMockWorkItems(count: number): IWorkItem[] {
	return Array.from({ length: count }, (_, i) => ({
		id: i,
		name: `Work Item ${i}`,
		referenceId: `WI-${i}`,
		url: `https://example.com/work-item/${i}`,
		state: "Done",
		stateCategory: "Done",
		type: "Task",
		workItemAge: 5,
		startedDate: new Date(2025, 0, 1),
		closedDate: new Date(2025, 0, 10),
		cycleTime: 10,
		parentWorkItemReference: "",
		isBlocked: false,
	}));
}

describe("BarRunChart component", () => {
	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("should render BarChart when throughputData.history > 0", () => {
		const rawData = [10, 20, 30];
		const mockThroughputData = new RunChartData(
			generateWorkItemMapForRunChart(rawData),
			rawData.length,
			60,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		expect(screen.getByTestId("mock-bar-chart")).toBeInTheDocument();
	});

	it("should display the correct total throughput value", () => {
		const rawData = [10, 20, 30];
		const mockThroughputData = new RunChartData(
			generateWorkItemMapForRunChart(rawData),
			rawData.length,
			60,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
				displayTotal={true}
			/>,
		);

		const totalThroughputText = screen.getByText("Total: 60 Work Items");
		expect(totalThroughputText).toBeInTheDocument();
	});

	it("should display 'No data available' when no percentiles are provided", () => {
		const mockThroughputData: RunChartData = new RunChartData([], 0, 0);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		expect(screen.getByText("No data available")).toBeInTheDocument();
	});

	it("titles the dialog with the clicked day after the clocks have gone back", () => {
		const lastOfOctober = 30;
		const chartData = new RunChartData(
			{
				...generateWorkItemMapForRunChart(Array(31).fill(0)),
				[lastOfOctober]: generateMockWorkItems(1),
			},
			31,
			1,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={chartData}
				startDate={new Date(2026, 9, 1)}
			/>,
		);
		fireEvent.click(screen.getByTestId(`bar-${lastOfOctober}`));

		expect(screen.getByRole("heading", { level: 2 })).toHaveTextContent(
			`Work Items on ${new Date(2026, 9, 31).toLocaleDateString()}`,
		);
	});

	it("should open the dialog when clicking on a bar with items", () => {
		const rawData = [5, 10, 15];

		// Create mock work items for the second day (index 1)
		const mockWorkItems = generateMockWorkItems(10);
		// Initialize all days with empty arrays, then set items for day 1
		const workItemsMap: { [key: number]: IWorkItem[] } = {
			0: [],
			1: mockWorkItems,
			2: [],
		};

		const mockThroughputData = new RunChartData(
			workItemsMap,
			rawData.length,
			30,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		// Simulate clicking on the second bar (index 1)
		fireEvent.click(screen.getByTestId("bar-1"));

		// Verify dialog is opened with the correct title and content
		expect(screen.getByTestId("work-items-dialog")).toBeInTheDocument();
		expect(screen.getByText(/Items on/)).toBeInTheDocument();

		// Dialog should contain table headers
		expect(screen.getByText("Name")).toBeInTheDocument();
		expect(screen.getByText("Type")).toBeInTheDocument();
		expect(screen.getByText("State")).toBeInTheDocument();
		expect(screen.getByText("Cycle Time")).toBeInTheDocument();
	});

	it("should not open the dialog when clicking on a bar without items", () => {
		const rawData = [5, 10, 15];

		// Create empty work items for all days
		const workItemsMap: { [key: number]: IWorkItem[] } = {
			0: [],
			1: [],
			2: [],
		};

		const mockThroughputData = new RunChartData(
			workItemsMap,
			rawData.length,
			30,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		// Simulate clicking on the second bar (index 1)
		fireEvent.click(screen.getByTestId("bar-1"));

		// Dialog should not be present
		expect(screen.queryByTestId("work-items-dialog")).not.toBeInTheDocument();
	});

	it("should close the dialog when clicking the close button", () => {
		const rawData = [5, 10, 15];

		// Create mock work items for the second day (index 1)
		const mockWorkItems = generateMockWorkItems(10);
		const workItemsMap: { [key: number]: IWorkItem[] } = {
			0: [],
			1: mockWorkItems,
			2: [],
		};

		const mockThroughputData = new RunChartData(
			workItemsMap,
			rawData.length,
			30,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		// Simulate clicking on the second bar (index 1)
		fireEvent.click(screen.getByTestId("bar-1"));

		// Verify dialog is opened
		expect(screen.getByTestId("work-items-dialog")).toBeInTheDocument();

		// Find and click the close button
		const closeButton = screen.getByRole("button", { name: /close/i });
		fireEvent.click(closeButton);

		// Dialog should be closed
		expect(screen.queryByTestId("work-items-dialog")).not.toBeInTheDocument();
	});
});

describe("Blackout Day visualization", () => {
	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("should pass a single series to BarChart regardless of blackout days", () => {
		const rawData = [10, 20, 30];
		const mockThroughputData = new RunChartData(
			generateWorkItemMapForRunChart(rawData),
			rawData.length,
			60,
			[1],
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		const chartProps = screen.getByTestId("chartProps");
		expect(chartProps).toHaveTextContent('"seriesLength":1');
	});

	it("should pass a single series when no blackout days exist", () => {
		const rawData = [10, 20, 30];
		const mockThroughputData = new RunChartData(
			generateWorkItemMapForRunChart(rawData),
			rawData.length,
			60,
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		const chartProps = screen.getByTestId("chartProps");
		expect(chartProps).toHaveTextContent('"seriesLength":1');
	});

	it("should preserve all values in dataset without splitting for blackout days", async () => {
		const { BarChart } = vi.mocked(await import("@mui/x-charts"));

		const rawData = [10, 20, 30];
		const mockThroughputData = new RunChartData(
			generateWorkItemMapForRunChart(rawData),
			rawData.length,
			60,
			[1],
		);

		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={mockThroughputData}
				startDate={new Date()}
			/>,
		);

		const lastCall = BarChart.mock.calls.at(-1);
		const dataset = lastCall?.[0].dataset as Array<{
			value: number;
		}>;

		// All days should have their value preserved in a single field
		expect(dataset[0].value).toBe(10);
		expect(dataset[1].value).toBe(20);
		expect(dataset[2].value).toBe(30);
	});

	it("writes the day below its bar", async () => {
		const { BarChart } = vi.mocked(await import("@mui/x-charts"));
		render(
			<BarRunChart
				dialogContext="closedItems"
				ownerKind="team"
				chartData={
					new RunChartData(generateWorkItemMapForRunChart([1, 2]), 2, 3)
				}
				startDate={new Date(2026, 5, 1)}
			/>,
		);

		const drawn = BarChart.mock.lastCall?.[0];
		const [{ day }] = (drawn?.dataset ?? []) as { day: string }[];
		const below = drawn?.xAxis?.[0].valueFormatter as unknown as (
			day: string,
			place: { location: string },
		) => string;
		expect(day).not.toBe("");
		expect(below(day, { location: "tick" })).toBe(day);
	});
});
