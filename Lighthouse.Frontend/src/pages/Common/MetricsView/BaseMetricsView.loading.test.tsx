import { createTheme, ThemeProvider } from "@mui/material/styles";
import {
	notifyManager,
	QueryClient,
	QueryClientProvider,
} from "@tanstack/react-query";
import {
	act,
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { ComponentProps, ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { RunChartData } from "../../../models/Metrics/RunChartData";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { actAndSettle } from "../../../tests/actAndSettle";
import { BaseMetricsView } from "../../../tests/BaseMetricsViewOnService";
import {
	createHeldMetricsService,
	type HeldMetricsService,
	usualAnswer,
	windowOf,
} from "../../../tests/HeldMetricsService";
import { inSequence } from "../../../tests/inSequence";
import {
	createMockApiServiceContext,
	createMockBlackoutPeriodService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import {
	type CategoryKey,
	getCategories,
	getFetchKeysForCategories,
	getFetchRequirementsForWidget,
	getWidgetsForCategory,
} from "./categoryMetadata";
import type { DateWindowPreset } from "./dateWindow";
import { COULD_NOT_LOAD_MESSAGE } from "./WidgetShell";
import type { WidgetStatus } from "./widgetStatus";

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

vi.mock("./DashboardHeader", () => ({
	default: ({
		startDate,
		onStartDateChange,
		presets,
		onSelectPreset,
		isCommitPending,
		stepDays,
		onStepWindow,
		onSelectCategory,
	}: {
		startDate: Date;
		onStartDateChange: (date: Date | null) => void;
		presets?: readonly DateWindowPreset[];
		onSelectPreset?: (days: number) => void;
		isCommitPending?: boolean;
		stepDays?: number;
		onStepWindow?: (direction: -1 | 1) => void;
		onSelectCategory: (key: CategoryKey) => void;
	}) => (
		<div>
			{presets?.map((preset) => (
				<button
					type="button"
					key={preset.days}
					onClick={() => onSelectPreset?.(preset.days)}
				>
					{preset.label}
				</button>
			))}
			<button type="button" onClick={() => onStepWindow?.(-1)}>
				{`Previous ${stepDays} days`}
			</button>
			<button
				type="button"
				onClick={() => {
					const earlier = new Date(startDate);
					earlier.setDate(earlier.getDate() - 30);
					onStartDateChange(earlier);
				}}
			>
				Pick a start date a month earlier
			</button>
			{(
				[
					"flow-overview",
					"flow-metrics",
					"predictability",
					"portfolio",
				] as const
			).map((category) => (
				<button
					type="button"
					key={category}
					onClick={() => onSelectCategory(category)}
				>
					{`Open ${category}`}
				</button>
			))}
			<span data-testid="step-waiting">{String(!!isCommitPending)}</span>
		</div>
	),
}));

vi.mock("./Dashboard", () => ({
	default: ({
		items,
	}: {
		items?: Array<{ id: string | number; node: ReactNode }>;
	}) => (
		<div>
			{items?.map((item) => (
				<div
					key={String(item.id)}
					data-testid={`dashboard-item-${String(item.id)}`}
				>
					{item.node}
				</div>
			))}
		</div>
	),
}));

// The View Data table, once opened, says what it was handed: its title and, for each row, the
// Feature or Work Item and the size it shows.
vi.mock("../../../components/Common/WorkItemsDialog/WorkItemsDialog", () => ({
	default: ({
		open,
		title,
		items,
	}: {
		open: boolean;
		title: string;
		items: { referenceId: string; size?: number }[];
	}) =>
		open ? (
			<div data-testid="view-data-table" data-title={title}>
				{items.map((item) => (
					<span key={item.referenceId} data-testid="view-data-row">
						{`${item.referenceId} ${item.size ?? ""}`}
					</span>
				))}
			</div>
		) : null,
}));

vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	LineChart: () => <div data-testid="over-time-chart" />,
}));

vi.mock("../../../components/Common/Charts/BarRunChart", () => ({
	default: ({
		title,
		chartData,
		filterToggle,
	}: {
		title: string;
		chartData: RunChartData;
		filterToggle?: ReactNode;
	}) => (
		<div data-testid="run-chart">
			<span data-testid="run-chart-reads">{`${title}: ${chartData.total}`}</span>
			{filterToggle}
		</div>
	),
}));

vi.mock("../../../components/Common/Charts/LineRunChart", () => ({
	default: () => <div data-testid="line-run-chart" />,
}));
vi.mock("../../../components/Common/Charts/BlockedItemsOverTimeChart", () => ({
	default: () => <div data-testid="blocked-over-time-chart" />,
}));
vi.mock("../../../components/Common/Charts/CycleTimeScatterPlotChart", () => ({
	default: () => <div data-testid="cycle-time-scatter-chart" />,
}));
vi.mock("../../../components/Common/Charts/CycleTimePercentiles", () => ({
	default: () => <div data-testid="cycle-time-percentiles" />,
}));
vi.mock("../../../components/Common/Charts/EstimationVsCycleTimeChart", () => ({
	default: () => <div data-testid="estimation-vs-cycle-time-chart" />,
}));
vi.mock(
	"../../../components/Common/Charts/FeatureSizeScatterPlotChart",
	() => ({
		default: ({
			sizeDataPoints,
			hiddenCount,
			estimationData,
		}: {
			sizeDataPoints: unknown[];
			hiddenCount: number | null;
			estimationData?: unknown;
		}) => (
			<div
				data-testid="feature-size-chart"
				data-features-handed={sizeDataPoints.length}
				data-left-out-handed={hiddenCount ?? "unknown"}
				data-estimate-handed={String(estimationData !== undefined)}
			/>
		),
	}),
);
vi.mock("../../../components/Common/Charts/LoadBalanceMatrixChart", () => ({
	default: () => <div data-testid="load-balance-chart" />,
}));
vi.mock("../../../components/Common/Charts/StackedAreaChart", () => ({
	default: () => <div data-testid="stacked-area-chart" />,
}));
vi.mock("../../../components/Common/Charts/TotalWorkItemAgeRunChart", () => ({
	default: () => <div data-testid="total-age-run-chart" />,
}));
vi.mock("../../../components/Common/Charts/WorkDistributionChart", () => ({
	default: () => <div data-testid="work-distribution-chart" />,
}));
vi.mock("../../../components/Common/Charts/WorkItemAgePercentiles", () => ({
	default: () => <div data-testid="work-item-age-percentiles" />,
}));
vi.mock("../../../components/Common/Charts/WorkItemAgingChart", () => ({
	default: () => <div data-testid="aging-chart" />,
}));
vi.mock("../../../components/Common/Charts/ProcessBehaviourChart", () => ({
	default: ({
		title,
		filterToggle,
	}: {
		title: string;
		filterToggle?: ReactNode;
	}) => (
		<div data-testid="process-behaviour-chart">
			{title}
			{filterToggle}
		</div>
	),
	ProcessBehaviourChartType: {
		Throughput: "Throughput",
		WorkInProgress: "WorkInProgress",
		TotalWorkItemAge: "TotalWorkItemAge",
		CycleTime: "CycleTime",
		Arrivals: "Arrivals",
		FeatureSize: "FeatureSize",
	},
}));
vi.mock("../../../components/Common/Charts/CumulativeStateTimeChart", () => ({
	default: ({
		data,
		scopeSlot,
		pickerSlot,
	}: {
		data: { states: { state: string }[] };
		scopeSlot?: ReactNode;
		pickerSlot?: ReactNode;
	}) => (
		<div data-testid="time-per-state-chart">
			<span data-testid="time-per-state-counts">
				{data.states[0]?.state ?? "nothing"}
			</span>
			{scopeSlot}
			{pickerSlot}
		</div>
	),
}));
vi.mock(
	"../../../components/Common/Charts/CumulativeStateTimeScopeControl",
	() => ({
		default: ({
			onScopeChange,
		}: {
			onScopeChange: (definitionId: number | null) => void;
		}) => (
			<button type="button" onClick={() => onScopeChange(7)}>
				Count only the In Review stretch
			</button>
		),
	}),
);
vi.mock(
	"../../../components/Common/Charts/CumulativeStateTimeItemPicker",
	() => ({
		default: ({
			candidates,
			onOpen,
			onSelectionChange,
		}: {
			candidates: { referenceId: string }[];
			onOpen: () => void;
			onSelectionChange: (itemIds: number[]) => void;
		}) => (
			<div>
				<button type="button" onClick={onOpen}>
					Open the Work Item picker
				</button>
				<button type="button" onClick={() => onSelectionChange([11, 12])}>
					Choose Work Items 11 and 12
				</button>
				<span data-testid="picker-offers">
					{candidates.map((c) => c.referenceId).join(", ")}
				</span>
			</div>
		),
	}),
);

