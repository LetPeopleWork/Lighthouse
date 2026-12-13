import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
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

vi.mock("../../components/Common/OnboardingStepper/OnboardingStepper", () => ({
	default: () => null,
}));

const navigate = vi.fn();
vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => navigate,
}));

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
		.mockResolvedValue([{ id: 1, name: "Connection" }]);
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

describe("OverviewDashboard adding a unit", () => {
	afterEach(() => navigate.mockClear());

	it("opens the page that creates a unit of the level whose Add button was pressed", async () => {
		openTheOverview(neverAnswered);

		fireEvent.click(
			(await screen.findAllByRole("button", { name: "Add Portfolio" }))[0],
		);
		expect(navigate).toHaveBeenLastCalledWith("/levels/2/units/new");

		fireEvent.click(
			(await screen.findAllByRole("button", { name: "Add Team" }))[0],
		);
		expect(navigate).toHaveBeenLastCalledWith("/levels/1/units/new");
	});
});
