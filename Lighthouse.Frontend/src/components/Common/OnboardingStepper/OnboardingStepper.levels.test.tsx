import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { pageFreshQueryKey } from "../../../hooks/pageFreshQueryKey";
import type { ILevel } from "../../../models/Levels/Level";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { settingsTabPath } from "../../../models/Settings/settingsAreas";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import OverviewDashboard from "../../../pages/Overview/OverviewDashboard";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockPortfolioService,
	createMockRbacService,
	createMockTeamService,
	createMockTerminologyService,
	createMockUpdateSubscriptionService,
	createMockWorkTrackingSystemService,
} from "../../../tests/MockApiServiceProvider";

const theLicense = vi.hoisted(() => ({ premium: true }));
const usageReported = vi.hoisted(() => ({ report: vi.fn() }));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		status: "ready",
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: true,
		licenseStatus: { canUsePremiumFeatures: theLicense.premium },
		maxTeamsWithoutPremium: 3,
		maxPortfoliosWithoutPremium: 1,
	}),
}));

vi.mock(
	"../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => usageReported.report,
	}),
);

const squads: ILevel = {
	level: 1,
	ordinal: 1,
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Task",
	itemPlural: "Tasks",
	unitCount: 0,
};

const portfolios: ILevel = {
	level: 2,
	ordinal: 2,
	unitSingular: "Portfolio",
	unitPlural: "Portfolios",
	itemSingular: "Feature",
	itemPlural: "Features",
	unitCount: 0,
};

const TWO_LEVEL_SENTENCE =
	"Squads work on Tasks, which roll up into Features of Portfolios.";
const ONE_LEVEL_SENTENCE = "Squads work on Tasks.";
const QUESTION = "Do you also group Squads into Portfolios?";
const YES = "Yes, Squads and Portfolios";
const SQUADS_ONLY =
	"Squads only — you can add the level above later in Organization.";
const RENAME = "Rename in Organization";

const aPortfolio = Object.assign(new Portfolio(), {
	id: 1,
	name: "Northwind Platform",
});

type Setup = {
	who: "premium admin" | "free-tier admin" | "team admin";
	levels: () => Promise<ILevel[]>;
	portfolios: Portfolio[];
	/** Runs when the level above is removed through the levels service. */
	onRemoved?: () => void;
};

