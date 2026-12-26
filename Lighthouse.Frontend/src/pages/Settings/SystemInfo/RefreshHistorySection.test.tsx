import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { Children, isValidElement, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";

// What the page hands the charts, kept because a mocked chart shows none of it.
const chartsWereHanded = vi.hoisted(() => ({
	durationLine: [] as Record<string, unknown>[],
	unitBars: [] as Record<string, unknown>[],
	itemWords: [] as unknown[],
}));

vi.mock("@mui/x-charts", async () => {
	const actual = await vi.importActual("@mui/x-charts");
	return {
		...actual,
		BarChart: (props: { dataset?: Record<string, unknown>[] }) => {
			chartsWereHanded.unitBars = props.dataset ?? [];
			return <div data-testid="mock-bar-chart" />;
		},
		ChartsContainer: (props: {
			dataset?: Record<string, unknown>[];
			series?: { dataKey?: string; label?: string }[];
			children?: ReactNode;
		}) => {
			chartsWereHanded.durationLine = props.dataset ?? [];
			// The bars' name and the name of the axis they are read against.
			chartsWereHanded.itemWords = [
				props.series?.find((each) => each.dataKey === "itemCount")?.label,
				Children.toArray(props.children)
					.filter(isValidElement<{ axisId?: string; label?: string }>)
					.find((child) => child.props.axisId === "items")?.props.label,
			];
			return <div data-testid="mock-duration-chart" />;
		},
	};
});

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm: (key: string) => key }),
}));

import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ISystemInfoService } from "../../../services/Api/SystemInfoService";
import {
	createMockApiServiceContext,
	createMockSystemInfoService,
} from "../../../tests/MockApiServiceProvider";
import RefreshHistorySection from "./RefreshHistorySection";

const aLevel = (level: number, unit: string, item: string) => ({
	level,
	ordinal: level,
	unitSingular: unit,
	unitPlural: `${unit}s`,
	itemSingular: item,
	itemPlural: `${item}s`,
});

const theLevels = [aLevel(1, "Team", "Ticket"), aLevel(2, "Portfolio", "Epic")];

const renderRefreshHistory = (getRefreshLogs: () => Promise<RefreshLog[]>) => {
	const systemInfoService: ISystemInfoService = createMockSystemInfoService();
	systemInfoService.getRefreshLogs = vi.fn(getRefreshLogs);

	render(
		<QueryClientProvider client={new QueryClient()}>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					systemInfoService,
					levelService: { getLevels: vi.fn().mockResolvedValue(theLevels) },
				})}
			>
				<RefreshHistorySection />
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
};

let nextId = 1;

const aRefresh = (
	level: number,
	type: RefreshLog["type"],
	entityName: string,
	more: Partial<RefreshLog>,
): RefreshLog => ({
	id: nextId++,
	type,
	level,
	entityId: level,
	entityName,
	itemCount: 0,
	durationMs: 0,
	executedAt: "2026-03-01T10:00:00Z",
	success: true,
	cancelled: false,
	...more,
});

const theLastRunOfTheForecast = "2026-03-02T12:00:00Z";
const theLastRunOfTeamAlpha = "2026-03-03T10:00:00Z";

// Every figure of Team Alpha reads differently from every other, so a figure under the wrong caption shows.
const theHistory = () => [
	aRefresh(1, "Team", "Team Alpha", {
		itemCount: 10,
		durationMs: 2000,
		recordsPlacedFromLinksNamingMoreThanOneParent: 41,
		recordsWhoseLinksNamedMoreThanOneParent: 1,
	}),
	aRefresh(1, "Team", "Team Alpha", {
		itemCount: 0,
		durationMs: 9000,
		executedAt: theLastRunOfTeamAlpha,
		success: false,
		cancelled: true,
	}),
	aRefresh(1, "Team", "Team Alpha", {
		itemCount: 14,
		durationMs: 4000,
		executedAt: "2026-03-02T10:00:00Z",
		recordsPlacedFromLinksNamingMoreThanOneParent: 30,
		recordsWhoseLinksNamedMoreThanOneParent: 2,
	}),
	aRefresh(1, "Team", "Team Alpha", {
		itemCount: 8,
		durationMs: 3000,
		executedAt: "2026-02-28T10:00:00Z",
		success: false,
	}),
	aRefresh(2, "Portfolio", "My Portfolio", {
		itemCount: 20,
		durationMs: 1000,
		recordsPlacedFromLinksNamingMoreThanOneParent: 6,
	}),
	aRefresh(2, "Forecast", "Payments Platform", {
		itemCount: 5,
		durationMs: 6000,
	}),
	aRefresh(2, "Forecast", "Payments Platform", {
		itemCount: 5,
		durationMs: 900,
		executedAt: theLastRunOfTheForecast,
		skipped: true,
	}),
];

const theFigures = () =>
	Object.fromEntries(
		screen
			.getAllByRole("heading", { level: 6 })
			.map((figure) => [
				figure.previousElementSibling?.textContent,
				figure.textContent,
			]),
	);

