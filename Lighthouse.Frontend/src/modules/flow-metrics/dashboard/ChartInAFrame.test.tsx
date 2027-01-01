import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	act,
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { buildSchema, graphql } from "graphql";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import schemaText from "../../../../schema.graphql?raw";
import {
	ApiServiceContext,
	getApiServices,
} from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { asTheServerResolves } from "../../../tests/asTheServerResolves";
import { deferred } from "../../../tests/HeldMetricsService";
import {
	LEVELS,
	theServerAnswers,
	theTitlesAmong,
} from "../../../tests/MetricsReportKit";
import { lightTheme } from "../../../utils/theme/appThemes";
import type { UnitKey } from "../charts/chartUnit";
import type { DayRange } from "../reads/metricRead";
import cycleTimes from "../samples/cycle-times-answers.json";
import processBehaviour from "../samples/process-behaviour-answers.json";
import sizes from "../samples/size-and-estimates-answers.json";
import throughput from "../samples/throughput-and-arrivals-answers.json";
import timeAndBlocked from "../samples/time-and-blocked-answers.json";
import workInProgress from "../samples/work-in-progress-answers.json";
import { ChartInAFrame } from "./ChartInAFrame";
import { type LargeChartKey, largeChartsOf } from "./largeCharts";

/** A large chart in a frame of its own. The services are the real ones and only the network is stood in for. */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const LEAF_UNIT: UnitKey = { level: 1, number: 7 };
const UPPER_UNIT: UnitKey = { level: 3, number: 12 };
const TEN_DAYS: DayRange = { from: "2026-09-21", to: "2026-09-30" };
const TEN_DAYS_BEFORE: DayRange = { from: "2026-09-11", to: "2026-09-20" };

type Values = Record<string, unknown>;

const schema = buildSchema(schemaText);

const flowMetricsOf = (kind: "leafUnit" | "upperUnit"): Values => {
	const behaviour: Values = processBehaviour[kind];
	// Only one of the samples names the items behind its points.
	const behaviourOf = ({ metric }: { metric: string }) => ({
		items: [],
		...(behaviour[metric] as Values),
	});
	return {
		...timeAndBlocked[kind].flowMetrics,
		...sizes[kind].flowMetrics,
		...throughput[kind],
		...workInProgress[kind].flowMetrics,
		...cycleTimes[kind].flowMetrics,
		withinSleOverTime: behaviour.withinSleOverTime,
		percentilesOverTime: behaviour.percentilesCycleTime,
		processBehaviourOverTime: behaviour.limitsThroughput,
		processBehaviour: behaviourOf,
	};
};

/** Answers every large chart from the samples; a test may replace an answer, hold it back or make it fail. */
const theUnitAnswers = (
	replaced: Values = {},
	before: (range: Values, asked: string) => Promise<void> | void = () =>
		undefined,
) => {
	theServerAnswers(network, {});
	const everythingElse = network.getMockImplementation();
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		if (!config.url?.endsWith("/graphql")) return everythingElse?.(config);
		const { query, operationName, variables } = JSON.parse(config.data);
		await before(variables, operationName);
		const unit = ({ level, number }: UnitKey) => {
			const kind = level === 1 ? "leafUnit" : "upperUnit";
			return {
				level,
				number,
				sleRisk: [],
				flowMetrics: { ...flowMetricsOf(kind), ...replaced },
				flowMetricsOn: {
					blockedItems: timeAndBlocked[kind].flowMetricsOn.blockedItems.map(
						(item) => ({ ...item, isFeature: level > 1 }),
					),
					...workInProgress[kind].flowMetricsOn,
					...cycleTimes[kind].flowMetricsOn,
				},
			};
		};
		const data = await graphql({
			fieldResolver: asTheServerResolves,
			schema,
			source: query,
			variableValues: variables,
			rootValue: { unit, levels: LEVELS },
		});
		return {
			data: structuredClone(data),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});
};

