import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import type { ITerminology } from "../../../models/Terminology";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { createHeldMetricsService } from "../../../tests/HeldMetricsService";
import {
	createMockApiServiceContext,
	createMockBlackoutPeriodService,
	createMockLevelService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import PortfolioMetricsView from "./PortfolioMetricsView";

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canCreateTeam: true,
		canUpdateTeamData: true,
		canCreatePortfolio: true,
		canUpdatePortfolioData: true,
		licenseStatus: { canUsePremiumFeatures: true },
		maxTeamsWithoutPremium: 3,
		maxPortfoliosWithoutPremium: 1,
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

// The organization calls the items right above the Teams Epics and the items one level higher Initiatives.
const RENAMED_LEVELS: ILevel[] = [
	aLevel(1, "Team", "Teams", "Work Item", "Work Items"),
	aLevel(2, "Portfolio", "Portfolios", "Epic", "Epics"),
	aLevel(3, "Strategy", "Strategies", "Initiative", "Initiatives"),
];

const RENAMED_TERMS: ITerminology[] = [
	{
		id: 1,
		key: TERMINOLOGY_KEYS.FEATURE,
		defaultValue: "Feature",
		value: "Epic",
		description: "",
	},
	{
		id: 2,
		key: TERMINOLOGY_KEYS.FEATURES,
		defaultValue: "Features",
		value: "Epics",
		description: "",
	},
];

const STRATEGY_LEVEL = 3;

const theDigitalStrategy = () => {
	const unit = new Portfolio();
	unit.id = 12;
	unit.name = "Digital";
	return unit;
};

/** The Metrics tab of the Digital Strategy, on level 3, opened on its Flow Overview; its metrics answer as the service usually does. */
const openTheMetricsTabOfALevel3Unit = () => {
	const unit = theDigitalStrategy();
	localStorage.setItem(
		`lighthouse:metrics:portfolio:${unit.id}:category`,
		"flow-overview",
	);
	const levelService = createMockLevelService();
	levelService.getLevels = vi.fn().mockResolvedValue(RENAMED_LEVELS);
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi
		.fn()
		.mockResolvedValue(RENAMED_TERMS);
	const blackoutPeriodService = createMockBlackoutPeriodService();
	blackoutPeriodService.getAll = vi.fn().mockResolvedValue([]);
	const held = createHeldMetricsService("portfolio");

	render(
		<MemoryRouter>
			<QueryClientProvider
				client={
					new QueryClient({ defaultOptions: { queries: { retry: false } } })
				}
			>
				<ApiServiceContext.Provider
					value={{
						...createMockApiServiceContext({
							blackoutPeriodService,
							levelService,
							terminologyService,
						}),
						portfolioMetricsService: held.service as never,
					}}
				>
					<TerminologyProvider>
						<PortfolioMetricsView portfolio={unit} level={STRATEGY_LEVEL} />
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		</MemoryRouter>,
	);
	return held;
};

// A widget shows its title only once its data has arrived, and some reads are asked only after others answered.
const answerEveryReadAsUsual = async (
	held: ReturnType<typeof createHeldMetricsService>,
) => {
	const answerWhatIsWaiting = () => act(async () => held.answer());
	await answerWhatIsWaiting();
	await answerWhatIsWaiting();
	await answerWhatIsWaiting();
};

describe("PortfolioMetricsView of a unit above the level right above the Teams", () => {
	afterEach(() => {
		localStorage.clear();
	});

	it("names the unit's own items in its titles and chips, and sizes them by the items one level below", async () => {
		const held = openTheMetricsTabOfALevel3Unit();
		await answerEveryReadAsUsual(held);

		expect(
			await screen.findByText("Initiatives in Progress"),
		).toBeInTheDocument();
		expect(screen.queryByText("Epics in Progress")).not.toBeInTheDocument();
		expect(screen.getAllByText(/Size \(Epics\)/).length).toBeGreaterThan(0);
		expect(screen.queryByText(/Initiatives Size/)).not.toBeInTheDocument();
		expect(screen.queryByText("Portfolio & Features")).not.toBeInTheDocument();
	});
});
