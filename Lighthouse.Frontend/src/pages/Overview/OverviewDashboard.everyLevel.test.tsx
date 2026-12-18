import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../models/Levels/Level";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import type { IUnitService } from "../../services/Api/UnitService";
import { TerminologyProvider } from "../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockRbacService,
	createMockUnitService,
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

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

const THREE_LEVELS: ILevel[] = [
	aLevel(1, "Team", "Teams", "Work Item", "Work Items"),
	aLevel(2, "Portfolio", "Portfolios", "Feature", "Features"),
	aLevel(3, "Program", "Programs", "Change", "Changes"),
];

const aUnit = (id: number, name: string) => ({
	id,
	name,
	tags: [],
	features: [],
	projects: [],
	involvedTeams: [],
	lastUpdated: new Date(),
	serviceLevelExpectationProbability: 0,
	serviceLevelExpectationRange: 0,
	systemWIPLimit: 0,
	remainingFeatures: 0,
	featureWip: 1,
	useFixedDatesForThroughput: false,
	throughputStartDate: new Date(),
	throughputEndDate: new Date(),
});

const UNITS_BY_LEVEL: Record<number, ReturnType<typeof aUnit>[]> = {
	1: [aUnit(1, "Payments Team")],
	2: [aUnit(2, "Checkout")],
	3: [aUnit(12, "Digital")],
};

const withItemCount = (
	unit: ReturnType<typeof aUnit>,
	remainingFeatures: number,
) => ({
	...unit,
	remainingFeatures,
});

const COUNTED_UNITS_BY_LEVEL: Record<number, ReturnType<typeof aUnit>[]> = {
	1: [withItemCount(aUnit(1, "Payments Team"), 5)],
	2: [withItemCount(aUnit(2, "Checkout"), 12)],
	3: [withItemCount(aUnit(12, "Digital"), 3)],
};

type ListOfLevel = (level: number) => Promise<ReturnType<typeof aUnit>[]>;

const everyLevelAnswers: ListOfLevel = (level) =>
	Promise.resolve(UNITS_BY_LEVEL[level] ?? []);

const everyLevelAnswersWithItsCounts: ListOfLevel = (level) =>
	Promise.resolve(COUNTED_UNITS_BY_LEVEL[level] ?? []);

const theProgramsListNeverAnswers: ListOfLevel = (level) =>
	level === 3 ? new Promise<never>(() => {}) : everyLevelAnswers(level);

const theProgramsListFails: ListOfLevel = (level) =>
	level === 3 ? Promise.reject(new Error("refused")) : everyLevelAnswers(level);

const WhereThePageIs = () => (
	<div data-testid="address">{useLocation().pathname}</div>
);

/** The Overview of an installation with Teams, Portfolios and Programs, whose unit lists answer per level as given. */
const openTheOverview = (listOfLevel: ListOfLevel) => {
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn().mockResolvedValue(THREE_LEVELS);
	const unitService: IUnitService = {
		...createMockUnitService(),
		listUnits: vi.fn(listOfLevel) as unknown as IUnitService["listUnits"],
	};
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
			<MemoryRouter initialEntries={["/"]}>
				<ApiServiceContext.Provider
					value={{
						...createMockApiServiceContext({
							levelService,
							rbacService: createMockRbacService(),
							updateSubscriptionService: createMockUpdateSubscriptionService(),
							workTrackingSystemService,
						}),
						unitService,
					}}
				>
					<TerminologyProvider>
						<Routes>
							<Route path="/" element={<OverviewDashboard />} />
							<Route path="*" element={<WhereThePageIs />} />
						</Routes>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
	return { unitService };
};

const LEVEL_TITLES = ["Programs", "Portfolios", "Teams"];

const levelTitlesInOrder = () =>
	screen
		.getAllByRole("heading")
		.map((heading) => heading.textContent ?? "")
		.filter((title) => LEVEL_TITLES.includes(title));

const titleRowOf = async (levelTitle: string): Promise<HTMLElement> => {
	const heading = await screen.findByRole("heading", { name: levelTitle });
	const row = heading.parentElement;
	if (!row) {
		throw new Error(`The title ${levelTitle} has no title row around it`);
	}
	return row;
};

/**
 * The Overview shows one table per level, the highest level first, each named with its level's words and
 * with its own Add button in its title row. While a level's list is on its way it shows a spinner, and when
 * the list could not be loaded it says so, never an empty table, and the other levels still show theirs.
 */
describe("OverviewDashboard with a level above the Portfolios", () => {
	it("shows one table per level, highest first, each with its own Add button and its units", async () => {
		openTheOverview(everyLevelAnswers);

		expect(await screen.findByText("Digital")).toBeInTheDocument();
		expect(levelTitlesInOrder()).toEqual(LEVEL_TITLES);
		const titleRows = await Promise.all(
			["Programs", "Portfolios", "Teams"].map(titleRowOf),
		);
		expect(
			titleRows.map(
				(row) => within(row).getByRole("button", { name: /^Add / }).textContent,
			),
		).toEqual(["Add Program", "Add Portfolio", "Add Team"]);
		expect(screen.getByText("Checkout")).toBeInTheDocument();
		expect(screen.getByText("Payments Team")).toBeInTheDocument();
	});

	it("opens the page that creates a Program from the Add button of the Programs", async () => {
		openTheOverview(everyLevelAnswers);

		fireEvent.click(
			within(await titleRowOf("Programs")).getByRole("button", {
				name: "Add Program",
			}),
		);

		expect(await screen.findByTestId("address")).toHaveTextContent(
			"/levels/3/units/new",
		);
	});

	it("shows a spinner, never an empty table, while the Programs are on their way", async () => {
		const { unitService } = openTheOverview(theProgramsListNeverAnswers);
		await waitFor(() => expect(unitService.listUnits).toHaveBeenCalledWith(3));

		expect(
			screen.getByTestId("loading-animation-progress-indicator"),
		).toBeInTheDocument();
		expect(screen.queryByText("No Programs found.")).not.toBeInTheDocument();
		expect(screen.queryByText("Digital")).not.toBeInTheDocument();
	});

	it("says the Programs could not be loaded, never an empty table, and still shows the other levels", async () => {
		openTheOverview(theProgramsListFails);

		expect(
			await screen.findByTestId("loading-animation-error-message"),
		).toBeInTheDocument();
		expect(await screen.findByText("Checkout")).toBeInTheDocument();
		expect(screen.getByText("Payments Team")).toBeInTheDocument();
		expect(screen.queryByText("No Programs found.")).not.toBeInTheDocument();
	});

	it("counts each level's own items in its own words, the Teams in the words of the items right above them", async () => {
		openTheOverview(everyLevelAnswersWithItsCounts);

		expect(await screen.findByText("3 Changes")).toBeInTheDocument();
		expect(screen.getByText("12 Features")).toBeInTheDocument();
		expect(screen.getByText("5 Features")).toBeInTheDocument();
		expect(screen.queryByText("3 Features")).not.toBeInTheDocument();
	});

	it("asks for a search with the one word Search", async () => {
		openTheOverview(everyLevelAnswers);

		expect(await screen.findByText("Digital")).toBeInTheDocument();
		expect(screen.getByPlaceholderText("Search")).toBeInTheDocument();
	});
});
