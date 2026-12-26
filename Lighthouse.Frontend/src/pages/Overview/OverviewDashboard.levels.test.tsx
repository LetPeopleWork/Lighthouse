import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { pageFreshQueryKey } from "../../hooks/pageFreshQueryKey";
import type { ILevel } from "../../models/Levels/Level";
import type { Portfolio } from "../../models/Portfolio/Portfolio";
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
	level: 1,
	ordinal: 1,
	unitSingular: "Team",
	unitPlural: "Teams",
	itemSingular: "Work Item",
	itemPlural: "Work Items",
	unitCount: 1,
};

const levelTwo: ILevel = {
	level: 2,
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
	unitCount: 0,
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

/** An answer the test gives when it is ready to. */
const answeredLater = <T,>() => {
	let resolve: (answer: T) => void = () => {};
	const promise = new Promise<T>((settle) => {
		resolve = settle;
	});
	return { promise, resolve };
};

type Levels = () => Promise<ILevel[]>;
type Portfolios = () => Promise<Portfolio[]>;

const noPortfolios: Portfolios = () => Promise.resolve([]);

/** The Overview of an installation with one Team, whose levels and Portfolios reads answer as given. */
const openTheOverview = (
	levels: Levels,
	portfolios: Portfolios = noPortfolios,
) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(levels);
	const portfolioService = createMockPortfolioService();
	portfolioService.getPortfolios = vi.fn(portfolios);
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

/**
 * Get Started counts the units, so before they are known it would tell a finished installation to add the unit it
 * already has, and vanish a moment later.
 */
describe("Get Started on the OverviewDashboard", () => {
	const bothLevels = () => Promise.resolve([levelOne, levelTwo]);
	const getStarted = () => screen.queryByTestId("onboarding-stepper");

	it("stays hidden until the units above the Teams have arrived", async () => {
		const portfolios = answeredLater<Portfolio[]>();
		openTheOverview(bothLevels, () => portfolios.promise);

		await screen.findByText("Payments");
		expect(getStarted()).not.toBeInTheDocument();

		await act(async () => portfolios.resolve([]));
		expect(await screen.findByTestId("onboarding-stepper")).toBeVisible();
	});

	it("stays hidden until the levels have arrived", async () => {
		const levels = answeredLater<ILevel[]>();
		openTheOverview(() => levels.promise);

		await screen.findByText("Payments");
		expect(getStarted()).not.toBeInTheDocument();

		await act(async () => levels.resolve([levelOne, levelTwo]));
		expect(await screen.findByTestId("onboarding-stepper")).toBeVisible();
	});

	it("stays hidden when the units above the Teams could not be loaded", async () => {
		const { queryClient } = openTheOverview(bothLevels, () =>
			Promise.reject(new Error("outage")),
		);

		await screen.findByText("Payments");
		await waitFor(() =>
			expect(
				queryClient.getQueryState(pageFreshQueryKey(["units-of-level", 2]))
					?.status,
			).toBe("error"),
		);

		expect(getStarted()).not.toBeInTheDocument();
	});
});
