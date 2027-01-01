import { ThemeProvider } from "@mui/material/styles";
import { AdapterDayjs } from "@mui/x-date-pickers/AdapterDayjs";
import { LocalizationProvider } from "@mui/x-date-pickers/LocalizationProvider";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import axios, { type InternalAxiosRequestConfig } from "axios";
import type { ComponentType, ReactElement } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { Team } from "../../models/Team/Team";
import { COULD_NOT_LOAD_MESSAGE } from "../../pages/Common/MetricsView/WidgetShell";
import TeamForecastView from "../../pages/Teams/Detail/TeamForecastView";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../tests/actAndSettle";
import { asksForBlackoutDays } from "../../tests/blackoutDaysAsked";
import {
	type Answers,
	answerTo,
	type Question,
	questionIn,
} from "../../tests/timeAndBlockedServer";
import { cellText, turnColumn } from "../../tests/WorkItemsDialogTestKit";
import { lightTheme } from "../../utils/theme/appThemes";
import BacktestForecaster from "../forecasting/backtest/BacktestForecaster";
import sample from "./samples/leaf-unit-metrics-answers.json";
import throughputSample from "./samples/throughput-and-arrivals-answers.json";

/**
 * SLE risk, Features in progress, the aging chart and the WIP tile where there is no Metrics tab around them: each is given
 * which unit and which days, and finds everything else itself. The services are the real ones and only the network is stood
 * in for.
 */
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

// A browser draws only where there is room, and there is none here, so the aging chart says what it is handed.
vi.mock("../../components/Common/Charts/WorkItemAgingChart", () => ({
	default: ({
		inProgressItems,
		sleRiskValues = [],
	}: {
		inProgressItems: { referenceId: string }[];
		sleRiskValues?: { referenceId: string; risk: number }[];
	}) => (
		<div>
			<p data-testid="aging-items">
				{inProgressItems.map(({ referenceId }) => referenceId).join(",")}
			</p>
			<p data-testid="aging-risks">
				{sleRiskValues
					.map(({ referenceId, risk }) => `${referenceId}=${risk}`)
					.join(",")}
			</p>
		</div>
	),
}));

// The forms around the answers are not asked about; they say what they are handed.
vi.mock("../forecasting/manual/ManualForecaster", () => ({
	default: ({
		forecastInputCandidates,
	}: {
		forecastInputCandidates: {
			currentWipCount: number;
			backlogCount: number;
			features: { name: string; remainingWork: number }[];
		} | null;
	}) => (
		<p data-testid="candidates">
			{forecastInputCandidates === null
				? "none"
				: [
						forecastInputCandidates.currentWipCount,
						forecastInputCandidates.backlogCount,
						...forecastInputCandidates.features.map(
							({ name, remainingWork }) => `${name}=${remainingWork}`,
						),
					].join(",")}
		</p>
	),
}));
vi.mock("../forecasting/new-items/NewItemForecaster", () => ({
	default: () => null,
}));
vi.mock("../forecasting/reality-check/ForecastRealityCheck", () => ({
	default: () => null,
}));
vi.mock("../forecasting/backtest/BacktestResultDisplay", () => ({
	default: () => null,
}));
vi.mock("../../components/Common/Charts/BarRunChart", () => ({
	default: ({
		title,
		chartData,
	}: {
		title: string;
		chartData: { total: number };
	}) => <p data-testid={title}>{chartData.total}</p>,
}));

type Days = { readonly from: string; readonly to: string };
type Unit = { readonly level: number; readonly number: number };
type ChartOutsideTheTab = ComponentType<{
	readonly unit: Unit;
	readonly range: Days;
}>;

// Looked up rather than imported, so that a chart that is not there yet fails a check instead of the whole file.
const entries = import.meta.glob<Record<string, unknown>>("./index.ts", {
	eager: true,
});
const chartNamed = (name: string): ChartOutsideTheTab => {
	const chart = entries["./index.ts"][name];
	expect(
		chart,
		`WHAT: the module offers no ${name} that stands alone. WHY: a page or a report has only a unit and a range, not the Metrics tab. HOW: export ${name}, which takes the two and finds the rest itself.`,
	).toBeDefined();
	return chart as ChartOutsideTheTab;
};

