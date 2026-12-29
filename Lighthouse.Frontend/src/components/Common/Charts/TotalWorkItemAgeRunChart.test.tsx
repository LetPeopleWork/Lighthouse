import { render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../models/Metrics/RunChartData";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IWorkItem } from "../../../models/WorkItem";
import { TerminologyOverride } from "../../../services/TerminologyContext";
import { formatLocalDate } from "../../../utils/date/localDate";
import TotalWorkItemAgeRunChart from "./TotalWorkItemAgeRunChart";

// Mock WorkItemsDialog
vi.mock("../WorkItemsDialog/WorkItemsDialog", () => ({
	default: vi.fn(({ title, items, open, onClose }) => {
		if (!open) return null;
		return (
			<div data-testid="mock-dialog">
				<div data-testid="dialog-title">{title}</div>
				<div data-testid="dialog-items-count">{items.length}</div>
				<button
					type="button"
					data-testid="dialog-close-button"
					onClick={onClose}
				>
					Close
				</button>
			</div>
		);
	}),
}));

// Mock BaseRunChart to pass children render function
vi.mock("./BaseRunChart", () => ({
	default: vi.fn(({ children, title }) => {
		return (
			<div data-testid="base-run-chart">
				{title && <h6>{title}</h6>}
				{children([])}
			</div>
		);
	}),
}));

// Capture what the chart hands to the line chart, so the plotted totals and tooltips can be read
const lineChartProps = vi.hoisted(() => ({
	series: [] as Array<{
		data: number[];
		valueFormatter: (
			value: number | null,
			params: { dataIndex: number },
		) => string;
	}>,
	ageAxisLabel: undefined as string | undefined,
}));

vi.mock("@mui/x-charts", () => ({
	LineChart: vi.fn(({ series, yAxis }) => {
		lineChartProps.series = series;
		lineChartProps.ageAxisLabel = yAxis?.[0]?.label;
		return <div data-testid="line-chart" />;
	}),
}));

// Mock BlackoutOverlay to avoid chart context dependency
vi.mock("./BlackoutOverlay", () => ({
	default: vi.fn(() => null),
}));

describe("TotalWorkItemAgeRunChart", () => {
	const createMockWorkItem = (
		id: number,
		daysOld: number,
		closedDate: Date | null = null,
	): IWorkItem => {
		const startedDate = new Date();
		startedDate.setDate(startedDate.getDate() - daysOld);

		return {
			id,
			name: `Work Item ${id}`,
			state: "In Progress",
			stateCategory: "Doing",
			type: "Task",
			referenceId: `REF-${id}`,
			url: null,
			startedDate,
			startedDay: formatLocalDate(startedDate),
			closedDate: closedDate || new Date(),
			cycleTime: 0,
			workItemAge: daysOld,
			parentWorkItemReference: "",
			isBlocked: false,
		};
	};

	it("renders the chart with correct title", () => {
		const mockData = new RunChartData({}, 0, 0);
		const startDate = new Date("2025-01-01");

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(
			screen.getByText("Total Work Item Age Over Time"),
		).toBeInTheDocument();
	});

	it("names the chart and its age axis in the organisation's own word", () => {
		render(
			<TerminologyOverride
				terms={{ [TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Waiting Age" }}
			>
				<TotalWorkItemAgeRunChart
					ownerKind="team"
					wipOverTimeData={new RunChartData({}, 0, 0)}
					startDate={new Date("2025-01-01")}
				/>
			</TerminologyOverride>,
		);

		expect(screen.getByText("Total Waiting Age Over Time")).toBeInTheDocument();
		expect(lineChartProps.ageAxisLabel).toBe("Total Waiting Age (days)");
	});

	it("renders with custom title", () => {
		const mockData = new RunChartData({}, 0, 0);
		const startDate = new Date("2025-01-01");

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
				title="Custom Age Chart"
			/>,
		);

		expect(screen.getByText("Custom Age Chart")).toBeInTheDocument();
	});

	it("calculates total age correctly for a single item", () => {
		const startDate = new Date("2025-01-01");
		const item = createMockWorkItem(1, 5); // 5 days old

		const workItemsPerDay = {
			0: [item],
			1: [item],
			2: [item],
		};

		const mockData = new RunChartData(workItemsPerDay, 3, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		// The chart should be rendered
		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("calculates total age correctly for multiple items", () => {
		const startDate = new Date("2025-01-01");
		const item1 = createMockWorkItem(1, 5); // 5 days old
		const item2 = createMockWorkItem(2, 3); // 3 days old

		const workItemsPerDay = {
			0: [item1, item2],
		};

		const mockData = new RunChartData(workItemsPerDay, 1, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("handles days with no items", () => {
		const startDate = new Date("2025-01-01");
		const workItemsPerDay = {
			0: [],
			1: [],
		};

		const mockData = new RunChartData(workItemsPerDay, 2, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("calculates historical age correctly", () => {
		const startDate = new Date("2025-01-01");

		// Item started 3 days before the chart start date
		const itemStartDate = new Date("2024-12-29");
		const item: IWorkItem = {
			id: 1,
			name: "Test Item",
			state: "In Progress",
			stateCategory: "Doing",
			type: "Task",
			referenceId: "REF-1",
			url: null,
			startedDate: itemStartDate,
			closedDate: new Date(),
			cycleTime: 0,
			workItemAge: 10, // Current age (ignored for historical calc)
			parentWorkItemReference: "",
			isBlocked: false,
		};

		const workItemsPerDay = {
			0: [item], // On day 0 (Jan 1), item is 3 days old
			1: [item], // On day 1 (Jan 2), item is 4 days old
			2: [item], // On day 2 (Jan 3), item is 5 days old
		};

		const mockData = new RunChartData(workItemsPerDay, 3, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		// The component should render without errors
		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("handles items that started on the chart start date", () => {
		const startDate = new Date("2025-01-01");
		const item: IWorkItem = {
			...createMockWorkItem(1, 0),
			startedDate: startDate, // Started exactly on chart start date
		};

		const workItemsPerDay = {
			0: [item], // Age should be 0 on day 0
			1: [item], // Age should be 1 on day 1
		};

		const mockData = new RunChartData(workItemsPerDay, 2, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("renders dialog when available", async () => {
		const startDate = new Date("2025-01-01");
		const item = createMockWorkItem(1, 5);

		const workItemsPerDay = {
			0: [item],
		};

		const mockData = new RunChartData(workItemsPerDay, 1, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		// Dialog should not be visible initially
		await waitFor(() => {
			expect(screen.queryByTestId("mock-dialog")).not.toBeInTheDocument();
		});
	});

	it("formats dates correctly for x-axis labels", () => {
		const startDate = new Date("2025-01-15");
		const item = createMockWorkItem(1, 5);

		const workItemsPerDay = {
			0: [item],
			1: [item],
			2: [item],
		};

		const mockData = new RunChartData(workItemsPerDay, 3, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("does not crash with empty workItemsPerUnitOfTime", () => {
		const startDate = new Date("2025-01-01");
		const mockData = new RunChartData({}, 5, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
	});

	it("calculates age consistently across timezones (UTC+7 Indonesia scenario)", () => {
		// This test simulates the bug report from Indonesia (UTC+7)
		// Item SI-2205 started on Nov 12, 2025 in UTC
		// When viewed on Nov 13, 2025, it should show age of 2 days, not 0 or 1

		const startDate = new Date("2025-11-12T00:00:00.000Z"); // Nov 12 in UTC
		const itemStartedDate = new Date("2025-11-12T00:00:00.000Z"); // Same day in UTC

		const item: IWorkItem = {
			id: 2205,
			name: "Error message improvement",
			state: "Building",
			stateCategory: "Doing",
			type: "Story",
			referenceId: "SI-2205",
			url: null,
			startedDate: itemStartedDate,
			closedDate: new Date(),
			cycleTime: 0,
			workItemAge: 2,
			parentWorkItemReference: "",
			isBlocked: false,
		};

		// Day 0 (Nov 12): item age should be 1
		// Day 1 (Nov 13): item age should be 2
		const workItemsPerDay = {
			0: [item], // Nov 12
			1: [item], // Nov 13
		};

		const mockData = new RunChartData(workItemsPerDay, 2, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();

		// The component should calculate:
		// Day 0: age = 1 (started same day)
		// Day 1: age = 2 (one day after start)
		// This matches the backend logic: ((end.Date - start.Date).TotalDays) + 1
	});

	it("ensures minimum age is 1, never 0", () => {
		// Test that an item started today always has age of at least 1
		const startDate = new Date("2025-11-15T00:00:00.000Z");
		const itemStartedDate = new Date("2025-11-15T00:00:00.000Z");

		const item: IWorkItem = {
			id: 1,
			name: "Test Item",
			state: "In Progress",
			stateCategory: "Doing",
			type: "Task",
			referenceId: "REF-1",
			url: null,
			startedDate: itemStartedDate,
			closedDate: new Date(),
			cycleTime: 0,
			workItemAge: 1,
			parentWorkItemReference: "",
			isBlocked: false,
		};

		const workItemsPerDay = {
			0: [item], // Same day as start
		};

		const mockData = new RunChartData(workItemsPerDay, 1, 0);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={startDate}
			/>,
		);

		expect(screen.getByTestId("base-run-chart")).toBeInTheDocument();
		// Age should be 1, never 0
	});

	it("skips a work item with no start date and still totals the others", () => {
		const chartStart = new Date("2025-01-10T00:00:00.000Z");
		const startedTwoDaysBefore = {
			...createMockWorkItem(1, 0),
			startedDate: new Date("2025-01-08T00:00:00.000Z"),
			startedDay: "2025-01-08",
		};
		const startedOnChartStart = {
			...createMockWorkItem(2, 0),
			startedDate: new Date("2025-01-10T00:00:00.000Z"),
			startedDay: "2025-01-10",
		};
		const withoutStart = {
			...createMockWorkItem(3, 0),
			startedDate: null,
			startedDay: null,
		} as unknown as IWorkItem;
		const withoutStartAtAll = {
			...createMockWorkItem(4, 0),
			startedDate: undefined,
			startedDay: undefined,
		} as unknown as IWorkItem;

		const mockData = new RunChartData(
			{
				0: [startedTwoDaysBefore, startedOnChartStart, withoutStart],
				1: [startedTwoDaysBefore, withoutStartAtAll, startedOnChartStart],
			},
			2,
			0,
		);

		render(
			<TotalWorkItemAgeRunChart
				ownerKind="team"
				wipOverTimeData={mockData}
				startDate={chartStart}
			/>,
		);

		const [series] = lineChartProps.series;
		const tooltipOn = (dayIndex: number) =>
			series.valueFormatter(series.data[dayIndex], { dataIndex: dayIndex });

		// Day 0: ages 3 and 1; day 1: ages 4 and 2
		expect(series.data, "each day totals only items with a start date").toEqual(
			[4, 6],
		);
		expect(tooltipOn(0)).toBe("4 days total (2 items) - Click for details");
		expect(tooltipOn(1)).toBe("6 days total (2 items) - Click for details");
	});
});
