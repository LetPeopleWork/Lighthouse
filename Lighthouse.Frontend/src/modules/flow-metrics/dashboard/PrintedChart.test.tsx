import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor, within } from "@testing-library/react";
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
import {
	LEVELS,
	theServerAnswers,
	theTitlesAmong,
} from "../../../tests/MetricsReportKit";
import { lightTheme } from "../../../utils/theme/appThemes";
import cycleTimes from "../samples/cycle-times-answers.json";
import processBehaviour from "../samples/process-behaviour-answers.json";
import sizes from "../samples/size-and-estimates-answers.json";
import throughput from "../samples/throughput-and-arrivals-answers.json";
import timeAndBlocked from "../samples/time-and-blocked-answers.json";
import workInProgress from "../samples/work-in-progress-answers.json";
import { type LargeChartKey, largeChartsOf } from "./largeCharts";
import { PrintedChart } from "./PrintedChart";

/** A large chart on paper. The services are the real ones and only the network is stood in for. */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const CYCLE_TIME = "Cycle Time";
const TEN_DAYS = { from: "2026-09-21", to: "2026-09-30" };
const chartsOfALeafUnit = largeChartsOf("leaf");
const everyChart = [
	...new Set([...chartsOfALeafUnit, ...largeChartsOf("upper")]),
];

/** What the picker calls each chart, for a unit on a level that has it. */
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

const schema = buildSchema(schemaText);

type Values = Record<string, unknown>;

/** Answers every large chart from the samples, or with what a test puts in their place. */
const theUnitAnswers = (replaced: Values = {}) => {
	theServerAnswers(network, {});
	const everythingElse = network.getMockImplementation();
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		if (!config.url?.endsWith("/graphql")) return everythingElse?.(config);
		const { query, variables } = JSON.parse(config.data);
		const unit = ({ level, number }: { level: number; number: number }) => {
			const kind = level === 1 ? "leafUnit" : "upperUnit";
			const behaviour: Values = processBehaviour[kind];
			return {
				level,
				number,
				sleRisk: [],
				flowMetrics: {
					...timeAndBlocked[kind].flowMetrics,
					...sizes[kind].flowMetrics,
					...throughput[kind],
					...workInProgress[kind].flowMetrics,
					...cycleTimes[kind].flowMetrics,
					withinSleOverTime: behaviour.withinSleOverTime,
					percentilesOverTime: behaviour.percentilesCycleTime,
					processBehaviourOverTime: behaviour.limitsThroughput,
					processBehaviour: ({ metric }: { metric: string }) => ({
						items: [],
						...(behaviour[metric] as Values),
					}),
					...replaced,
				},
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
			rootValue: { unit, blackoutPeriods: [], levels: LEVELS },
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

const print = async (chart: LargeChartKey) => {
	const client = new QueryClient();
	const services = getApiServices();
	const tell = vi.fn();
	const roomForTheList = document.createElement("div");
	const unit = chartsOfALeafUnit.includes(chart)
		? { level: 1, number: 7 }
		: { level: 3, number: 12 };
	const page = (room: HTMLElement | null) => (
		<QueryClientProvider client={client}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={services}>
						<TerminologyProvider>
							<PrintedChart
								chart={chart}
								unit={unit}
								range={TEN_DAYS}
								tell={tell}
								roomForTheList={room}
							/>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	const { container, rerender } = render(page(null), {
		container: document.body.appendChild(document.createElement("section")),
	});
	container.after(roomForTheList);
	await waitFor(() => expect(tell).toHaveBeenLastCalledWith("ready"));
	// A page has the room only once it stands, which may be after the chart is drawn.
	rerender(page(roomForTheList));
	return { roomForTheList, container };
};

beforeEach(() => {
	network.mockReset();
	theUnitAnswers();
});

describe("A large chart on paper", () => {
	it.each(everyChart.map((chart) => [names[chart], chart] as const))(
		"is called %s, once",
		async (name, chart) => {
			await print(chart);

			expect(theTitlesAmong(name)).toEqual([name]);
			expect(screen.queryAllByRole("heading", { name: CYCLE_TIME })).toEqual(
				[],
			);
		},
	);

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

			await print(chart);

			expect(screen.getByText(sentence)).toBeVisible();
			expect(theTitlesAmong(names[chart])).toEqual([names[chart]]);
		},
	);

	it("leaves to its plot the room its card keeps free on the screen", async () => {
		const { container } = await print("aging");

		const card = [
			...container.querySelectorAll(".MuiCard-root, .MuiCardContent-root"),
		];
		expect(card.map((part) => getComputedStyle(part).padding)).toEqual([
			"0px",
			"0px",
		]);
	});

	it("puts its list into the room beside it, where the list may be longer than the chart is high", async () => {
		const { container, roomForTheList } = await print("workDistribution");

		expect(within(container).queryByRole("table")).toBeNull();
		expect(within(roomForTheList).getAllByRole("table")).toHaveLength(1);
	});
});