const WIDGET_KEYS = {
	SleRiskTile: "sleRisk",
	FeaturesWorkedOnTile: "featuresWorkedOnOverview",
	AgingChart: "aging",
	WipTile: "wipOverview",
} as const;
type ChartName = keyof typeof WIDGET_KEYS;

const LEAF_UNIT = { level: 1, number: 7 };
const UPPER_UNIT = { level: 3, number: 12 };
const NINE_DAYS: Days = { from: "2026-09-22", to: "2026-09-30" };

const inProgress = sample.leafUnit.flowMetricsOn.featuresInProgress.items.map(
	(item) =>
		item.referenceId === "EP-1"
			? { ...item, blockedSince: "2026-09-20T09:00:00.000Z" }
			: item,
);
const risks = [
	["EP-1", 100],
	["EP-2", 100],
	["EP-3", 0],
].map(([referenceId, risk]) => ({
	referenceId,
	risk,
	finishedItemsStillOpenAtThisAge: 5,
	finishedItemsThatWentOnToMiss: 4,
}));

const leafRisks = (level: number, nothing: boolean) => {
	if (level !== 1) return null;
	return nothing ? [] : risks;
};

/** One leaf unit and one upper unit; the upper one has neither SLE risk nor Features in progress. */
const answersOf = (level: number, nothing = false): Answers => {
	const items = nothing ? [] : inProgress;
	const comparison = sample.leafUnit.flowMetrics.featuresWorkedOnComparison;
	const metrics = {
		itemsInProgress: items,
		cycleTimes: { percentiles: [] },
		ageInStatePercentiles: [],
		workItemAgePercentiles: [],
		wipComparison: comparison,
		featuresWorkedOnComparison: level === 1 ? comparison : null,
		featuresInProgress:
			level === 1
				? {
						items,
						hiddenCount: nothing ? 0 : 1,
					}
				: null,
	};
	return {
		flowMetrics: metrics,
		flowMetricsOn: metrics,
		sleRisk: leafRisks(level, nothing),
	} as Answers;
};

const isAQuestion = ({ url }: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql");

type Asked = Question & { readonly query: string };
const askedWith = (config: InternalAxiosRequestConfig): Asked => ({
	...questionIn(config),
	query: JSON.parse(config.data).query,
});
const asksFor = (question: Asked, field: string) =>
	new RegExp(`\\b${field}\\b`).test(question.query);

const theServerAnswers = (
	reply: (question: Asked) => Promise<void> = async () => {},
	nothing = false,
) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForBlackoutDays(config)) return { data: { blackoutPeriods: [] } };
			if (isAQuestion(config)) {
				const question = askedWith(config);
				await reply(question);
				return answerTo(
					question,
					answersOf(question.variables.level as number, nothing),
				);
			}
			if (/\/features|\/metrics\//.test(config.url ?? "")) {
				return [];
			}
			const id = Number(
				/\/(?:teams|portfolios|units)\/(\d+)/.exec(config.url ?? "")?.[1],
			);
			return config.url?.endsWith("/settings")
				? {
						id,
						name: "Checkout",
						doingStates: ["In Progress"],
						waitStates: [],
						stateMappings: [],
						cycleTimeDefinitions: [],
						systemWIPLimit: 6,
					}
				: {
						id,
						name: "Checkout",
						featureWip: 3,
						serviceLevelExpectationProbability: 85,
						serviceLevelExpectationRange: 5,
						features: [],
						involvedTeams: [],
					};
		};
		return {
			data: await answered(),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});

let queryClient: QueryClient;

/** Each chart in a region of its own, as a report would place them side by side. */
const openTheCharts = (unit: Unit, names: readonly ChartName[]) => {
	const charts = names.map((name) => [name, chartNamed(name)] as const);
	render(
		<QueryClientProvider client={queryClient}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={getApiServices()}>
						{charts.map(([name, Chart]) => (
							<section key={name} aria-label={name}>
								<Chart unit={unit} range={NINE_DAYS} />
							</section>
						))}
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>,
	);
};

const theChart = (name: ChartName) =>
	within(screen.getByRole("region", { name }));
const says = async (name: ChartName, testId: string, text: string) =>
	vi.waitFor(() =>
		expect(theChart(name).getByTestId(testId).textContent).toBe(text),
	);