const show = (chart: LargeChartKey, unit: UnitKey = LEAF_UNIT) => {
	const queryClient = new QueryClient();
	const services = getApiServices();
	const framed = (range: DayRange) => (
		<QueryClientProvider client={queryClient}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={services}>
						<TerminologyProvider>
							<ChartInAFrame chart={chart} unit={unit} range={range} />
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	const { rerender } = render(framed(TEN_DAYS));
	return { over: (range: DayRange) => rerender(framed(range)) };
};

const couldNotLoad = () => screen.queryByText(/^Could not load\b/);

const itHasArrived = async () => {
	expect(screen.getByRole("progressbar")).toBeInTheDocument();
	await waitFor(() => expect(screen.queryByRole("progressbar")).toBeNull());
	expect(couldNotLoad()).toBeNull();
};

const names: Record<LargeChartKey, string> = {
	cycleScatter: "Cycle Time Scatterplot",
	aging: "Work Item Aging",
	throughput: "Work Items Completed",
	wipOverTime: "Work Items In Progress Over Time",
	totalWorkItemAgeOverTime: "Work Items Total Work Item Age Over Time",
	arrivals: "Work Items Started",
	stacked: "Simplified Cumulative Flow Diagram",
	loadBalanceMatrix: "Load Balance Matrix",
	stateTimeCumulative: "Cumulative Time per State",
	blockedCountHistory: "Blocked Over Time",
	predictabilityScoreDetails: "Predictability Score",
	percentilesOverTime: "Percentiles Over Time",
	withinSleOverTime: "Within SLE Over Time",
	pbcOverTime: "PBC Over Time",
	throughputPbc: "Throughput Process Behaviour Chart",
	arrivalsPbc: "Arrivals Process Behaviour Chart",
	wipPbc: "Work In Progress Process Behaviour Chart",
	totalWorkItemAgePbc: "Total Work Item Age Process Behaviour Chart",
	cycleTimePbc: "Cycle Time Process Behaviour Chart",
	featureSizePbc: "Initiatives Size Process Behaviour Chart",
	workDistribution: "Work Distribution",
	featureSize: "Features Size",
	estimationVsCycleTime: "Estimation vs. Cycle Time",
};

const chartsOfALeafUnit = largeChartsOf("leaf");
const onItsLevel = (Object.keys(names) as LargeChartKey[]).map(
	(chart) =>
		[
			names[chart],
			chart,
			chartsOfALeafUnit.includes(chart) ? LEAF_UNIT : UPPER_UNIT,
		] as const,
);

beforeEach(() => {
	network.mockReset();
	theUnitAnswers();
});

describe("A large chart in a frame of its own", () => {
	it.each(onItsLevel)("draws %s once", async (name, chart, unit) => {
		show(chart, unit);
		await itHasArrived();

		expect(theTitlesAmong(name)).toEqual([name]);
	});

	it("names the state a bar of the time per state stands for", async () => {
		show("stateTimeCumulative");
		await itHasArrived();
		const drawing = screen
			.getByTestId("widget-shell-body-stateTimeCumulative")
			.querySelector<HTMLElement>("[role='none'][tabindex='0']");
		expect(drawing, "the bars cannot be reached by keyboard").not.toBeNull();

		act(() => drawing?.focus());
		fireEvent.keyDown(drawing as HTMLElement, { key: "ArrowRight" });

		const ofTheBar = await screen.findByTestId("cumulative-state-bar-tooltip");
		expect(within(ofTheBar).getByText("In Progress")).toBeVisible();
	});

	it.each([
		[
			"cycleScatter",
			"No data available",
			{
				cycleTimes: {
					...cycleTimes.leafUnit.flowMetrics.cycleTimes,
					items: [],
				},
			},
		],
		[
			"estimationVsCycleTime",
			"No estimates to show",
			{
				estimateAgainstCycleTime: {
					...sizes.leafUnit.flowMetrics.estimateAgainstCycleTime,
					status: "NOT_CONFIGURED",
					dataPoints: [],
				},
			},
		],
	] as const)(
		"is named also where it has nothing to draw (%s)",
		async (chart, sentence, answers) => {
			theUnitAnswers(answers);

			show(chart);
			await itHasArrived();

			expect(screen.getByText(sentence)).toBeVisible();
			expect(theTitlesAmong(names[chart])).toEqual([names[chart]]);
		},
	);

	it("asks for the names of the parents once, after all of its items are in", async () => {
		const itemsInProgress = deferred<void>();
		const { cycleTimes: closed } = cycleTimes.leafUnit.flowMetrics;
		const itsParentHasNoItemInProgress = {
			...closed.items[0],
			parentReferenceId: "PAY-2",
		};
		theUnitAnswers(
			{ cycleTimes: { ...closed, items: [itsParentHasNoItemInProgress] } },
			(_, asked) =>
				asked === "ItemsInProgress" ? itemsInProgress.promise : undefined,
		);
		const wereAsked = (what: string) =>
			network.mock.calls.filter(([{ url, data }]) =>
				`${url} ${data}`.includes(what),
			);
		show("workDistribution");
		await waitFor(() => expect(wereAsked("ClosedItems")).toHaveLength(1));
		await act(async () => undefined);

		itemsInProgress.resolve();
		await itHasArrived();

		expect(wereAsked("/features/references")).toHaveLength(1);
	});

	it("shows nothing of the days before while the answer for other days is on its way, nor when that fails, until Retry brings it", async () => {
		const first = deferred<void>();
		const second = deferred<void>();
		const answers = [first, second];
		theUnitAnswers({}, ({ from }) =>
			from === TEN_DAYS_BEFORE.from ? answers.shift()?.promise : undefined,
		);
		const chart = show("throughput");
		await itHasArrived();
		const total = () => screen.queryByText(/^Total: /);
		const drawings = () =>
			screen
				.getByTestId("widget-shell-body-throughput")
				.querySelectorAll("svg:not([class*='CircularProgress'])");
		expect(total()).toHaveTextContent("Total: 3 Work Items");
		expect(drawings()).not.toHaveLength(0);

		chart.over(TEN_DAYS_BEFORE);

		expect(await screen.findByRole("progressbar")).toBeInTheDocument();
		expect(total()).toBeNull();
		expect(drawings()).toHaveLength(0);
		expect(theTitlesAmong(names.throughput)).toEqual([names.throughput]);
		first.reject(new Error("the server is gone"));
		await waitFor(() => expect(couldNotLoad()).toBeVisible());
		expect(total()).toBeNull();

		fireEvent.click(screen.getByRole("button", { name: "Retry" }));
		second.resolve();

		await waitFor(() => expect(total()).toBeVisible());
		expect(couldNotLoad()).toBeNull();
		expect(screen.queryByRole("progressbar")).toBeNull();
	});

	it("counts the outliers beside its title only while the chart itself is there", async () => {
		const next = deferred<void>();
		theUnitAnswers(
			{
				cycleTimes: {
					...cycleTimes.leafUnit.flowMetrics.cycleTimes,
					outliers: { limit: 5.5, itemIds: [10073] },
				},
			},
			({ from }, asked) =>
				from === TEN_DAYS_BEFORE.from && asked === "CycleTimePercentiles"
					? next.promise
					: undefined,
		);
		const chart = show("cycleScatter");
		await itHasArrived();
		expect(
			screen.getByRole("button", { name: "About Cycle Time Scatterplot" }),
		).toBeVisible();
		const outliers = () => screen.queryByTestId("outlier-chip");
		expect(outliers()).toHaveTextContent("1 outlier");

		chart.over(TEN_DAYS_BEFORE);

		await screen.findByRole("progressbar");
		expect(outliers()).toBeNull();
		next.reject(new Error("the server is gone"));
		await waitFor(() => expect(couldNotLoad()).toBeVisible());
		expect(outliers()).toBeNull();
	});
});
