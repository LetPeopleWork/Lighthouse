import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockPortfolioService,
	createMockRbacService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import UpperUnitDetail from "./UpperUnitDetail";

/**
 * The Reports tab on a Portfolio page, after Metrics, open to anybody who may read the Portfolio, and the
 * address of one report opening that report under the tab. The tab's list and the report stand in here.
 */

vi.mock("../../Units/Detail/UpperUnitFeatureList", () => ({
	default: () => <div data-testid="portfolio-feature-list" />,
}));

vi.mock("./PortfolioMetricsView", () => ({
	default: () => <div data-testid="portfolio-metrics-view" />,
}));

vi.mock("../../../modules/reports/unit/ReportsTab", () => ({
	default: ({
		owner,
		ownerName,
	}: {
		owner: { level: number; id: number };
		ownerName?: string;
	}) => (
		<div data-testid="reports-tab">
			level {owner.level} unit {owner.id} named {ownerName ?? "nobody"}
		</div>
	),
}));

vi.mock("../../../modules/reports/unit/ReportView", () => ({
	default: ({
		owner,
		reportId,
	}: {
		owner: { level: number; id: number };
		reportId: number;
	}) => (
		<div data-testid="report-view">
			level {owner.level} unit {owner.id} report {reportId}
		</div>
	),
}));

const APOLLO_ID = 3;

const DIGITAL_ID = 8;

const renderThePortfolioPage = (
	address: string,
	viewer: "portfolioAdmin" | "reader",
	unitId = APOLLO_ID,
) => {
	const apollo = new Portfolio();
	apollo.id = unitId;
	apollo.name = "Project Apollo";
	apollo.features = [];

	const portfolioService = createMockPortfolioService();
	portfolioService.getPortfolio = vi.fn().mockResolvedValue(apollo);
	portfolioService.getPortfolioSettings = vi.fn().mockResolvedValue({
		id: APOLLO_ID,
		name: "Project Apollo",
		workItemTypes: [],
		toDoStates: ["New"],
		doingStates: ["Active"],
		doneStates: ["Done"],
	});

	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi.fn().mockResolvedValue({
		isRbacEnabled: true,
		isSystemAdmin: false,
		adminTeamIds: [],
		adminPortfolioIds: viewer === "portfolioAdmin" ? [APOLLO_ID] : [],
		canCreateTeam: false,
		canCreatePortfolio: false,
	});

	const updateSubscriptionService = createMockUpdateSubscriptionService();
	updateSubscriptionService.subscribeToFeatureUpdates = vi.fn();
	updateSubscriptionService.subscribeToForecastUpdates = vi.fn();
	updateSubscriptionService.getUpdateStatus = vi.fn().mockResolvedValue(null);

	render(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				portfolioService,
				rbacService,
				updateSubscriptionService,
			})}
		>
			<MemoryRouter initialEntries={[address]}>
				<Routes>
					<Route
						path="/levels/:level/units/:unit/:tab?"
						element={<UpperUnitDetail />}
					/>
					<Route
						path="/levels/:level/units/:unit/:tab/:reportId"
						element={<UpperUnitDetail />}
					/>
				</Routes>
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
};

const theReportsTab = () => screen.findByRole("tab", { name: "Reports" });

describe("The Reports tab on a Portfolio page", () => {
	beforeEach(() => {
		vi.clearAllMocks();
	});

	it("sits between Metrics and Settings", async () => {
		renderThePortfolioPage(`/levels/2/units/${APOLLO_ID}`, "portfolioAdmin");

		await theReportsTab();
		const tabs = screen
			.getAllByRole("tab")
			.map((tab) => tab.textContent?.trim());

		expect(tabs.slice(tabs.indexOf("Metrics"))).toEqual([
			"Metrics",
			"Reports",
			"Settings",
			"Access",
		]);
	});

	it("opens the Portfolio's reports for a reader, handing the tab the Portfolio's name \"Project Apollo\"", async () => {
		renderThePortfolioPage(`/levels/2/units/${APOLLO_ID}`, "reader");

		await userEvent.click(await theReportsTab());

		expect(await screen.findByTestId("reports-tab")).toHaveTextContent(
			`level 2 unit ${APOLLO_ID} named Project Apollo`,
		);
	});

	it("opens one report under the Reports tab from an address that names it", async () => {
		renderThePortfolioPage(`/levels/2/units/${APOLLO_ID}/reports/42`, "reader");

		expect(await screen.findByTestId("report-view")).toHaveTextContent(
			`level 2 unit ${APOLLO_ID} report 42`,
		);
		expect(await theReportsTab()).toHaveAttribute("aria-selected", "true");
	});

	it("opens a report of a unit two levels above the Teams on that unit's own level, never on the level below", async () => {
		renderThePortfolioPage(
			`/levels/3/units/${DIGITAL_ID}/reports/14`,
			"reader",
			DIGITAL_ID,
		);

		expect(await screen.findByTestId("report-view")).toHaveTextContent(
			`level 3 unit ${DIGITAL_ID} report 14`,
		);
		expect(
			screen.queryByText("This portfolio is unavailable"),
		).not.toBeInTheDocument();
	});

	it("opens the tab the address names, not a report, when that tab is not Reports", async () => {
		renderThePortfolioPage(`/levels/2/units/${APOLLO_ID}/metrics/42`, "reader");

		expect(
			await screen.findByTestId("portfolio-metrics-view"),
		).toBeInTheDocument();
		expect(screen.getByRole("tab", { name: "Metrics" })).toHaveAttribute(
			"aria-selected",
			"true",
		);
		expect(screen.queryByTestId("report-view")).not.toBeInTheDocument();
	});
});