const LAST_7_DAYS = windowOf(7);
const LAST_14_DAYS = windowOf(14);
const LAST_30_DAYS = windowOf(30);
const LAST_60_DAYS = windowOf(60);
const LAST_90_DAYS = windowOf(90);
const THE_30_DAYS_BEFORE_LAST_WEEK = windowOf(30, 7);

const team = (() => {
	const t = new Team();
	t.name = "Team Zenith";
	t.id = 2;
	t.serviceLevelExpectationProbability = 85;
	t.serviceLevelExpectationRange = 10;
	return t;
})();

const portfolio = (() => {
	const p = new Portfolio();
	p.name = "Ocean Explorer";
	p.id = 1;
	return p;
})();

type Owner = "team" | "portfolio";
type Theme = "light" | "dark";

let held: HeldMetricsService;

function openTheDashboard(
	owner: Owner,
	category: CategoryKey,
	options: {
		blackoutPeriodsFail?: boolean;
		theme?: Theme;
		queryClient?: QueryClient;
		/** The instance's own words, by terminology key; the seeded words when absent. */
		terms?: Record<string, string>;
		/** Whether the team's Doing columns have arrived; the dashboard assumes they have when absent. */
		doingStatesStatus?: WidgetStatus;
		/** The Features being worked on; null while they have not arrived, none when absent. */
		featuresInProgress?:
			| ComponentProps<typeof BaseMetricsView>["featuresInProgress"]
			| null;
	} = {},
): void {
	held = createHeldMetricsService(owner);
	const entity = owner === "team" ? team : portfolio;
	localStorage.setItem(
		`lighthouse:metrics:${owner}:${entity.id}:category`,
		category,
	);
	const blackoutPeriodService = createMockBlackoutPeriodService();
	blackoutPeriodService.getAll = options.blackoutPeriodsFail
		? vi.fn().mockRejectedValue(new Error("blackout periods failed"))
		: vi.fn().mockResolvedValue([]);
	const queryClient =
		options.queryClient ??
		new QueryClient({ defaultOptions: { queries: { retry: false } } });
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue(
		Object.entries(options.terms ?? {}).map(([key, value], index) => ({
			id: index + 1,
			key,
			defaultValue: key,
			description: "",
			value,
		})),
	);
	const dashboard = (
		<BaseMetricsView
			entity={entity}
			metricsService={held.service as IMetricsService<IWorkItem>}
			title="Work Items"
			defaultDateRange={30}
			doingStates={["In Progress"]}
			doingStatesStatus={options.doingStatesStatus}
			hasForecastFilter
			featuresInProgress={
				options.featuresInProgress === null
					? undefined
					: (options.featuresInProgress ?? { items: [], hiddenCount: 0 })
			}
		/>
	);

	// The instance's words are looked up only when a scenario names some: the lookup is a query of
	// its own, and the scenarios that count the dashboard's queries would count it too.
	render(
		<ThemeProvider
			theme={createTheme({ palette: { mode: options.theme ?? "light" } })}
		>
			<MemoryRouter>
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							blackoutPeriodService,
							terminologyService,
						})}
					>
						{options.terms ? (
							<TerminologyProvider>{dashboard}</TerminologyProvider>
						) : (
							dashboard
						)}
					</ApiServiceContext.Provider>
				</QueryClientProvider>
			</MemoryRouter>
		</ThemeProvider>,
	);
}

// The buttons are this file's own stand-ins, each labelled by its text, so finding one by its text
// skips the accessible-name computation a role query runs over the whole dashboard.
const theButton = (label: string) =>
	screen.getByText(label, { selector: "button" });

const frameOf = (widgetKey: string) =>
	screen.getByTestId(`widget-shell-${widgetKey}`);
const statusOf = (widgetKey: string) => frameOf(widgetKey).dataset.widgetStatus;

function expectThroughputToRead(total: number): void {
	expect(
		within(frameOf("throughput")).getByTestId("run-chart-reads"),
	).toHaveTextContent(new RegExp(`^Work Items Completed: ${total}$`));
}

const widgetsOnScreen = () =>
	screen
		.queryAllByTestId(/^dashboard-item-/)
		.map((item) => item.dataset.testid?.replace("dashboard-item-", ""));

// Estimation vs. Cycle Time appears only once its data says to show it. Every other chart, Feature
// Size included, is framed from the first render.
const placedOnlyOnceTheirDataSaysSo = new Set(["estimationVsCycleTime"]);

// Portfolio & Features has rows of its own, on a Team and on a Portfolio, because its opening look
// is the one that includes Feature Size: that frame is placed at the first render, with a spinner,
// before any Features arrive. These rows were held back until the Feature Size frame was always
// placed up front; it now is, so they run like every other page's.
const isPortfolioAndFeatures = ([, , category]: readonly [
	Owner,
	string,
	CategoryKey,
]) => category === "portfolio";

const framedBeforeAnyData = (category: CategoryKey, owner: Owner) =>
	getWidgetsForCategory(category, owner)
		.map((w) => w.widgetKey)
		.filter((key) => !placedOnlyOnceTheirDataSaysSo.has(key));

const everyOwnerAndCategory = (["team", "portfolio"] as const).flatMap(
	(owner) =>
		getCategories().map(
			(category) => [owner, category.displayName, category.key] as const,
		),
);

const fetchesForItself = new Set(["percentilesOverTime", "pbcOverTime"]);

const chartsThePageFeedsOn = (category: CategoryKey, owner: Owner) =>
	framedBeforeAnyData(category, owner).filter(
		(key) => !fetchesForItself.has(key),
	);

function expectEveryChartToRead(
	widgetKeys: readonly string[],
	status: WidgetStatus,
): void {
	expect(widgetKeys.length).toBeGreaterThan(0);
	for (const widgetKey of widgetKeys) {
		expect(statusOf(widgetKey), widgetKey).toBe(status);
	}
}

const bodyOf = (widgetKey: string) =>
	within(frameOf(widgetKey)).getByTestId(`widget-shell-body-${widgetKey}`);

const withoutThoseThatWaitForTheirData = (
	keys: readonly (string | undefined)[],
) =>
	keys.filter(
		(key) => key !== undefined && !placedOnlyOnceTheirDataSaysSo.has(key),
	);

async function everythingAsked(
	filter: Parameters<HeldMetricsService["answer"]>[0] = {},
) {
	await act(async () => held.answer(filter));
}

async function everythingHasLoaded(): Promise<void> {
	await everythingAsked();
	await everythingAsked();
}

function theReaderPicks(presetLabel: string): void {
	fireEvent.click(theButton(presetLabel));
}

function theReaderOpens(category: CategoryKey): void {
	fireEvent.click(theButton(`Open ${category}`));
}

async function throughputAnswersFor(window: string): Promise<void> {
	await act(async () => held.answer({ method: "getThroughput", window }));
}

async function throughputFailsFor(window: string): Promise<void> {
	await act(async () => held.fail({ method: "getThroughput", window }));
}

function permutationsOf<T>(items: readonly T[]): T[][] {
	if (items.length <= 1) return [[...items]];
	return items.flatMap((item, index) =>
		permutationsOf([...items.slice(0, index), ...items.slice(index + 1)]).map(
			(rest) => [item, ...rest],
		),
	);
}

// The query library tells components about an answer on a later timer tick, which act() does not
// wait for. Telling them in the same tick lets each answered request show before the next step.
notifyManager.setScheduler(queueMicrotask);

beforeEach(() => {
	vi.clearAllMocks();
	localStorage.clear();
});