const choose = async (entry: string) => {
	await userEvent.click(screen.getByRole("combobox"));
	await userEvent.click(screen.getByRole("option", { name: entry }));
};

describe("RefreshHistorySection", () => {
	it("shows a spinner while the history is on its way, and neither the empty message nor the entity picker", () => {
		renderRefreshHistory(() => new Promise<RefreshLog[]>(() => {}));

		// An answer still on its way is not an empty history, and a picker over nothing invites a choice
		// that cannot be made yet.
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(
			screen.queryByText("No refresh history available yet."),
		).not.toBeInTheDocument();
		expect(screen.queryByRole("combobox")).not.toBeInTheDocument();
	});

	it("says it could not load the history when the request fails, not that there is none", async () => {
		const quietConsole = vi
			.spyOn(console, "error")
			.mockImplementation(() => {});

		try {
			renderRefreshHistory(() =>
				Promise.reject(new Error("The connection dropped")),
			);

			expect(await screen.findByRole("alert")).toHaveTextContent(
				/^Could not load refresh history\.$/,
			);
			expect(
				screen.queryByText("No refresh history available yet."),
			).not.toBeInTheDocument();
			expect(screen.queryByRole("progressbar")).not.toBeInTheDocument();
		} finally {
			quietConsole.mockRestore();
		}
	});

	it("says there is no history yet only when the history came back empty", async () => {
		renderRefreshHistory(() => Promise.resolve([]));

		expect(
			await screen.findByText("No refresh history available yet."),
		).toBeInTheDocument();
		expect(screen.queryByRole("progressbar")).not.toBeInTheDocument();
		expect(screen.queryByRole("alert")).not.toBeInTheDocument();
	});

	it("opens on the overview of all units, with its figures and a bar for each unit", async () => {
		renderRefreshHistory(() => Promise.resolve(theHistory()));

		await screen.findByTestId("mock-bar-chart");

		expect(screen.getByRole("combobox")).toHaveTextContent("All (Aggregate)");
		// The skipped forecast is left out of both durations: 25 s over six computed runs.
		expect(theFigures()).toEqual({
			"Total Items Fetched": "62",
			"Avg Duration": "4.17 s",
			"Max Duration": "9.00 s",
		});
		expect(chartsWereHanded.unitBars).toHaveLength(3);
		expect(chartsWereHanded.unitBars).toEqual(
			expect.arrayContaining([
				{ label: "Team: Team Alpha", avgItems: 8, avgDuration: 4.5 },
				{ label: "Portfolio: My Portfolio", avgItems: 20, avgDuration: 1 },
				{ label: "Forecast: Payments Platform", avgItems: 5, avgDuration: 6 },
			]),
		);
	});

	it("shows the chosen unit's figures, each under its caption, and only the lines that have something to say", async () => {
		renderRefreshHistory(() => Promise.resolve(theHistory()));
		await screen.findByTestId("mock-bar-chart");

		await choose("Team: Team Alpha");

		expect(theFigures()).toEqual({
			"Total Runs": "4",
			"Success Rate": "67%",
			Cancelled: "1",
			"Max Tickets Placed From Links Naming More Than One Parent": "41",
			"Max Tickets Not Placed: Links Name More Than One Parent": "2",
			"Avg Tickets": "8",
			"Avg Duration": "4.50 s",
			"Min Duration": "2.00 s",
			"Max Duration": "9.00 s",
			"Last Run": new Date(theLastRunOfTeamAlpha).toLocaleString(),
		});
		expect(screen.queryByText(/^Skipped/)).not.toBeInTheDocument();
		expect(chartsWereHanded.itemWords).toEqual(["Tickets", "Tickets"]);

		await choose("Portfolio: My Portfolio");

		// Its records are Features, and the figure that stayed at zero is not there at all.
		expect(theFigures()).toMatchObject({
			"Max Epics Placed From Links Naming More Than One Parent": "6",
			"Avg Epics": "20",
		});
		expect(chartsWereHanded.itemWords).toEqual(["Epics", "Epics"]);
		expect(theFigures()).not.toHaveProperty(
			"Max Epics Not Placed: Links Name More Than One Parent",
		);

		await choose("Forecast: Payments Platform");

		expect(Object.keys(theFigures())).toEqual([
			"Total Runs",
			"Success Rate",
			"Avg Epics",
			"Avg Duration",
			"Min Duration",
			"Max Duration",
			"Last Run",
		]);
		expect(theFigures()["Last Run"]).toBe(
			`${new Date(theLastRunOfTheForecast).toLocaleString()} · skipped (nothing changed)`,
		);
		expect(
			screen.getByText(/^Skipped \(nothing changed\): 1 of the last 2 runs$/),
		).toBeInTheDocument();
		expect(
			chartsWereHanded.durationLine.map((point) => point.durationS),
		).toEqual([6, null]);
	});
});
