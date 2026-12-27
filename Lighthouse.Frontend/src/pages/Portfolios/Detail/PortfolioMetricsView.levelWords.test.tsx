import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import type { ITerminology } from "../../../models/Terminology";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import { createHeldMetricsService } from "../../../tests/HeldMetricsService";
import {
	createMockApiServiceContext,
	createMockBlackoutPeriodService,
	createMockLevelService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import PortfolioMetricsView from "./PortfolioMetricsView";

vi.mock(
	"../../../services/Api/askGraphQl",
	() => import("../../../tests/flowMetricsFromService"),
);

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

const PORTFOLIO_LEVEL = 2;
const STRATEGY_LEVEL = 3;

const theDigitalStrategy = () => {
	const unit = new Portfolio();
	unit.id = 12;
	unit.name = "Digital";
	return unit;
};

/** The Metrics tab of the Digital unit on the given level, opened on the given category; its metrics wait to be answered. */
const openTheMetricsTab = (
	level: number,
	category: "flow-overview" | "predictability",
) => {
	const unit = theDigitalStrategy();
	localStorage.setItem(
		`lighthouse:metrics:portfolio:${unit.id}:category`,
		category,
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
	flowMetricsComeFrom(held.service);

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
						<PortfolioMetricsView portfolio={unit} level={level} />
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		</MemoryRouter>,
	);
	return held;
};

// What the service answers for the size process behaviour chart when no closed item in the range has a size.
const noClosedItemWithASize = {
	status: "InsufficientData",
	statusReason:
		"No closed features with a non-zero size were found in the selected date range.",
	xAxisKind: "DateTime",
	average: 0,
	upperNaturalProcessLimit: 0,
	lowerNaturalProcessLimit: 0,
	baselineConfigured: false,
	dataPoints: [],
};

const cardAround = (title: HTMLElement): HTMLElement => {
	const card = title.closest<HTMLElement>(".MuiCard-root");
	if (card === null) {
		throw new Error(
			`Expected the title "${title.textContent}" to sit on a card, but it has none; the test reads the card's empty text.`,
		);
	}
	return card;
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

	it("names the unit's own items in its titles, chips and size percentiles, also when none has a size", async () => {
		const held = openTheMetricsTab(STRATEGY_LEVEL, "flow-overview");
		await answerEveryReadAsUsual(held);

		expect(
			await screen.findByText("Initiatives in Progress"),
		).toBeInTheDocument();
		expect(screen.queryByText("Epics in Progress")).not.toBeInTheDocument();
		expect(screen.queryByText("Portfolio & Features")).not.toBeInTheDocument();
		expect(screen.queryByText(/Size \(Epics\)/)).not.toBeInTheDocument();
		const sizePercentiles = cardAround(
			screen.getByText("Initiatives Size Percentiles"),
		);
		expect(sizePercentiles).toHaveTextContent(
			/No closed Initiatives with a non-zero size were found/,
		);
		expect(sizePercentiles).not.toHaveTextContent(/Epics|features/);
	});

	it("titles its size process behaviour chart and tab with its own items, and says so when none has a size", async () => {
		const held = openTheMetricsTab(STRATEGY_LEVEL, "predictability");
		await act(async () =>
			held.answer({ method: "getFeatureSizePbc" }, noClosedItemWithASize),
		);
		await answerEveryReadAsUsual(held);

		expect(
			within(
				await screen.findByRole("group", {
					name: "Process behaviour metric type",
				}),
			).getByText("Initiatives Size"),
		).toBeInTheDocument();
		const sizeChart = cardAround(
			screen.getByText("Initiatives Size Process Behaviour Chart"),
		);
		expect(sizeChart).toHaveTextContent(
			/No closed Initiatives with a non-zero size were found/,
		);
		expect(sizeChart).not.toHaveTextContent(/Epics|features/);
		expect(screen.queryByText(/Size \(Epics\)/)).not.toBeInTheDocument();
	});
});

describe("PortfolioMetricsView of a unit right above the Teams", () => {
	afterEach(() => {
		localStorage.clear();
	});

	it("titles the size percentiles with its own items", async () => {
		const held = openTheMetricsTab(PORTFOLIO_LEVEL, "flow-overview");
		await answerEveryReadAsUsual(held);

		expect(
			await screen.findByText("Epics Size Percentiles"),
		).toBeInTheDocument();
	});
});