describe.each<[Owner, Theme]>([
	["team", "light"],
	["team", "dark"],
	["portfolio", "light"],
	["portfolio", "dark"],
])(
	"a %s's charts in the %s theme after the reader picks another window",
	(owner, theme) => {
		it("every chart behind the new window dims at once, keeping its older picture until its own data arrives", async () => {
			openTheDashboard(owner, "flow-metrics", { theme });
			await everythingHasLoaded();
			expectThroughputToRead(30);

			theReaderPicks("Last 90 days");

			expectEveryChartToRead(
				chartsThePageFeedsOn("flow-metrics", owner),
				"loading",
			);
			expect(bodyOf("throughput")).toHaveStyle({ opacity: "0.4" });
			expectThroughputToRead(30);
		});

		it("each chart comes back on its own, as soon as its own data for the new window arrives", async () => {
			openTheDashboard(owner, "flow-metrics", { theme });
			await everythingHasLoaded();
			theReaderPicks("Last 90 days");

			await throughputAnswersFor(LAST_90_DAYS);

			expect(statusOf("throughput")).toBe("ready");
			expectThroughputToRead(90);
			expect(statusOf("arrivals")).toBe("loading");
		});
	},
);

describe("a team's charts while the window is changing", () => {
	it("picking an earlier start date dims the charts until the new window arrives", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();

		fireEvent.click(theButton("Pick a start date a month earlier"));

		expect(statusOf("throughput")).toBe("loading");
		await act(async () => held.answer({ window: LAST_60_DAYS }));
		expect(statusOf("throughput")).toBe("ready");
	});

	it("stepping the window back dims the charts at once, before the step is even asked for", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();

		fireEvent.click(theButton("Previous 7 days"));

		expect(screen.getByTestId("step-waiting")).toHaveTextContent(/^true$/);
		expect(statusOf("throughput")).toBe("loading");
		expect(
			held.pending({
				method: "getThroughput",
				window: THE_30_DAYS_BEFORE_LAST_WEEK,
			}),
		).toHaveLength(0);

		await waitFor(
			() =>
				expect(
					held.pending({
						method: "getThroughput",
						window: THE_30_DAYS_BEFORE_LAST_WEEK,
					}),
				).toHaveLength(1),
			{ timeout: 2000 },
		);
		expect(statusOf("throughput")).toBe("loading");

		await throughputAnswersFor(THE_30_DAYS_BEFORE_LAST_WEEK);
		expect(statusOf("throughput")).toBe("ready");
	});

	it("picking the window that is already showing leaves every chart as it is", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();

		theReaderPicks("Last 30 days");

		expectEveryChartToRead(
			framedBeforeAnyData("flow-metrics", "team"),
			"ready",
		);
		expectThroughputToRead(30);
	});

	it("a chart behind the window cannot be pointed at or opened for its data", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();

		theReaderPicks("Last 90 days");

		expect(
			within(frameOf("throughput")).getByTestId("widget-view-data-throughput"),
		).toBeDisabled();
		await expect(
			userEvent
				.setup()
				.click(within(frameOf("throughput")).getByTestId("run-chart")),
		).rejects.toThrow(/pointer-events: none/);
	});

	it("the Throughput filter switch inside a chart behind the window does not respond", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderPicks("Last 90 days");

		expect(bodyOf("throughput")).toHaveStyle({ pointerEvents: "none" });
		await expect(
			userEvent
				.setup()
				.click(
					within(frameOf("throughput")).getByLabelText(
						"Use filtered Throughput",
					),
				),
		).rejects.toThrow(/pointer-events: none/);
		expect(
			held.pending({ method: "getThroughput", filtered: true }),
		).toHaveLength(0);
	});
});

describe("a team's chart when windows are picked in quick succession", () => {
	it("shows the second window when the first window's answer arrives last", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderPicks("Last 90 days");
		theReaderPicks("Last 7 days");

		await throughputAnswersFor(LAST_7_DAYS);
		await throughputAnswersFor(LAST_90_DAYS);

		expectThroughputToRead(7);
	});

	async function answersArrivingInThisOrderSettleOnTheLastWindowPicked(
		...arrivalOrder: string[]
	) {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderPicks("Last 90 days");
		theReaderPicks("Last 14 days");
		theReaderPicks("Last 7 days");

		for (const window of arrivalOrder) {
			expect(held.pending({ method: "getThroughput", window })).toHaveLength(1);
		}
		await inSequence(arrivalOrder, async (window) => {
			await throughputAnswersFor(window);
		});

		expectThroughputToRead(7);
	}

	const everyArrivalOrder = permutationsOf([
		LAST_90_DAYS,
		LAST_14_DAYS,
		LAST_7_DAYS,
	]);
	const lastPickedAnswersLast = (order: readonly string[]) =>
		order.at(-1) === LAST_7_DAYS;

	it.each(everyArrivalOrder.filter((o) => !lastPickedAnswersLast(o)))(
		"answers arriving as %s, then %s, then %s still settle on the last window picked",
		answersArrivingInThisOrderSettleOnTheLastWindowPicked,
	);

	it.each(everyArrivalOrder.filter(lastPickedAnswersLast))(
		"answers arriving as %s, then %s, then %s settle on the last window picked, which answered last",
		answersArrivingInThisOrderSettleOnTheLastWindowPicked,
	);

	it("stays loading when the first window answers first, until the second window's answer arrives", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderPicks("Last 90 days");
		theReaderPicks("Last 7 days");

		await throughputAnswersFor(LAST_90_DAYS);
		expect(statusOf("throughput")).toBe("loading");

		await throughputAnswersFor(LAST_7_DAYS);
		expect(statusOf("throughput")).toBe("ready");
		expectThroughputToRead(7);
	});

	it.each<[string, string, string, WidgetStatus, WidgetStatus, WidgetStatus]>([
		[LAST_90_DAYS, LAST_14_DAYS, LAST_7_DAYS, "loading", "loading", "ready"],
		[LAST_90_DAYS, LAST_7_DAYS, LAST_14_DAYS, "loading", "ready", "ready"],
		[LAST_14_DAYS, LAST_90_DAYS, LAST_7_DAYS, "loading", "loading", "ready"],
		[LAST_14_DAYS, LAST_7_DAYS, LAST_90_DAYS, "loading", "ready", "ready"],
		[LAST_7_DAYS, LAST_90_DAYS, LAST_14_DAYS, "ready", "ready", "ready"],
		[LAST_7_DAYS, LAST_14_DAYS, LAST_90_DAYS, "ready", "ready", "ready"],
	])(
		"answers arriving as %s, then %s, then %s read %s, then %s, then %s",
		async (first, second, third, afterFirst, afterSecond, afterThird) => {
			openTheDashboard("team", "flow-metrics");
			await everythingHasLoaded();
			theReaderPicks("Last 90 days");
			theReaderPicks("Last 14 days");
			theReaderPicks("Last 7 days");

			await throughputAnswersFor(first);
			expect(statusOf("throughput")).toBe(afterFirst);
			await throughputAnswersFor(second);
			expect(statusOf("throughput")).toBe(afterSecond);
			await throughputAnswersFor(third);
			expect(statusOf("throughput")).toBe(afterThird);
		},
	);
});

