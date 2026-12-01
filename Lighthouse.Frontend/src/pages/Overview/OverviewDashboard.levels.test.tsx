import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { pageFreshQueryKey } from "../../hooks/pageFreshQueryKey";
import type { ILevel } from "../../models/Levels/Level";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockPortfolioService,
	createMockRbacService,
	createMockTeamService,
	createMockUpdateSubscriptionService,
	createMockWorkTrackingSystemService,
} from "../../tests/MockApiServiceProvider";
import OverviewDashboard from "./OverviewDashboard";

vi.mock("../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canCreatePortfolio: true,
		createPortfolioTooltip: "",
		status: "ready",
		canCreateTeam: true,
		createTeamTooltip: "",
	}),
}));

const levelOne: ILevel = {
	level: "Team",
	ordinal: 1,
	unitSingular: "Team",
	unitPlural: "Teams",
	itemSingular: "Work Item",
	itemPlural: "Work Items",
	unitCount: 1,
};

const aTeam = {
	id: 1,
	name: "Payments",
	tags: [],
	features: [],
	projects: [],
	lastUpdated: new Date(),
	serviceLevelExpectationProbability: 0,
	serviceLevelExpectationRange: 0,
	systemWIPLimit: 0,
	remainingFeatures: 0,
	featureWip: 1,
	useFixedDatesForThroughput: false,
	throughputStartDate: new Date(),
	throughputEndDate: new Date(),
};

const neverAnswered = () => new Promise<never>(() => {});

type Levels = () => Promise<ILevel[]>;

/** The Overview of an installation with one Team and no Portfolio, whose levels read answers as given. */
const openTheOverview = (levels: Levels) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(levels);
	const portfolioService = createMockPortfolioService();
	portfolioService.getPortfolios = vi.fn().mockResolvedValue([]);
	const teamService = createMockTeamService();
	teamService.getTeams = vi.fn().mockResolvedValue([aTeam]);
	const workTrackingSystemService = createMockWorkTrackingSystemService();
	workTrackingSystemService.getConfiguredWorkTrackingSystems = vi
		.fn()
		.mockResolvedValue([]);
	workTrackingSystemService.getWorkTrackingSystems = vi
		.fn()
		.mockResolvedValue([]);
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	render(
		<QueryClientProvider client={queryClient}>
			<MemoryRouter>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						levelService,
						portfolioService,
						teamService,
						rbacService: createMockRbacService(),
						updateSubscriptionService: createMockUpdateSubscriptionService(),
						workTrackingSystemService,
					})}
				>
					<TerminologyProvider>
						<OverviewDashboard />
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
	return { levelService, queryClient };
};

const twoLevelLookShown = () => {
	expect(screen.getAllByText("Add Portfolio").length).toBeGreaterThan(0);
	expect(screen.getAllByText("Portfolios").length).toBeGreaterThan(0);
};

/**
 * While Lighthouse holds the Teams only, the Overview offers no Portfolios and no way to add one. While the levels
 * are on their way, or when they could not be read, it keeps the two-level look, so an installation with two levels
 * never flashes a Teams-only Overview.
 */
describe("OverviewDashboard with the Teams only", () => {
	it("shows no Portfolios and no Add Portfolio once the levels say there is one level", async () => {
		const { levelService } = openTheOverview(() => Promise.resolve([levelOne]));

		await waitFor(() => expect(levelService.getLevels).toHaveBeenCalled());
		await screen.findAllByText("Add Team");

		await waitFor(() => {
			expect(screen.queryAllByText("Add Portfolio")).toHaveLength(0);
			expect(screen.queryAllByText("Portfolios")).toHaveLength(0);
		});
	});

	it("keeps Portfolios and Add Portfolio while the levels are on their way", async () => {
		const { levelService } = openTheOverview(neverAnswered);

		await waitFor(() => expect(levelService.getLevels).toHaveBeenCalled());
		await screen.findAllByText("Add Team");

		twoLevelLookShown();
	});

	it("keeps Portfolios and Add Portfolio when the levels could not be read", async () => {
		const { queryClient } = openTheOverview(() =>
			Promise.reject(new Error("refused")),
		);

		await waitFor(() =>
			expect(
				queryClient.getQueryState(pageFreshQueryKey(["levels"]))?.status,
			).toBe("error"),
		);
		await screen.findAllByText("Add Team");

		twoLevelLookShown();
	});
});