/** The Overview of an installation with a connection and no Team yet, whose levels read answers as given. */
const openTheSetUp = (setup: Setup) => {
	theLicense.premium = setup.who !== "free-tier admin";
	const isSystemAdmin = setup.who !== "team admin";

	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn(setup.levels);
	levelService.removeLevelAbove = vi.fn(() => {
		setup.onRemoved?.();
		return Promise.resolve();
	});
	const rbacService = {
		...createMockRbacService(),
		getAuthorizationSummary: vi.fn().mockResolvedValue({
			isRbacEnabled: !isSystemAdmin,
			isSystemAdmin,
			canCreateTeam: true,
			canCreatePortfolio: true,
			adminTeamIds: [],
			adminPortfolioIds: [],
		}),
	};
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue([
		{
			id: 1,
			key: "team",
			defaultValue: "Team",
			description: "",
			value: "Squad",
		},
		{
			id: 2,
			key: "teams",
			defaultValue: "Teams",
			description: "",
			value: "Squads",
		},
		{
			id: 3,
			key: "portfolio",
			defaultValue: "Portfolio",
			description: "",
			value: "Portfolio",
		},
		{
			id: 4,
			key: "portfolios",
			defaultValue: "Portfolios",
			description: "",
			value: "Portfolios",
		},
	]);
	const workTrackingSystemService = {
		...createMockWorkTrackingSystemService(),
		getConfiguredWorkTrackingSystems: vi.fn().mockResolvedValue([
			new WorkTrackingSystemConnection({
				id: 1,
				name: "Northwind Jira",
				workTrackingSystem: "Jira",
				options: [],
			}),
		]),
		getWorkTrackingSystems: vi.fn().mockResolvedValue([]),
	};
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	render(
		<QueryClientProvider client={queryClient}>
			<MemoryRouter>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						levelService,
						rbacService,
						terminologyService,
						portfolioService: {
							...createMockPortfolioService(),
							getPortfolios: vi.fn().mockResolvedValue(setup.portfolios),
						},
						teamService: {
							...createMockTeamService(),
							getTeams: vi.fn().mockResolvedValue([]),
						},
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

const twoLevels = () => Promise.resolve([squads, portfolios]);

const noPortfolio = { portfolios: [] as Portfolio[] };

const theStepsShow = async () => {
	await screen.findByText("Get Started");
	await screen.findAllByText("Add Squad");
};

const noSentenceAndNoChoice = () => {
	expect(screen.queryByText(/work on/)).toBeNull();
	expect(screen.queryByText(QUESTION)).toBeNull();
	expect(screen.queryByText(RENAME)).toBeNull();
};

describe("The first-run set-up", () => {
	beforeEach(() => {
		usageReported.report.mockClear();
	});

	it("shows a Premium System Admin the two levels in the configured words, a way to rename them, and the Teams-only choice", async () => {
		openTheSetUp({ who: "premium admin", levels: twoLevels, ...noPortfolio });

		expect(await screen.findByText(TWO_LEVEL_SENTENCE)).toBeInTheDocument();
		expect(screen.getByRole("link", { name: RENAME })).toHaveAttribute(
			"href",
			settingsTabPath("organization", "terminology"),
		);
		expect(screen.getByText(QUESTION)).toBeInTheDocument();
		expect(screen.getByText(YES)).toBeInTheDocument();
		expect(screen.getByText(SQUADS_ONLY)).toBeInTheDocument();
		expect(screen.getAllByText("Add Portfolio").length).toBeGreaterThan(0);
	});

	it("offers a System Admin on the free tier the sentence and the choice but no rename", async () => {
		openTheSetUp({ who: "free-tier admin", levels: twoLevels, ...noPortfolio });

		expect(await screen.findByText(TWO_LEVEL_SENTENCE)).toBeInTheDocument();
		expect(screen.getByText(QUESTION)).toBeInTheDocument();
		expect(screen.queryByText(RENAME)).toBeNull();
	});

	it("shows a Team Admin no sentence, no rename and no choice", async () => {
		const { levelService } = openTheSetUp({
			who: "team admin",
			levels: twoLevels,
			...noPortfolio,
		});

		await waitFor(() => expect(levelService.getLevels).toHaveBeenCalled());
		await screen.findByTestId("overview-filter-bar");

		noSentenceAndNoChoice();
	});

	it("removes the level above, reports it, and shows the shorter sentence and no Portfolio step when the System Admin chooses Teams only", async () => {
		const flow = { levels: [squads, portfolios] };
		const { levelService } = openTheSetUp({
			who: "premium admin",
			levels: () => Promise.resolve(flow.levels),
			onRemoved: () => {
				flow.levels = [squads];
			},
			...noPortfolio,
		});
		await screen.findByText(TWO_LEVEL_SENTENCE);

		await userEvent.setup().click(screen.getByText(SQUADS_ONLY));

		expect(await screen.findByText(ONE_LEVEL_SENTENCE)).toBeInTheDocument();
		expect(levelService.removeLevelAbove).toHaveBeenCalledTimes(1);
		expect(usageReported.report).toHaveBeenCalledWith({
			name: UsageDataEventName.LevelRemoved,
			levelPlace: "Second",
		});
		expect(screen.queryByText(QUESTION)).toBeNull();
		expect(screen.queryByText("Add Portfolio")).toBeNull();
	});

	it("changes nothing when the System Admin chooses to have Teams and Portfolios", async () => {
		const { levelService } = openTheSetUp({
			who: "premium admin",
			levels: twoLevels,
			...noPortfolio,
		});
		await screen.findByText(TWO_LEVEL_SENTENCE);

		await userEvent.setup().click(screen.getByText(YES));

		expect(levelService.removeLevelAbove).not.toHaveBeenCalled();
		expect(levelService.addLevelOnTop).not.toHaveBeenCalled();
		expect(levelService.renameLevel).not.toHaveBeenCalled();
		expect(levelService.dismissTypeOnBothLevels).not.toHaveBeenCalled();
		expect(usageReported.report).not.toHaveBeenCalled();
		expect(screen.getByText(TWO_LEVEL_SENTENCE)).toBeInTheDocument();
		expect(screen.getAllByText("Add Portfolio").length).toBeGreaterThan(0);
	});

	it("asks no Teams-only question once a Portfolio exists", async () => {
		openTheSetUp({
			who: "premium admin",
			levels: twoLevels,
			portfolios: [aPortfolio],
		});

		expect(await screen.findByText(TWO_LEVEL_SENTENCE)).toBeInTheDocument();
		expect(await screen.findByText(aPortfolio.name)).toBeInTheDocument();
		expect(screen.queryByText(QUESTION)).toBeNull();
		expect(screen.queryByText(SQUADS_ONLY)).toBeNull();
	});

	it("shows the shorter sentence and no question while the organization already works with Teams only", async () => {
		openTheSetUp({
			who: "premium admin",
			levels: () => Promise.resolve([squads]),
			...noPortfolio,
		});

		expect(await screen.findByText(ONE_LEVEL_SENTENCE)).toBeInTheDocument();
		expect(screen.queryByText(QUESTION)).toBeNull();
		expect(screen.queryByText("Add Portfolio")).toBeNull();
	});

	it("names every level, from the Squads up, in the sentence of an organization with four levels", async () => {
		const valueStreams: ILevel = {
			level: 4 as ILevel["level"],
			ordinal: 2,
			unitSingular: "Value Stream",
			unitPlural: "Value Streams",
			itemSingular: "Capability",
			itemPlural: "Capabilities",
			unitCount: 0,
		};
		const programs: ILevel = {
			level: 3 as ILevel["level"],
			ordinal: 4,
			unitSingular: "Program",
			unitPlural: "Programs",
			itemSingular: "Change",
			itemPlural: "Changes",
			unitCount: 0,
		};
		openTheSetUp({
			who: "premium admin",
			levels: () =>
				Promise.resolve([
					programs,
					squads,
					{ ...portfolios, ordinal: 3 },
					valueStreams,
				]),
			...noPortfolio,
		});

		const sentence = (await screen.findByText(/work on/)).textContent ?? "";
		const named = [
			"Squads",
			"Tasks",
			"Value Streams",
			"Capabilities",
			"Portfolios",
			"Features",
			"Programs",
			"Changes",
		];
		expect(
			named.filter((word) => !sentence.includes(word)),
			`The set-up sentence reads "${sentence}"; it must name the units and items of every level, not only two.`,
		).toEqual([]);
		expect(
			named
				.filter((_, index) => index % 2 === 0)
				.map((word) => sentence.indexOf(word)),
			`The set-up sentence reads "${sentence}"; it names the levels from the Squads up, in the order they sit.`,
		).toEqual(
			named
				.filter((_, index) => index % 2 === 0)
				.map((word) => sentence.indexOf(word))
				.sort((a, b) => a - b),
		);
	});

	it("shows the steps without sentence and choice when the levels cannot be loaded", async () => {
		const { queryClient } = openTheSetUp({
			who: "premium admin",
			levels: () => Promise.reject(new Error("refused")),
			...noPortfolio,
		});
		await waitFor(() =>
			expect(
				queryClient.getQueryState(pageFreshQueryKey(["levels"]))?.status,
			).toBe("error"),
		);

		await theStepsShow();

		noSentenceAndNoChoice();
	});

	it("shows the steps without sentence and choice while the levels are on their way", async () => {
		const { levelService } = openTheSetUp({
			who: "premium admin",
			levels: () => new Promise<never>(() => {}),
			...noPortfolio,
		});
		await waitFor(() => expect(levelService.getLevels).toHaveBeenCalled());

		await theStepsShow();

		noSentenceAndNoChoice();
	});
});