describe("a team's chart whose data cannot be loaded", () => {
	async function givenTheReaderPicked90DaysAfterEverythingLoaded() {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderPicks("Last 90 days");
	}

	async function givenThe90DayThroughputFailed() {
		await givenTheReaderPicked90DaysAfterEverythingLoaded();
		await throughputFailsFor(LAST_90_DAYS);
	}

	it("stops its spinner, takes the older chart out of sight and says it couldn't be loaded", async () => {
		await givenThe90DayThroughputFailed();

		expect(statusOf("throughput")).toBe("error");
		expect(
			within(frameOf("throughput")).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeVisible();
		expect(
			within(frameOf("throughput")).queryByRole("progressbar"),
		).not.toBeInTheDocument();
		expect(
			within(frameOf("throughput")).getByText(/^Work Items Completed: 30$/),
		).not.toBeVisible();
	});

	it("leaves every other chart to come back with its own data", async () => {
		await givenThe90DayThroughputFailed();

		await everythingAsked({ except: "getThroughput" });
		await everythingAsked({ except: "getThroughput" });

		const showsThroughput = (widgetKey: string) =>
			(getFetchRequirementsForWidget(widgetKey) ?? []).includes("throughput") ||
			widgetKey === "throughput" ||
			widgetKey === "arrivals";
		expectEveryChartToRead(
			framedBeforeAnyData("flow-metrics", "team").filter(
				(key) => !showsThroughput(key),
			),
			"ready",
		);
		expect(statusOf("throughput")).toBe("error");
	});

	it("comes back once the reader picks a window that loads", async () => {
		await givenThe90DayThroughputFailed();

		theReaderPicks("Last 7 days");
		expect(statusOf("throughput")).toBe("loading");
		expect(
			within(frameOf("throughput")).queryByText(COULD_NOT_LOAD_MESSAGE),
		).not.toBeInTheDocument();

		await throughputAnswersFor(LAST_7_DAYS);
		expect(statusOf("throughput")).toBe("ready");
		expectThroughputToRead(7);
	});

	it("stepping the window after a failure shows the chart loading at once, before the step is asked for", async () => {
		await givenThe90DayThroughputFailed();

		fireEvent.click(theButton("Previous 7 days"));

		expect(screen.getByTestId("step-waiting")).toHaveTextContent(/^true$/);
		expect(statusOf("throughput")).toBe("loading");
		expect(
			within(frameOf("throughput")).queryByText(COULD_NOT_LOAD_MESSAGE),
		).not.toBeInTheDocument();
	});

	it("does not report a failure for a window the reader has already left", async () => {
		await givenTheReaderPicked90DaysAfterEverythingLoaded();
		theReaderPicks("Last 7 days");

		await throughputFailsFor(LAST_90_DAYS);

		expect(statusOf("throughput")).toBe("loading");
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).not.toBeInTheDocument();
	});

	it("says it couldn't be loaded as soon as one of its requests fails, while its others are still on their way", async () => {
		await givenTheReaderPicked90DaysAfterEverythingLoaded();

		await act(async () =>
			held.fail({ method: "getCycleTimePercentiles", window: LAST_90_DAYS }),
		);

		expect(
			held.pending({ method: "getCycleTimeData", window: LAST_90_DAYS }),
		).toHaveLength(1);
		expect(statusOf("cycleScatter")).toBe("error");
		expect(
			within(frameOf("cycleScatter")).queryByRole("progressbar"),
		).not.toBeInTheDocument();
		expect(
			within(frameOf("cycleScatter")).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeInTheDocument();
	});

	it("one failed request marks only the charts that show it", async () => {
		openTheDashboard("team", "flow-overview");
		await act(async () =>
			held.fail({ method: "getCycleTimePercentiles", window: LAST_30_DAYS }),
		);
		await act(async () => held.answer({ except: "getCycleTimePercentiles" }));
		await act(async () => held.answer({ except: "getCycleTimePercentiles" }));

		expect(statusOf("percentiles")).toBe("error");
		expect(statusOf("workItemAgePercentiles")).toBe("ready");
		expect(statusOf("flowEfficiency")).toBe("ready");
	});

	it("a chart whose answer is simply empty comes back ready, not failed", async () => {
		openTheDashboard("team", "flow-overview");
		await act(async () =>
			held.answerWithNothing({ method: "getFlowEfficiencyInfoForTeam" }),
		);
		await everythingHasLoaded();

		expect(statusOf("flowEfficiency")).toBe("ready");
		expect(
			within(frameOf("flowEfficiency")).queryByText(COULD_NOT_LOAD_MESSAGE),
		).not.toBeInTheDocument();
	});

	it("a Total Work Item Age that comes back with nothing draws no total", async () => {
		openTheDashboard("team", "flow-overview");
		await act(async () =>
			held.answerWithNothing({ method: "getTotalWorkItemAge" }),
		);
		await everythingHasLoaded();

		expect(statusOf("totalWorkItemAge")).toBe("ready");
		expect(
			within(bodyOf("totalWorkItemAge")).queryByText("days"),
		).not.toBeInTheDocument();
	});
});

describe("charts waiting on something this owner never has", () => {
	it("a portfolio's Work In Progress comes back without waiting for an at-risk answer only teams have", async () => {
		openTheDashboard("portfolio", "flow-overview");
		await everythingHasLoaded();

		expect(statusOf("wipOverview")).toBe("ready");
	});

	it("the cycle time scatterplot comes back even when the blackout periods cannot be read", async () => {
		openTheDashboard("team", "flow-metrics", { blackoutPeriodsFail: true });
		await everythingHasLoaded();

		expect(statusOf("cycleScatter")).toBe("ready");
	});
});

describe("every chart request on the dashboard", () => {
	it.each(everyOwnerAndCategory)(
		"on a %s's %s is asked for without retrying, and kept for no other window",
		async (owner, _name, category) => {
			const withTheAppDefaults = new QueryClient({
				defaultOptions: {
					queries: {
						staleTime: 300_000,
						gcTime: 1_800_000,
						retry: 2,
						refetchOnReconnect: true,
					},
				},
			});
			openTheDashboard(owner, category, {
				queryClient: withTheAppDefaults,
			});
			await everythingHasLoaded();

			const queries = withTheAppDefaults.getQueryCache().getAll();
			expect(queries.length).toBeGreaterThan(0);
			for (const query of queries) {
				expect(query.options.retry).toBe(false);
				expect(query.options.gcTime).toBe(0);
				// Throughput and arrivals are asked again only for another unit or range, which is another key.
				const staysFresh = query.queryKey[0] === "flowMetrics";
				for (const observer of query.observers) {
					expect(observer.options.staleTime).toBe(
						staysFresh ? Number.POSITIVE_INFINITY : 0,
					);
					expect(observer.options.refetchOnWindowFocus).toBe(false);
					expect(observer.options.refetchOnReconnect).toBe(false);
				}
			}
		},
	);
});

describe("Cumulative Time per State narrowed by the reader, across a window change", () => {
	const expectCountsToRead = (text: string) =>
		expect(screen.getByTestId("time-per-state-counts")).toHaveTextContent(
			new RegExp(`^${text.replace("+", "\\+")}$`),
		);
	const theReaderOpensThePicker = () =>
		fireEvent.click(theButton("Open the Work Item picker"));
	const candidatesAskedFor = (window: string) =>
		held.calls.filter(
			(call) =>
				call.method === "getCumulativeStateTimeCandidatesForTeam" &&
				call.window === window,
		);

	it("a window change drops the chosen stretch, as it does today, and a late answer for it never shows", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		fireEvent.click(theButton("Count only the In Review stretch"));

		theReaderPicks("Last 90 days");
		await act(async () => held.answer({ window: LAST_90_DAYS }));
		await act(async () => held.answer({ window: LAST_30_DAYS }));

		expectCountsToRead(`every Work Item, ${LAST_90_DAYS}`);
	});

	it("going back to the window a stretch was chosen in does not bring the stretch back", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		fireEvent.click(theButton("Count only the In Review stretch"));
		await everythingAsked();
		expectCountsToRead(`scope 7, ${LAST_30_DAYS}`);

		theReaderPicks("Last 90 days");
		await everythingHasLoaded();
		theReaderPicks("Last 30 days");
		await everythingHasLoaded();

		expectCountsToRead(`every Work Item, ${LAST_30_DAYS}`);
	});

	it("Work Items chosen in the picker stay chosen and are counted again for the new window", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		fireEvent.click(theButton("Choose Work Items 11 and 12"));
		await everythingAsked();
		expectCountsToRead(`Work Items 11+12, ${LAST_30_DAYS}`);

		theReaderPicks("Last 90 days");
		await act(async () => held.answer({ window: LAST_90_DAYS }));

		expectCountsToRead(`Work Items 11+12, ${LAST_90_DAYS}`);
	});

	it("a choice of Work Items answered late for the window the reader left never replaces the current one", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		fireEvent.click(theButton("Choose Work Items 11 and 12"));

		theReaderPicks("Last 90 days");
		await act(async () => held.answer({ window: LAST_90_DAYS }));
		await act(async () => held.answer({ window: LAST_30_DAYS }));

		expectCountsToRead(`Work Items 11+12, ${LAST_90_DAYS}`);
	});

	it("the picker offers the new window's Work Items once the window changes", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderOpensThePicker();
		await everythingAsked();

		theReaderPicks("Last 90 days");
		await act(async () => held.answer({ window: LAST_90_DAYS }));
		theReaderOpensThePicker();
		await act(async () => held.answer({ window: LAST_90_DAYS }));

		expect(screen.getByTestId("picker-offers")).toHaveTextContent(
			new RegExp(`^ITEM-11 \\(${LAST_90_DAYS}\\)$`),
		);
	});

	it("the picker asks for no Work Items of the new window until the reader opens it again", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderOpensThePicker();
		await everythingAsked();

		theReaderPicks("Last 90 days");
		await act(async () => held.answer({ window: LAST_90_DAYS }));
		expect(candidatesAskedFor(LAST_90_DAYS)).toHaveLength(0);

		theReaderOpensThePicker();
		expect(candidatesAskedFor(LAST_90_DAYS)).toHaveLength(1);
	});

	it("is loading while chosen Work Items are counted again for the new window", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		fireEvent.click(theButton("Choose Work Items 11 and 12"));
		await everythingAsked();

		theReaderPicks("Last 90 days");
		expect(statusOf("stateTimeCumulative")).toBe("loading");

		await act(async () => held.answer({ window: LAST_90_DAYS }));
		expect(statusOf("stateTimeCumulative")).toBe("ready");
	});

	it("says it couldn't be loaded when the chosen stretch's numbers cannot be loaded", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		fireEvent.click(theButton("Count only the In Review stretch"));

		await act(async () =>
			held.fail({ method: "getCumulativeStateTimeForTeam" }),
		);

		expect(statusOf("stateTimeCumulative")).toBe("error");
		expect(
			within(frameOf("stateTimeCumulative")).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeInTheDocument();
	});

	it.each([
		["Work Items", "Choose Work Items 11 and 12"],
		["stretch", "Count only the In Review stretch"],
	])(
		"the reader's first choice of %s keeps the chart and its controls on screen, dimmed while it is counted",
		async (_choice, control) => {
			openTheDashboard("team", "flow-metrics");
			await everythingHasLoaded();
			const chart = within(frameOf("stateTimeCumulative")).getByTestId(
				"time-per-state-chart",
			);
			const chosenWith = theButton(control);

			fireEvent.click(chosenWith);

			expect(statusOf("stateTimeCumulative")).toBe("loading");
			expect(chart).toBeInTheDocument();
			expect(chosenWith).toBeInTheDocument();
			expect(bodyOf("stateTimeCumulative")).toHaveStyle({ opacity: "0.4" });
		},
	);

	it("keeps showing its numbers when the picker's Work Items cannot be loaded", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		theReaderOpensThePicker();

		await act(async () =>
			held.fail({ method: "getCumulativeStateTimeCandidatesForTeam" }),
		);

		expectCountsToRead(`every Work Item, ${LAST_30_DAYS}`);
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).not.toBeInTheDocument();
	});
});

