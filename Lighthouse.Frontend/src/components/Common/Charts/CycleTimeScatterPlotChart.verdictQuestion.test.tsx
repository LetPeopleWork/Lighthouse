import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { ICycleTimeOutliers } from "../../../models/Metrics/CycleTimeOutliers";
import type { IWorkItem } from "../../../models/WorkItem";
import WidgetShell from "../../../pages/Common/MetricsView/WidgetShell";
import {
	CycleTimeScatterplotInUse,
	noLimits,
	outliersAbove,
} from "../../../tests/CycleTimeScatterplotInUse";
import { testTheme } from "../../../tests/testTheme";

// The reader has renamed Cycle Time to Lead Time under Settings, Terminology.
vi.mock("../../../services/TerminologyContext", async (original) => ({
	...(await original<typeof import("../../../services/TerminologyContext")>()),
	useTerminology: () => ({
		getTerm: (key: string) =>
			({ workItems: "Work Items", cycleTime: "Lead Time", sle: "SLE" })[key] ??
			key,
	}),
}));

vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original<
		typeof import("../../../services/UsageData/usageDataReporter")
	>()),
	useUsageDataReporter: () => vi.fn(),
}));

vi.mock("@mui/material", async () => {
	const actual = await vi.importActual("@mui/material");
	return { ...actual, useTheme: () => testTheme };
});

// The list shows the Work Items it was handed, in the order it was handed them.
vi.mock("../WorkItemsDialog/WorkItemsDialog", () => ({
	default: ({ items, open }: { items: IWorkItem[]; open: boolean }) =>
		open ? (
			<ul aria-label="Listed Work Items">
				{items.map((item) => (
					<li key={item.id}>{item.referenceId}</li>
				))}
			</ul>
		) : null,
}));

vi.mock("./TimeBlackoutOverlay", () => ({ default: () => null }));

vi.mock("@mui/x-charts", async () => {
	const actual = await vi.importActual("@mui/x-charts");
	return {
		...actual,
		ChartsContainer: ({ children }: { children: React.ReactNode }) => (
			<div>{children}</div>
		),
		ScatterPlot: () => null,
		ChartsXAxis: () => null,
		ChartsYAxis: () => null,
		ChartsTooltip: () => null,
		useDrawingArea: () => ({ left: 0, top: 0, width: 400, height: 200 }),
		ChartsReferenceLine: () => null,
	};
});

const WIDGET_KEY = "cycleScatter";

const closedItem = (id: number, cycleTime: number): IWorkItem => ({
	id,
	referenceId: `TZ-${id}`,
	name: `TZ-${id}`,
	url: null,
	cycleTime,
	startedDate: new Date(2026, 1, 1),
	closedDate: new Date(2026, 3, id),
	workItemAge: cycleTime,
	state: "Done",
	stateCategory: "Done",
	type: "Task",
	parentWorkItemReference: "",
	isBlocked: false,
});

const chartFor = (
	items: IWorkItem[],
	outliersOf: (definitionId: number | null) => ICycleTimeOutliers,
) => (
	<WidgetShell
		widgetKey={WIDGET_KEY}
		title="Lead Time scatterplot"
		status="ready"
		hasContentToDim
	>
		<CycleTimeScatterplotInUse
			ownerKind="team"
			percentileValues={[]}
			cycleTimeDataPoints={items}
			outliersOf={outliersOf}
		/>
	</WidgetShell>
);

const header = () => screen.getByTestId(`widget-shell-header-${WIDGET_KEY}`);

describe("CycleTimeScatterPlotChart says and lists what was judged", () => {
	it("names the reader's Cycle Time term in the no-limits text", async () => {
		render(chartFor([closedItem(1, 3), closedItem(2, 40)], noLimits));

		expect(
			await within(header()).findByText(
				"No outliers: the Lead Time process behaviour chart has no limits for this date range",
			),
		).toBeInTheDocument();
		expect(within(header()).queryByText(/Cycle Time/)).not.toBeInTheDocument();
	});

	it("lists the outliers longest first, whatever order they were plotted in", async () => {
		const items = [
			closedItem(1, 3),
			closedItem(2, 35),
			closedItem(3, 50),
			closedItem(4, 41),
		];
		render(chartFor(items, outliersAbove(30, items)));

		fireEvent.click(
			await within(header()).findByRole("button", {
				name: /^3 outliers not drawn/,
			}),
		);

		expect(
			within(screen.getByRole("list", { name: "Listed Work Items" }))
				.getAllByRole("listitem")
				.map((row) => row.textContent),
		).toEqual(["TZ-3", "TZ-4", "TZ-2"]);
	});
});
