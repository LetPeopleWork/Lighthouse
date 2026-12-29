import { act, fireEvent, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import dayjs from "dayjs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockTeamService,
} from "../../../tests/MockApiServiceProvider";
import {
	answerTheRealityCheckWith,
	aRealityCheckAnswer,
	OCEAN_EXPLORER,
	readingOf,
	setMatchMedia,
	tabUntilFocused,
	theRealityCheckDialog,
} from "../../../tests/RealityCheckFixture";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import TeamForecastView from "./TeamForecastView";

/**
 * Where the reality check is started. "Run reality check" moves under the Forecast
 * Backtesting inputs - after the date fields, the historical-window control and, when shown, the filter
 * switch - and above any single back-test result, with an info icon before it that says in plain words
 * what the check does.
 *
 * Unlike the other reality-check specs this file renders the real back-test forecaster, because where the
 * button sits among its inputs is the thing asserted. Only the back-test's result display and chart are
 * stood in for. What the specs need from the markup: the icon is a button named "What does the reality
 * check do?", whose tooltip describes it (the name stays the question), and it opens nothing.
 */

const THE_QUESTION = "What does the reality check do?";

const { terms } = vi.hoisted(() => ({
	terms: new Map<string, string>(),
}));

vi.mock("../../../services/Api/askGraphQl", async (importOriginal) => ({
	...(await importOriginal<object>()),
	// The backtest is the one question answered here, and no test may ask a real server.
	askGraphQl: async (document: unknown) =>
		String(document).includes("query Backtest(")
			? {
					unit: {
						backtest: { backtest: aBacktestAsAnswered(), refusal: null },
					},
				}
			: new Promise(() => {}),
}));

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => terms.get(key) ?? key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canUseNewItemForecaster: true,
		newItemForecasterTooltip: "",
		isLoading: false,
		licenseStatus: {
			hasLicense: true,
			isValid: true,
			canUsePremiumFeatures: true,
		},
	}),
}));

vi.mock("../../../components/Common/InputGroup/InputGroup", () => ({
	default: ({
		title,
		children,
	}: {
		title: string;
		children: React.ReactNode;
	}) => (
		<section aria-label={title}>
			<h2>{title}</h2>
			{children}
		</section>
	),
}));

vi.mock("../../../modules/forecasting/manual/ManualForecaster", () => ({
	default: () => <div data-testid="manual-forecaster" />,
}));

vi.mock("../../../modules/forecasting/new-items/NewItemForecaster", () => ({
	default: () => <div data-testid="new-item-forecaster" />,
}));

vi.mock("../../../modules/forecasting/backtest/BacktestResultDisplay", () => ({
	default: () => <div data-testid="backtest-result-display" />,
}));

vi.mock("../../../components/Common/Charts/BarRunChart", () => ({
	default: () => <div data-testid="bar-run-chart" />,
}));

const runRealityCheck = vi.fn();

const aDay = (daysAgo: number) =>
	dayjs().subtract(daysAgo, "day").format("YYYY-MM-DD");

// Hoisted with the stand-in that uses it.
function aBacktestAsAnswered() {
	return {
		startDate: aDay(31),
		endDate: aDay(0),
		historicalStartDate: aDay(76),
		historicalEndDate: aDay(32),
		percentiles: [
			{ percentile: 50, count: 10 },
			{ percentile: 70, count: 12 },
			{ percentile: 85, count: 15 },
			{ percentile: 95, count: 18 },
		],
		actualThroughput: 12,
		filterApplied: false,
		excludedSummary: null,
	};
}

const aTeamServiceWithoutAForecastFilter = () => {
	const teamService = createMockTeamService();
	vi.mocked(teamService.getTeamSettings).mockResolvedValue({} as ITeamSettings);
	return teamService;
};

/** The Forecasts tab with the real back-test forecaster; returns the Forecast Backtesting group. */
const renderTheForecastTabWithItsBacktestInputs = (
	teamService = aTeamServiceWithoutAForecastFilter(),
): HTMLElement => {
	const forecastService = {
		runManualForecast: vi.fn(),
		runItemPrediction: vi.fn().mockResolvedValue({}),
	};
	answerTheRealityCheckWith(runRealityCheck);

	render(
		<SnackbarErrorHandler>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					forecastService:
						forecastService as unknown as IApiServiceContext["forecastService"],
					teamService,
				})}
			>
				<TeamForecastView team={OCEAN_EXPLORER} />
			</ApiServiceContext.Provider>
		</SnackbarErrorHandler>,
	);

	return screen.getByRole("region", { name: "Forecast Backtesting" });
};

const theTrigger = (group: HTMLElement) =>
	within(group).getByRole("button", { name: /^run reality check$/i });

const follows = (earlier: Element, later: Element): boolean =>
	(earlier.compareDocumentPosition(later) &
		Node.DOCUMENT_POSITION_FOLLOWING) !==
	0;