describe("filters inside a chart", () => {
	it("switching the Throughput process behaviour chart's filter dims only that chart", async () => {
		openTheDashboard("team", "predictability");
		await everythingHasLoaded();

		fireEvent.click(
			within(frameOf("throughputPbc")).getByLabelText(
				"Use filtered Throughput",
			),
		);

		expect(statusOf("throughputPbc")).toBe("loading");
		expectEveryChartToRead(
			framedBeforeAnyData("predictability", "team").filter(
				(key) => key !== "throughputPbc",
			),
			"ready",
		);
	});

	it("switching the Throughput run chart's filter puts only that chart into loading", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();

		fireEvent.click(
			within(frameOf("throughput")).getByLabelText("Use filtered Throughput"),
		);

		expect(statusOf("throughput")).toBe("loading");
		expectEveryChartToRead(
			framedBeforeAnyData("flow-metrics", "team").filter(
				(key) => key !== "throughput",
			),
			"ready",
		);
	});

	it("the filtered Throughput request is filed under the unit's level as well as its number and update moment", async () => {
		const queryClient = new QueryClient({
			defaultOptions: { queries: { retry: false } },
		});
		openTheDashboard("team", "flow-metrics", { queryClient });
		await everythingHasLoaded();

		fireEvent.click(
			within(frameOf("throughput")).getByLabelText("Use filtered Throughput"),
		);

		const filteredRequest = queryClient
			.getQueryCache()
			.getAll()
			.map((query) => query.queryKey[2])
			.find(
				(request) =>
					(request as { view?: string } | undefined)?.view === "FILTERED",
			);
		expect(filteredRequest).toMatchObject({
			level: 1,
			number: team.id,
			unitUpdatedAt: new Date(team.lastUpdated).getTime(),
		});
	});

	it("the Throughput run chart's filter is still on once the chart comes back from a window that could not be loaded", async () => {
		openTheDashboard("team", "flow-metrics");
		await everythingHasLoaded();
		const filterSwitch = within(frameOf("throughput")).getByLabelText(
			"Use filtered Throughput",
		);
		fireEvent.click(filterSwitch);
		await everythingAsked();

		theReaderPicks("Last 90 days");
		await throughputFailsFor(LAST_90_DAYS);
		expect(statusOf("throughput")).toBe("error");

		theReaderPicks("Last 7 days");
		await everythingHasLoaded();

		expect(statusOf("throughput")).toBe("ready");
		expect(filterSwitch).toBeInTheDocument();
		expect(
			within(frameOf("throughput")).getByLabelText("Use filtered Throughput"),
		).toBeChecked();
	});
});

const chartsThatFetchForThemselves = [
	["Percentiles Over Time", "percentilesOverTime", "getPercentilesOverTime"],
	["PBC Over Time", "pbcOverTime", "getProcessBehaviorOverTime"],
] as const;

describe.each(chartsThatFetchForThemselves)(
	"%s on the Predictability dashboard",
	(_name, widgetKey, method) => {
		it("shows its spinner in its own frame while its series is on its way", async () => {
			openTheDashboard("team", "predictability");

			await everythingAsked({ except: method });
			await everythingAsked({ except: method });

			expect(statusOf(widgetKey)).toBe("loading");
			expect(
				within(frameOf(widgetKey)).getByRole("progressbar"),
			).toBeInTheDocument();
		});

		it("says it couldn't be loaded when its series cannot be loaded", async () => {
			openTheDashboard("team", "predictability");

			await act(async () => held.fail({ method }));
			await everythingHasLoaded();

			expect(statusOf(widgetKey)).toBe("error");
			expect(
				within(frameOf(widgetKey)).getByText(COULD_NOT_LOAD_MESSAGE),
			).toBeInTheDocument();
		});

		it("still says it couldn't be loaded while a stepped window waits to be committed", async () => {
			openTheDashboard("team", "predictability");
			await act(async () => held.fail({ method }));
			await everythingHasLoaded();

			fireEvent.click(theButton("Previous 7 days"));

			expect(screen.getByTestId("step-waiting")).toHaveTextContent(/^true$/);
			expect(statusOf(widgetKey)).toBe("error");
		});
	},
);