const isSettled = async (name: ChartName) =>
	vi.waitFor(() =>
		expect(theChart(name).queryByRole("progressbar")).toBeNull(),
	);
const listOf = async (
	user: ReturnType<typeof userEvent.setup>,
	name: ChartName,
) => {
	await user.click(
		theChart(name).getByTestId(`widget-view-data-${WIDGET_KEYS[name]}`),
	);
	return within(await screen.findByRole("dialog"));
};

const questionsAbout = (field: string) =>
	server.mock.calls
		.filter(([config]) => isAQuestion(config))
		.map(([config]) => askedWith(config))
		.filter((question) => asksFor(question, field));
const metricsAddressesAsked = () =>
	server.mock.calls
		.map(([config]) => String(config.url))
		.filter((url) => url.includes("/metrics/"));
/** Proves that such a request would be seen. */
const aMetricsRequestOverRest = () => axios.get("/teams/7/metrics/any");
const todayOnThisMachine = () => new Date().toLocaleDateString("en-CA");

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("SLE risk and Features in progress outside the Metrics tab", () => {
	it("shows a leaf unit its items at risk and its Features from a unit and a range alone, asking once and nothing over REST", async () => {
		theServerAnswers();

		openTheCharts(LEAF_UNIT, ["SleRiskTile", "FeaturesWorkedOnTile"]);

		await says("SleRiskTile", "sle-risk-count", "2");
		await says("FeaturesWorkedOnTile", "features-worked-on-count", "6");
		await says("FeaturesWorkedOnTile", "features-worked-on-limit", "Limit: 3");
		expect(questionsAbout("sleRisk")).toHaveLength(1);
		expect(questionsAbout("featuresInProgress")).toHaveLength(1);
		expect(
			questionsAbout("featuresInProgress")[0].variables,
			"WHAT: the Features in progress are asked for another day. WHY: the tile says what is in progress today, whatever range is chosen. HOW: ask for today.",
		).toMatchObject({ day: todayOnThisMachine() });
		expect(
			questionsAbout("featuresWorkedOnComparison")[0].variables,
		).toMatchObject(NINE_DAYS);
		expect(metricsAddressesAsked()).toEqual([]);
		await aMetricsRequestOverRest();
		expect(metricsAddressesAsked()).toHaveLength(1);
	});

	it("lists every Feature behind the tile with its columns, the rows without a Feature and the number left out", async () => {
		const user = userEvent.setup();
		theServerAnswers();
		openTheCharts(LEAF_UNIT, ["FeaturesWorkedOnTile"]);
		await says("FeaturesWorkedOnTile", "features-worked-on-count", "6");

		const list = await listOf(user, "FeaturesWorkedOnTile");

		expect(list.getByText("Pay by invoice")).toBeInTheDocument();
		for (const placeholder of [
			"EP-404 (Item not tracked by Lighthouse)",
			"Unknown (Item not tracked by Lighthouse)",
		]) {
			expect(list.getByText(placeholder)).toBeInTheDocument();
		}
		expect(screen.getByRole("dialog")).toHaveTextContent(
			/1 more .+ you can't open/,
		);
		expect(cellText("workItemAge", "EP-1")).toContain("15");
		expect(cellText("owningTeam", "EP-1")).toBe("Payments");
		expect(cellText("startedDate", "EP-1")).not.toBe("");
		expect(list.queryByRole("columnheader", { name: /Risk$/ })).toBeNull();
		await turnColumn(user, "forecasts", true);
		expect(
			cellText("forecasts", "EP-1"),
			"WHAT: Forecasted Completion is empty. WHY: the reader can turn the column on. HOW: ask for the forecasts with the Features.",
		).toContain(new Date("2026-10-10T00:00:00.000Z").toLocaleDateString());
	});

	it("lists every Work Item in progress with its risk behind the SLE risk tile", async () => {
		const user = userEvent.setup();
		theServerAnswers();
		openTheCharts(LEAF_UNIT, ["SleRiskTile"]);
		await says("SleRiskTile", "sle-risk-count", "2");

		const list = await listOf(user, "SleRiskTile");

		expect(list.getByText("Shared basket")).toBeInTheDocument();
		expect(cellText("sleRisk", "EP-2")).toContain("100");
		expect(cellText("sleRisk", "EP-3")).toContain("0");
	});

	it("shows a dash for no risk and a zero for no Feature when there is nothing", async () => {
		theServerAnswers(undefined, true);

		openTheCharts(LEAF_UNIT, ["SleRiskTile", "FeaturesWorkedOnTile"]);

		await says("SleRiskTile", "sle-risk-count", "—");
		await says("FeaturesWorkedOnTile", "features-worked-on-count", "0");
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
	});

	it("claims no risk and no Feature count for an upper unit, and is not left loading", async () => {
		theServerAnswers();

		openTheCharts(UPPER_UNIT, ["SleRiskTile", "FeaturesWorkedOnTile"]);

		await vi.waitFor(() =>
			expect(questionsAbout("sleRisk")).not.toHaveLength(0),
		);
		await isSettled("SleRiskTile");
		await isSettled("FeaturesWorkedOnTile");
		expect(
			theChart("SleRiskTile").queryByTestId("sle-risk-count")?.textContent ??
				"—",
		).toBe("—");
		expect(
			theChart("FeaturesWorkedOnTile").queryByTestId(
				"features-worked-on-count",
			),
		).toBeNull();
		expect(metricsAddressesAsked()).toEqual([]);
	});

	it.each([
		["SleRiskTile", "sleRisk", "FeaturesWorkedOnTile"],
		["FeaturesWorkedOnTile", "featuresInProgress", "SleRiskTile"],
	] as const)(
		"%s shows a spinner, then says %s could not be loaded, while the other tile shows",
		async (name, field, neighbour) => {
			const fail: (() => void)[] = [];
			theServerAnswers((question) =>
				asksFor(question, field)
					? new Promise((_, reject) =>
							fail.push(() => reject(new Error("the server is gone"))),
						)
					: Promise.resolve(),
			);
			openTheCharts(LEAF_UNIT, [name, neighbour]);
			await vi.waitFor(() => expect(fail).not.toHaveLength(0));

			expect(theChart(name).getByRole("progressbar")).toBeInTheDocument();
			await actAndSettle(() => {
				for (const failed of fail) failed();
			});

			expect(
				await theChart(name).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			await isSettled(neighbour);
			expect(
				theChart(neighbour).queryByText(COULD_NOT_LOAD_MESSAGE),
			).toBeNull();
		},
	);
});

describe("The aging chart and the WIP tile outside the Metrics tab", () => {
	const ALL_ITEMS = inProgress.map((item) => item.referenceId).join(",");

	it("weighs the items of a leaf unit against their SLE risk, asked once for both", async () => {
		const user = userEvent.setup();
		theServerAnswers();

		openTheCharts(LEAF_UNIT, ["AgingChart", "WipTile"]);

		await says("AgingChart", "aging-items", ALL_ITEMS);
		await says("AgingChart", "aging-risks", "EP-1=100,EP-2=100,EP-3=0");
		await says("WipTile", "wip-overview-count", "5");
		expect(questionsAbout("sleRisk")).toHaveLength(1);
		await listOf(user, "WipTile");
		expect(cellText("sleRisk", "EP-1")).toContain("100");
		expect(metricsAddressesAsked()).toEqual([]);
	});

	it.each([
		["is late, and says it is still loading", false],
		["cannot be loaded", true],
	] as const)(
		"shows its items without a risk when the SLE risk %s",
		async (_, fails) => {
			const fail: (() => void)[] = [];
			theServerAnswers((question) =>
				asksFor(question, "sleRisk")
					? new Promise((__, reject) =>
							fail.push(() => reject(new Error("the server is gone"))),
						)
					: Promise.resolve(),
			);
			openTheCharts(LEAF_UNIT, ["AgingChart", "WipTile"]);
			await vi.waitFor(() =>
				expect(
					fail,
					"WHAT: nobody asked for the SLE risk. WHY: the chart is given only a unit and a range, so it has to read the risk itself. HOW: read it in the chart.",
				).not.toHaveLength(0),
			);
			if (fails) {
				await actAndSettle(() => {
					for (const failed of fail) failed();
				});
			}

			await says("AgingChart", "aging-items", ALL_ITEMS);
			await says("AgingChart", "aging-risks", "");
			await says("WipTile", "wip-overview-count", "5");
			await vi.waitFor(() =>
				expect(
					(["AgingChart", "WipTile"] as const).map(
						(name) => theChart(name).queryAllByRole("progressbar").length,
					),
				).toEqual(fails ? [0, 0] : [1, 1]),
			);
			expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		},
	);

	it("shows the items of an upper unit without a risk, never left loading", async () => {
		theServerAnswers();

		openTheCharts(UPPER_UNIT, ["AgingChart", "WipTile"]);

		await says("AgingChart", "aging-items", ALL_ITEMS);
		await says("AgingChart", "aging-risks", "");
		await says("WipTile", "wip-overview-count", "5");
		await isSettled("AgingChart");
		await isSettled("WipTile");
		expect(metricsAddressesAsked()).toEqual([]);
	});

	it.each(["AgingChart", "WipTile"] as const)(
		"%s shows a spinner, then says its items could not be loaded",
		async (name) => {
			const fail: (() => void)[] = [];
			theServerAnswers((question) =>
				asksFor(question, "itemsInProgress")
					? new Promise((_, reject) =>
							fail.push(() => reject(new Error("the server is gone"))),
						)
					: Promise.resolve(),
			);
			openTheCharts(LEAF_UNIT, [name]);
			await vi.waitFor(() => expect(fail).not.toHaveLength(0));

			expect(theChart(name).getByRole("progressbar")).toBeInTheDocument();
			await actAndSettle(() => {
				for (const failed of fail) failed();
			});

			expect(
				await theChart(name).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
		},
	);
});

describe("The forecast view and the backtest of a leaf unit", () => {
	const aLeafUnit = (id = 7) =>
		Object.assign(new Team(), { id, name: "Checkout", workItemTypes: [] });
	const BACKTEST = {
		startDate: new Date(2026, 8, 1),
		endDate: new Date(2026, 8, 30),
		historicalStartDate: new Date(2026, 7, 2),
		historicalEndDate: new Date(2026, 7, 31),
		percentiles: [],
		actualThroughput: 9,
	};

	/** The unit's candidates, and another total for the Work Items closed before and during the backtest. */
	const theForecastServerAnswers = (
		reply: (question: Asked) => Promise<void> = async () => {},
	) =>
		server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
			const answered = async () => {
				if (!isAQuestion(config)) {
					return config.url?.endsWith("/settings")
						? { id: 7, name: "Checkout" }
						: [];
				}
				const question = askedWith(config);
				await reply(question);
				const { throughput } = throughputSample.leafUnit;
				const total = question.variables.from === "2026-08-02" ? 3 : 9;
				return answerTo(question, {
					flowMetrics: { throughput: { ...throughput, total } },
					flowMetricsOn: {},
					forecastInputCandidates: sample.leafUnit.forecastInputCandidates,
				} as unknown as Answers);
			};
			return {
				data: await answered(),
				status: 200,
				statusText: "",
				headers: {},
				config,
			};
		});

	const alone = (page: ReactElement) => (
		<QueryClientProvider client={queryClient}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<SnackbarErrorHandler>
						<LocalizationProvider dateAdapter={AdapterDayjs}>
							<ApiServiceContext.Provider value={getApiServices()}>
								{page}
							</ApiServiceContext.Provider>
						</LocalizationProvider>
					</SnackbarErrorHandler>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	const shownAlone = (page: ReactElement) => render(alone(page));

	const theBacktest = (filtered = false) => {
		const nothing = () => {};
		return (
			<BacktestForecaster
				team={aLeafUnit()}
				backtestResult={BACKTEST}
				onClearBacktestResult={nothing}
				hasForecastFilter={filtered}
				applyFilterOverride={true}
				onApplyFilterOverrideChange={nothing}
				realityCheck={undefined}
				startDate={null}
				endDate={null}
				historicalMode="rolling"
				historicalWindowDays={30}
				historicalFixedStartDate={null}
				historicalFixedEndDate={null}
				onStartDateChange={nothing}
				onEndDateChange={nothing}
				onHistoricalModeChange={nothing}
				onHistoricalWindowDaysChange={nothing}
				onHistoricalFixedStartDateChange={nothing}
				onHistoricalFixedEndDateChange={nothing}
				onInputChange={nothing}
			/>
		);
	};
	const openTheTabNamed = (name: RegExp) =>
		fireEvent.click(screen.getByRole("tab", { name }));
	const throughputQuestions = () =>
		questionsAbout("throughput").map(({ variables }) => variables);

	it("hands the forecast form the Work Items in progress, the backlog and the Features, asked over GraphQL", async () => {
		theForecastServerAnswers();

		shownAlone(<TeamForecastView team={aLeafUnit()} />);

		await vi.waitFor(() =>
			expect(screen.getByTestId("candidates").textContent).toBe(
				"7,8,Pay by invoice=3,Address search=2,Shared basket=5",
			),
		);
		expect(questionsAbout("forecastInputCandidates")).toHaveLength(1);
		expect(metricsAddressesAsked()).toEqual([]);
		await aMetricsRequestOverRest();
		expect(metricsAddressesAsked()).toHaveLength(1);
	});

	it("never offers the quick picks of an earlier unit while those of the next one are on their way", async () => {
		theForecastServerAnswers((question) =>
			question.variables.number === 8
				? new Promise(() => {})
				: Promise.resolve(),
		);
		const { rerender } = shownAlone(<TeamForecastView team={aLeafUnit()} />);
		await vi.waitFor(() =>
			expect(screen.getByTestId("candidates").textContent).toContain(
				"Pay by invoice=3",
			),
		);

		rerender(alone(<TeamForecastView team={aLeafUnit(8)} />));

		await vi.waitFor(() =>
			expect(
				questionsAbout("forecastInputCandidates").at(-1)?.variables.number,
			).toBe(8),
		);
		expect(screen.getByTestId("candidates").textContent).toBe("none");
	});

	it("offers no quick picks and says nothing when the candidates cannot be loaded", async () => {
		theForecastServerAnswers(() =>
			Promise.reject(new Error("the server is gone")),
		);

		shownAlone(<TeamForecastView team={aLeafUnit()} />);

		await vi.waitFor(() =>
			expect(questionsAbout("forecastInputCandidates")).not.toHaveLength(0),
		);
		await actAndSettle(() => {});
		expect(screen.getByTestId("candidates").textContent).toBe("none");
		expect(screen.queryByText("the server is gone")).toBeNull();
	});

	it.each([
		["every closed Work Item", false, "UNFILTERED"],
		["what the forecast filter lets through", true, "FILTERED"],
	] as const)(
		"shows the Throughput of both periods of the backtest, over GraphQL, counting %s",
		async (_, filtered, view) => {
			theForecastServerAnswers();

			shownAlone(theBacktest(filtered));

			await vi.waitFor(() => expect(throughputQuestions()).toHaveLength(2));
			expect(throughputQuestions()).toEqual(
				expect.arrayContaining([
					expect.objectContaining({
						level: 1,
						number: 7,
						from: "2026-08-02",
						to: "2026-08-31",
						view,
					}),
					expect.objectContaining({
						from: "2026-09-01",
						to: "2026-09-30",
						view,
					}),
				]),
			);
			openTheTabNamed(/Historical/);
			expect(
				await screen.findByTestId("Historical Throughput"),
			).toHaveTextContent("3");
			openTheTabNamed(/Actual/);
			expect(await screen.findByTestId("Actual Throughput")).toHaveTextContent(
				"9",
			);
			expect(metricsAddressesAsked()).toEqual([]);
			await aMetricsRequestOverRest();
			expect(metricsAddressesAsked()).toHaveLength(1);
		},
	);

	it("shows a spinner while the Throughput of the backtest is on its way, then says why it could not be loaded", async () => {
		const fail: (() => void)[] = [];
		theForecastServerAnswers(
			() =>
				new Promise((_, reject) =>
					fail.push(() => reject(new Error("the server is gone"))),
				),
		);
		shownAlone(theBacktest());
		openTheTabNamed(/Actual/);
		await vi.waitFor(() =>
			expect(
				fail,
				"WHAT: the Throughput of the backtest was not asked over GraphQL. WHY: the backtest reads what the tab reads. HOW: ask the throughput read.",
			).toHaveLength(2),
		);
		expect(screen.getByRole("progressbar")).toBeInTheDocument();

		await actAndSettle(() => {
			for (const failed of fail) failed();
		});

		expect(await screen.findByText("the server is gone")).toBeInTheDocument();
		expect(screen.queryByRole("progressbar")).toBeNull();
	});
});