beforeEach(() => {
	vi.clearAllMocks();
	setMatchMedia(false);
	terms.clear();
	terms.set(TERMINOLOGY_KEYS.TEAM, "Team");
	terms.set(TERMINOLOGY_KEYS.WORK_ITEMS, "Work Items");
	terms.set(TERMINOLOGY_KEYS.WORK_ITEM, "Work Item");
	terms.set(TERMINOLOGY_KEYS.THROUGHPUT, "Throughput");
	runRealityCheck.mockResolvedValue(aRealityCheckAnswer());
});

describe("the check is started from under the back-test inputs", () => {
	// Green today and after the trigger moves: the single back-test keeps working beside its new neighbour, and this
	// is also what proves the harness can bring a back-test result into the group.
	it(`the single back-test beside the check still shows its result once an input changes`, async () => {
		const group = renderTheForecastTabWithItsBacktestInputs();

		fireEvent.change(
			within(group).getByLabelText(/Historical Window \(Days\)/i),
			{ target: { value: "45" } },
		);

		expect(
			await within(group).findByRole(
				"tablist",
				{ name: "Backtest result tabs" },
				{ timeout: 3000 },
			),
		).toBeInTheDocument();
		expect(theTrigger(group)).toBeInTheDocument();
	});

	it(`"Run reality check" sits after the back-test inputs, with its explanation just before it, and above a single back-test result once there is one`, async () => {
		const group = renderTheForecastTabWithItsBacktestInputs();
		const windowField = within(group).getByLabelText(
			/Historical Window \(Days\)/i,
		);
		const trigger = theTrigger(group);

		expect(follows(windowField, trigger)).toBe(true);
		const explanation = within(group).getByRole("button", {
			name: THE_QUESTION,
		});
		expect(follows(windowField, explanation)).toBe(true);
		expect(follows(explanation, trigger)).toBe(true);

		fireEvent.change(windowField, { target: { value: "45" } });
		const result = await within(group).findByRole(
			"tablist",
			{ name: "Backtest result tabs" },
			{ timeout: 3000 },
		);
		expect(follows(trigger, result)).toBe(true);
	});

	it(`with the forecast filter switch shown, the trigger comes after the switch too`, async () => {
		const teamService = createMockTeamService();
		const settings = Promise.resolve({
			forecastFilterRuleSetJson: JSON.stringify({ conditions: [{}] }),
		} as ITeamSettings);
		vi.mocked(teamService.getTeamSettings).mockReturnValue(settings);
		const group = renderTheForecastTabWithItsBacktestInputs(teamService);
		await act(async () => {
			await settings;
		});

		const filterSwitch = await within(group).findByLabelText(
			/^Use filtered Throughput$/,
		);
		expect(follows(filterSwitch, theTrigger(group))).toBe(true);
	});

	it.each([
		{ how: "keyboard focus", arriveAt: tabUntilFocused },
		{
			how: "hover",
			arriveAt: (element: HTMLElement) => userEvent.hover(element),
		},
	])(
		`on $how the info icon explains in plain words what the check does, and keeps the question as its name`,
		async ({ arriveAt }) => {
			const group = renderTheForecastTabWithItsBacktestInputs();
			const explanation = within(group).getByRole("button", {
				name: THE_QUESTION,
			});

			await arriveAt(explanation);
			const tooltip = await screen.findByRole("tooltip");

			expect(readingOf(tooltip)).toBe(
				"Replays this Team's recent forecasts — each recent period, forecast from several sampling windows — and compares every one with the Work Items actually completed.",
			);
			expect(explanation).toHaveAccessibleName(THE_QUESTION);
			expect(explanation).toHaveAccessibleDescription(readingOf(tooltip));
		},
	);

	it(`pressing the info icon opens nothing and runs no check`, async () => {
		const group = renderTheForecastTabWithItsBacktestInputs();

		const explanation = within(group).getByRole("button", {
			name: THE_QUESTION,
		});

		await userEvent.click(explanation);

		expect(screen.queryByRole("dialog")).toBeNull();
		expect(document.body.querySelector(".MuiPopover-root")).toBeNull();
		expect(explanation).not.toHaveAttribute("aria-expanded", "true");
		expect(runRealityCheck).not.toHaveBeenCalled();
	});

	it(`pressing "Run reality check" from its new place still opens the dialog and runs one check`, async () => {
		const group = renderTheForecastTabWithItsBacktestInputs();
		const explanation = within(group).getByRole("button", {
			name: THE_QUESTION,
		});

		await userEvent.click(theTrigger(group));

		expect(await theRealityCheckDialog()).toBeInTheDocument();
		expect(runRealityCheck).toHaveBeenCalledTimes(1);
		expect(explanation).toBeInTheDocument();
	});

	it(`the explanation speaks the instance's own words for Team and Work Items`, async () => {
		terms.set(TERMINOLOGY_KEYS.TEAM, "Squad");
		terms.set(TERMINOLOGY_KEYS.WORK_ITEMS, "Tickets");
		const group = renderTheForecastTabWithItsBacktestInputs();

		await tabUntilFocused(
			within(group).getByRole("button", { name: THE_QUESTION }),
		);
		const tooltip = await screen.findByRole("tooltip");

		expect(readingOf(tooltip)).toBe(
			"Replays this Squad's recent forecasts — each recent period, forecast from several sampling windows — and compares every one with the Tickets actually completed.",
		);
	});
});