describe("a dashboard as it opens", () => {
	function opensWithEveryFrameInPlace(
		owner: Owner,
		_name: string,
		category: CategoryKey,
	) {
		openTheDashboard(owner, category);

		expect(widgetsOnScreen()).toEqual(framedBeforeAnyData(category, owner));
		for (const widgetKey of framedBeforeAnyData(category, owner)) {
			expect(statusOf(widgetKey)).toBe("loading");
			expect(
				within(frameOf(widgetKey)).getByRole("progressbar"),
			).toBeInTheDocument();
		}
	}

	it.each(everyOwnerAndCategory.filter((row) => !isPortfolioAndFeatures(row)))(
		"a %s's %s opens with every chart's frame in its place, each with a spinner, before any data arrives",
		opensWithEveryFrameInPlace,
	);

	it.each(everyOwnerAndCategory.filter(isPortfolioAndFeatures))(
		"a %s's %s opens with every chart's frame in its place, each with a spinner, before any data arrives",
		opensWithEveryFrameInPlace,
	);

	it("a team's Flow Metrics opens with its ten charts framed in their places", () => {
		openTheDashboard("team", "flow-metrics");

		expect(widgetsOnScreen()).toEqual([
			"cycleScatter",
			"aging",
			"throughput",
			"wipOverTime",
			"totalWorkItemAgeOverTime",
			"arrivals",
			"stacked",
			"loadBalanceMatrix",
			"stateTimeCumulative",
			"blockedCountHistory",
		]);
	});

	it("a portfolio's Portfolio & Features opens with the Work Item distribution and Feature Size framed", () => {
		openTheDashboard("portfolio", "portfolio");

		expect(widgetsOnScreen()).toEqual(["workDistribution", "featureSize"]);
		expect(statusOf("workDistribution")).toBe("loading");
		expect(statusOf("featureSize")).toBe("loading");
	});

	async function addsAndRemovesNoChartOnceItsDataHasArrived(
		owner: Owner,
		_name: string,
		category: CategoryKey,
	) {
		openTheDashboard(owner, category);
		const atFirstSight = widgetsOnScreen();

		await everythingHasLoaded();

		expect(withoutThoseThatWaitForTheirData(widgetsOnScreen())).toEqual(
			atFirstSight,
		);
	}

	it.each(
		everyOwnerAndCategory.filter(([, , category]) => category !== "portfolio"),
	)(
		"a %s's %s adds and removes no chart once its data has arrived",
		addsAndRemovesNoChartOnceItsDataHasArrived,
	);

	it.each(everyOwnerAndCategory.filter(isPortfolioAndFeatures))(
		"a %s's %s adds and removes no chart once its data has arrived",
		addsAndRemovesNoChartOnceItsDataHasArrived,
	);

	it("a frame waiting for its first data shows its info button, with no rating or trend yet", () => {
		openTheDashboard("team", "flow-overview");

		const frame = frameOf("totalThroughput");
		expect(
			within(frame).getByTestId("widget-info-totalThroughput"),
		).toBeVisible();
		expect(
			within(frame).queryByTestId("widget-rag-totalThroughput"),
		).not.toBeInTheDocument();
		expect(
			within(frame).queryByTestId("widget-trend-totalThroughput"),
		).not.toBeInTheDocument();
	});

	it.each([
		["Flow Efficiency", "flowEfficiency"],
		["Predictability Score", "predictabilityScore"],
		["Total Work Item Age", "totalWorkItemAge"],
	])(
		"%s waits under the same single spinner as every other chart",
		(_name, widgetKey) => {
			openTheDashboard("team", "flow-overview");

			expect(statusOf(widgetKey)).toBe("loading");
			expect(
				within(frameOf(widgetKey)).getAllByRole("progressbar"),
			).toHaveLength(1);
		},
	);

	it("opening a category not visited yet frames all of its charts at once", async () => {
		openTheDashboard("team", "flow-overview");
		await everythingHasLoaded();

		theReaderOpens("flow-metrics");

		expect(widgetsOnScreen()).toEqual(
			framedBeforeAnyData("flow-metrics", "team"),
		);
		const answeredOnFlowOverview = getFetchKeysForCategories(
			["flow-overview"],
			"team",
		);
		const asksForSomethingNew = (widgetKey: string) =>
			(getFetchRequirementsForWidget(widgetKey) ?? []).some(
				(fetchKey) => !answeredOnFlowOverview.has(fetchKey),
			);
		expectEveryChartToRead(
			chartsThePageFeedsOn("flow-metrics", "team").filter(asksForSomethingNew),
			"loading",
		);
		expect(statusOf("throughput")).toBe("ready");
	});

	it("a first visit whose data cannot be loaded says so in the chart's frame", async () => {
		openTheDashboard("team", "flow-metrics");

		await throughputFailsFor(LAST_30_DAYS);
		await act(async () => held.answer({ except: "getThroughput" }));

		expect(statusOf("throughput")).toBe("error");
		expect(
			within(frameOf("throughput")).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeInTheDocument();
	});
});

describe("charts that appear only once their data says to show them", () => {
	const notConfigured = () =>
		({
			...(usualAnswer(
				"getEstimationVsCycleTimeData",
				LAST_30_DAYS,
				[],
			) as object),
			status: "NotConfigured",
		}) as unknown;
	const isFramed = (widgetKey: string) =>
		screen.queryByTestId(`widget-shell-${widgetKey}`) !== null;

	it("Estimation vs. Cycle Time is not framed while its first answer is on its way", () => {
		openTheDashboard("portfolio", "portfolio");

		expect(isFramed("estimationVsCycleTime")).toBe(false);
	});

	it("Estimation vs. Cycle Time stays away once its answer says estimation is not set up", async () => {
		openTheDashboard("portfolio", "portfolio");

		await act(async () =>
			held.answer({ method: "getEstimationVsCycleTimeData" }, notConfigured()),
		);
		await everythingHasLoaded();

		expect(isFramed("estimationVsCycleTime")).toBe(false);
	});

	it("Estimation vs. Cycle Time stays away on a window change once it is known not to be set up", async () => {
		openTheDashboard("portfolio", "portfolio");
		await act(async () =>
			held.answer({ method: "getEstimationVsCycleTimeData" }, notConfigured()),
		);
		await everythingHasLoaded();

		theReaderPicks("Last 90 days");

		expect(isFramed("estimationVsCycleTime")).toBe(false);
	});

	const theirOwnRequests = [
		[
			"Estimation vs. Cycle Time",
			"estimationVsCycleTime",
			"getEstimationVsCycleTimeData",
		],
		["Feature Size", "featureSize", "getAllFeaturesForSizeChart"],
	] as const;

	function expectCouldNotLoadWithNoSpinner(widgetKey: string): void {
		expect(statusOf(widgetKey)).toBe("error");
		expect(
			within(frameOf(widgetKey)).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeInTheDocument();
		expect(
			within(frameOf(widgetKey)).queryByRole("progressbar"),
		).not.toBeInTheDocument();
	}

	it.each(theirOwnRequests)(
		"%s says it couldn't be loaded when its first answer fails, with no spinner",
		async (_name, widgetKey, method) => {
			openTheDashboard("portfolio", "portfolio");

			await act(async () => held.fail({ method }));
			await everythingHasLoaded();

			expectCouldNotLoadWithNoSpinner(widgetKey);
		},
	);

	it.each(theirOwnRequests)(
		"%s, once shown, says it couldn't be loaded when the next window's answer fails",
		async (_name, widgetKey, method) => {
			openTheDashboard("portfolio", "portfolio");
			await everythingHasLoaded();
			theReaderPicks("Last 90 days");

			await act(async () => held.fail({ method }));
			await everythingHasLoaded();

			expectCouldNotLoadWithNoSpinner(widgetKey);
		},
	);

	it.each([
		["Estimation vs. Cycle Time", "estimationVsCycleTime"],
		["Feature Size", "featureSize"],
	])(
		"%s, once shown, dims like every other chart when the reader picks another window",
		async (_name, widgetKey) => {
			openTheDashboard("portfolio", "portfolio");
			await everythingHasLoaded();

			theReaderPicks("Last 90 days");

			expect(statusOf(widgetKey)).toBe("loading");
		},
	);
});

// A Team's metrics page gets the Feature Size scatter and the Feature Size
// Percentiles widget, both counting that Team's part of each Feature. The scatter's frame
// takes its place from the first render on both owners, so it shows a spinner while it loads,
// the could-not-load note when it fails, and the chart's own empty look when there is nothing to
// plot. What the chart is handed is read off the stand-in's attributes; its copy is held by the
// chart's own tests.
describe("Feature Size on a Team's and a Portfolio's dashboard", () => {
	const owners = ["team", "portfolio"] as const;
	const isFramed = (widgetKey: string) =>
		screen.queryByTestId(`widget-shell-${widgetKey}`) !== null;
	const methodsAsked = () => held.calls.map((call) => call.method);
	const theChartIsHanded = () =>
		within(frameOf("featureSize")).getByTestId("feature-size-chart");

	it.each(owners)(
		"a %s's Feature Size is framed from the first render, under a lone spinner",
		(owner) => {
			openTheDashboard(owner, "portfolio");

			expect(isFramed("featureSize")).toBe(true);
			expect(statusOf("featureSize")).toBe("loading");
			expect(
				within(frameOf("featureSize")).getAllByRole("progressbar"),
			).toHaveLength(1);
		},
	);

	it.each(owners)(
		"a %s's Feature Size keeps its place, ready, and hands the chart an empty list when the window holds no Features",
		async (owner) => {
			openTheDashboard(owner, "portfolio");

			await act(async () =>
				held.answer(
					{ method: "getAllFeaturesForSizeChart" },
					{ items: [], hiddenCount: 0 },
				),
			);
			await everythingHasLoaded();

			expect(isFramed("featureSize")).toBe(true);
			expect(statusOf("featureSize")).toBe("ready");
			expect(theChartIsHanded()).toHaveAttribute("data-features-handed", "0");
		},
	);

	it.each([
		{ owner: "team", leftOut: "unknown" },
		{ owner: "portfolio", leftOut: "0" },
	] as const)(
		"while a new window loads, the number of Features left out of a $owner's Feature Size is $leftOut",
		async ({ owner, leftOut }) => {
			openTheDashboard(owner, "portfolio");
			await everythingHasLoaded();

			theReaderPicks("Last 90 days");

			expect(statusOf("featureSize")).toBe("loading");
			expect(theChartIsHanded()).toHaveAttribute(
				"data-left-out-handed",
				leftOut,
			);
		},
	);

	it("a Team's Feature Size says it couldn't be loaded when its Features cannot be loaded", async () => {
		openTheDashboard("team", "portfolio");

		await act(async () => held.fail({ method: "getAllFeaturesForSizeChart" }));
		await everythingHasLoaded();

		expect(statusOf("featureSize")).toBe("error");
		expect(
			within(frameOf("featureSize")).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeInTheDocument();
		expect(
			within(frameOf("featureSize")).queryByRole("progressbar"),
		).not.toBeInTheDocument();
	});

	it("a Team's Feature Size plots the Features the Team itself answers with, and asks for its size percentiles", async () => {
		openTheDashboard("team", "portfolio");
		const { items: anyOwnersFeatures } = usualAnswer(
			"getAllFeaturesForSizeChart",
			LAST_30_DAYS,
			[],
		) as { items: { id: number; size: number }[] };
		const theTeamsOwnFeatures = [
			...anyOwnersFeatures,
			{ ...anyOwnersFeatures[0], id: 99, size: 2 },
		];

		await act(async () =>
			held.answer(
				{ method: "getAllFeaturesForSizeChart" },
				{ items: theTeamsOwnFeatures, hiddenCount: 0 },
			),
		);
		await everythingHasLoaded();

		expect(theChartIsHanded()).toHaveAttribute(
			"data-features-handed",
			String(theTeamsOwnFeatures.length),
		);
		const askedForFeatures = held.calls.filter(
			(call) => call.method === "getAllFeaturesForSizeChart",
		);
		expect(askedForFeatures.length).toBeGreaterThan(0);
		expect(askedForFeatures.map((call) => call.args[0])).toEqual(
			askedForFeatures.map(() => team.id),
		);
		expect(methodsAsked()).toEqual(
			expect.arrayContaining([
				"getAllFeaturesForSizeChart",
				"getSizePercentiles",
			]),
		);
	});

	it("a Team's Feature Size is handed no estimate, so it offers no Estimation mode, and no estimate is ever asked of the Team", async () => {
		openTheDashboard("team", "portfolio");

		await everythingHasLoaded();

		expect(theChartIsHanded()).toHaveAttribute("data-estimate-handed", "false");
		expect(methodsAsked()).not.toContain("getFeatureSizeEstimation");
	});

	it("a Team's Feature Size explains that it counts only this Team's Work Items", () => {
		openTheDashboard("team", "portfolio");

		fireEvent.click(
			within(frameOf("featureSize")).getByTestId("widget-info-featureSize"),
		);

		expect(
			screen.getByText(
				/^Feature sizes, counting only this Team's Work Items, on a scatter plot filterable by state, to spot size\/cycle-time correlations\.$/,
			),
		).toBeInTheDocument();
	});

	it("a Portfolio's Feature Size explains itself as before", async () => {
		openTheDashboard("portfolio", "portfolio");
		await everythingHasLoaded();

		fireEvent.click(
			within(frameOf("featureSize")).getByTestId("widget-info-featureSize"),
		);

		expect(
			screen.getByText(
				/^Feature sizes on a scatter plot, filterable by state, to spot size\/cycle-time correlations\.$/,
			),
		).toBeInTheDocument();
	});
});

describe("the Features a Team works on, on its Flow Overview", () => {
	const theCount = () =>
		within(frameOf("featuresWorkedOnOverview")).queryByTestId(
			"features-worked-on-count",
		);

	it("counts them under the instance's own word", async () => {
		openTheDashboard("team", "flow-overview", {
			terms: { features: "Epics" },
			featuresInProgress: { items: [], hiddenCount: 2 },
		});
		await everythingHasLoaded();

		expect(theCount()).toHaveTextContent(/^2$/);
		expect(frameOf("featuresWorkedOnOverview")).toHaveTextContent(
			"Epics being Worked On",
		);
	});

	it("shows no count while they have not arrived", async () => {
		openTheDashboard("team", "flow-overview", { featuresInProgress: null });
		await everythingHasLoaded();

		expect(theCount()).toBeNull();
	});
});

describe("Feature Size Percentiles on a Team's Flow Overview", () => {
	const isFramed = (widgetKey: string) =>
		screen.queryByTestId(`widget-shell-${widgetKey}`) !== null;
	const methodsAsked = () => held.calls.map((call) => call.method);

	// Act above the 85th (8), Observe above the 70th (5), Sustain otherwise. A part equal to a
	// percentile is not above it.
	const teamPercentiles = [
		{ percentile: 50, value: 3 },
		{ percentile: 70, value: 5 },
		{ percentile: 85, value: 8 },
		{ percentile: 95, value: 12 },
	];

	const anOpenFeatureOfWhichTheTeamHas = (workItems: number) => ({
		id: 90,
		name: "Coral Reef Restoration Program",
		referenceId: "OE-002",
		url: "https://example.com/work/90",
		type: "Epic",
		state: "In Progress",
		stateCategory: "Doing",
		startedDate: new Date("2026-01-01"),
		closedDate: new Date("2026-01-10"),
		cycleTime: 0,
		workItemAge: 9,
		parentWorkItemReference: "",
		isBlocked: false,
		size: workItems,
	});

	const statusOfThePercentiles = () =>
		within(frameOf("featureSizePercentiles")).getByTestId("rag-status");

	it("is offered on a Team and asked of the Team itself", async () => {
		openTheDashboard("team", "flow-overview");

		expect(isFramed("featureSizePercentiles")).toBe(true);

		await everythingHasLoaded();

		expect(methodsAsked()).toContain("getFeatureSizePercentilesInfo");
		expect(statusOf("featureSizePercentiles")).toBe("ready");
	});

	it("says there is no data, not zeros, when the Team finished no Feature in the window", async () => {
		openTheDashboard("team", "flow-overview");

		await actAndSettle(() => {
			held.answer({ method: "getSizePercentiles" }, []);
			held.answer(
				{ method: "getFeatureSizePercentilesInfo" },
				{
					percentiles: [],
					comparison: {
						direction: "none",
						metricLabel: "Feature Size Percentiles",
					},
				},
			);
		});
		await everythingHasLoaded();

		expect(
			within(frameOf("featureSizePercentiles")).getByText(
				/^No closed Features with a non-zero size were found in the selected date range\.$/,
			),
		).toBeInTheDocument();
	});

	it("says it couldn't be loaded when the Team's Feature Size Percentiles cannot be loaded", async () => {
		openTheDashboard("team", "flow-overview");

		await act(async () =>
			held.fail({ method: "getFeatureSizePercentilesInfo" }),
		);
		await everythingHasLoaded();

		expect(statusOf("featureSizePercentiles")).toBe("error");
		expect(
			within(frameOf("featureSizePercentiles")).getByText(
				COULD_NOT_LOAD_MESSAGE,
			),
		).toBeInTheDocument();
		expect(
			within(frameOf("featureSizePercentiles")).queryByRole("progressbar"),
		).not.toBeInTheDocument();
	});

	it.each([
		["Act", 9],
		["Observe", 8],
		["Observe", 6],
		["Sustain", 5],
		["Sustain", 4],
	] as const)(
		"reads %s when the Team's part of an open Feature is %i Work Items",
		async (status, workItems) => {
			openTheDashboard("team", "flow-overview");

			await actAndSettle(() => {
				held.answer({ method: "getSizePercentiles" }, teamPercentiles);
				held.answer(
					{ method: "getAllFeaturesForSizeChart" },
					{
						items: [anOpenFeatureOfWhichTheTeamHas(workItems)],
						hiddenCount: 0,
					},
				);
			});
			await everythingHasLoaded();

			expect(statusOfThePercentiles()).toHaveTextContent(
				new RegExp(`^${status}$`),
			);
		},
	);

	// A finished Feature bigger than the 85th is history, not a risk: only open Features move
	// the status.
	it.each([
		[
			"only a finished Feature bigger than the 85th",
			[
				{
					...anOpenFeatureOfWhichTheTeamHas(9),
					id: 91,
					referenceId: "OE-011",
					state: "Done",
					stateCategory: "Done",
				},
			],
		],
		["no Feature at all", []],
	])("reads Sustain when the Team has %s", async (_situation, features) => {
		openTheDashboard("team", "flow-overview");

		await actAndSettle(() => {
			held.answer({ method: "getSizePercentiles" }, teamPercentiles);
			held.answer(
				{ method: "getAllFeaturesForSizeChart" },
				{ items: features, hiddenCount: 0 },
			);
		});
		await everythingHasLoaded();

		expect(statusOfThePercentiles()).toHaveTextContent(/^Sustain$/);
	});

	it("explains that it counts this Team's Work Items in completed Features", () => {
		openTheDashboard("team", "flow-overview");

		fireEvent.click(
			within(frameOf("featureSizePercentiles")).getByTestId(
				"widget-info-featureSizePercentiles",
			),
		);

		expect(
			screen.getByText(
				/^Size distribution percentiles of this Team's Work Items in completed Features, with trend comparison to the previous period\.$/,
			),
		).toBeInTheDocument();
	});

	it("on an upper unit explains itself in its own item words", () => {
		openTheDashboard("portfolio", "flow-overview");

		fireEvent.click(
			within(frameOf("featureSizePercentiles")).getByTestId(
				"widget-info-featureSizePercentiles",
			),
		);

		expect(
			screen.getByText(
				/^Size distribution percentiles for completed Features with trend comparison to the previous period\.$/,
			),
		).toBeInTheDocument();
	});
});

// Feature Size Percentiles offers its data as a table on both owners, the same Features
// table the Feature Size scatter opens. It lists exactly the Features the percentiles count: the ones
// finished in the window, with a size to count. A Portfolio's Feature sizes also carry the finished
// Features its default Feature Size sizes, at 0, which its percentiles leave out, so the table leaves
// them out too. On a Team every size is the Team's own part of the Feature, as the Team's answer
// carries it.
describe("Feature Size Percentiles' data, on a Team's and a Portfolio's Flow Overview", () => {
	const owners = ["team", "portfolio"] as const;

	const aFeature = (
		referenceId: string,
		stateCategory: "ToDo" | "Doing" | "Done",
		size: number,
		isUsingDefaultFeatureSize = false,
	) => ({
		id: Number(referenceId.replace(/\D/g, "")),
		name: `Feature ${referenceId}`,
		referenceId,
		url: `https://example.com/work/${referenceId}`,
		type: "Epic",
		state: { ToDo: "To Do", Doing: "In Progress", Done: "Done" }[stateCategory],
		stateCategory,
		startedDate: new Date("2026-08-20"),
		closedDate: new Date("2026-09-10"),
		cycleTime: stateCategory === "Done" ? 22 : 0,
		workItemAge: stateCategory === "Done" ? 0 : 27,
		parentWorkItemReference: "",
		isBlocked: false,
		size,
		isUsingDefaultFeatureSize,
	});

	// Finished in the window: OE-011 and OE-001. Still open: OE-002 and OE-007.
	const finishedAndOpenFeatures = [
		aFeature("OE-011", "Done", 4),
		aFeature("OE-001", "Done", 17),
		aFeature("OE-002", "ToDo", 19),
		aFeature("OE-007", "Doing", 10),
	];

	async function openTheFlowOverviewAnsweredWith(
		owner: (typeof owners)[number],
		features: unknown[],
		terms?: Record<string, string>,
	): Promise<void> {
		openTheDashboard(owner, "flow-overview", { terms });
		await act(async () =>
			held.answer(
				{ method: "getAllFeaturesForSizeChart" },
				{ items: features, hiddenCount: 0 },
			),
		);
		await everythingHasLoaded();
	}

	const theTableIcon = () =>
		within(frameOf("featureSizePercentiles")).getByTestId(
			"widget-view-data-featureSizePercentiles",
		);

	function openTheTable(): HTMLElement {
		fireEvent.click(theTableIcon());
		return screen.getByTestId("view-data-table");
	}

	const rowsOf = (table: HTMLElement) =>
		within(table)
			.queryAllByTestId("view-data-row")
			.map((row) => row.textContent);

	it.each(owners)(
		"a %s's Feature Size Percentiles offers its data as a table",
		async (owner) => {
			await openTheFlowOverviewAnsweredWith(owner, finishedAndOpenFeatures);

			expect(theTableIcon()).toBeEnabled();
		},
	);

	it.each(owners)(
		"a %s's Feature Size Percentiles table is titled Closed Features, in the instance's words",
		async (owner) => {
			await openTheFlowOverviewAnsweredWith(owner, finishedAndOpenFeatures, {
				features: "Epics",
			});

			expect(openTheTable()).toHaveAttribute("data-title", "Closed Epics");
		},
	);

	it.each(owners)(
		"a %s's Feature Size Percentiles table lists only the Features finished in the window, none still open",
		async (owner) => {
			await openTheFlowOverviewAnsweredWith(owner, finishedAndOpenFeatures);

			expect(rowsOf(openTheTable()).sort()).toEqual(["OE-001 17", "OE-011 4"]);
		},
	);

	it("a Portfolio's Feature Size Percentiles table leaves out a finished Feature sized by the Portfolio's default, as its percentiles do", async () => {
		await openTheFlowOverviewAnsweredWith("portfolio", [
			aFeature("OE-011", "Done", 4),
			aFeature("OE-013", "Done", 0, true),
		]);

		expect(rowsOf(openTheTable())).toEqual(["OE-011 4"]);
	});

	// OE-001 holds 17 Work Items on the Portfolio; this Team's answer carries its part, 4.
	it("a Team's Feature Size Percentiles table shows each Feature at the Team's own part of it", async () => {
		await openTheFlowOverviewAnsweredWith("team", [
			aFeature("OE-001", "Done", 4),
			aFeature("OE-011", "Done", 4),
		]);

		expect(rowsOf(openTheTable()).sort()).toEqual(["OE-001 4", "OE-011 4"]);
	});
});

describe("a team's aging chart while its Doing columns are on their way", () => {
	it("shows a lone spinner and no chart while the columns load", async () => {
		openTheDashboard("team", "flow-metrics", { doingStatesStatus: "loading" });
		await everythingHasLoaded();

		expect(statusOf("aging")).toBe("loading");
		expect(
			within(frameOf("aging")).getByRole("progressbar"),
		).toBeInTheDocument();
		expect(
			within(frameOf("aging")).queryByTestId("aging-chart"),
		).not.toBeInTheDocument();
	});

	it("says it couldn't be loaded when the columns could not be fetched, and draws no empty chart", async () => {
		openTheDashboard("team", "flow-metrics", { doingStatesStatus: "error" });
		await everythingHasLoaded();

		expect(statusOf("aging")).toBe("error");
		expect(
			within(frameOf("aging")).getByText(COULD_NOT_LOAD_MESSAGE),
		).toBeVisible();
		expect(
			within(frameOf("aging")).queryByTestId("aging-chart"),
		).not.toBeInTheDocument();
		expect(
			within(frameOf("aging")).queryByRole("progressbar"),
		).not.toBeInTheDocument();
	});

	it("shows the chart once the columns have arrived", async () => {
		openTheDashboard("team", "flow-metrics", { doingStatesStatus: "ready" });
		await everythingHasLoaded();

		expect(statusOf("aging")).toBe("ready");
		expect(within(frameOf("aging")).getByTestId("aging-chart")).toBeVisible();
	});

	it("leaves every other chart to load on its own while the columns are missing", async () => {
		openTheDashboard("team", "flow-metrics", { doingStatesStatus: "loading" });
		await everythingHasLoaded();

		expect(statusOf("throughput")).toBe("ready");
	});
});
