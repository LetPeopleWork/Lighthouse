import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import type { ComponentType } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { COULD_NOT_LOAD_MESSAGE } from "../../pages/Common/MetricsView/WidgetShell";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../tests/actAndSettle";
import { asksForBlackoutDays } from "../../tests/blackoutDaysAsked";
import {
	type Answers,
	answerTo,
	askedIn,
	type Question,
	questionIn,
} from "../../tests/timeAndBlockedServer";
import { turnColumn } from "../../tests/WorkItemsDialogTestKit";
import { parseLocalDate } from "../../utils/date/localDate";
import { lightTheme } from "../../utils/theme/appThemes";
import sample from "./samples/size-and-estimates-answers.json";

/**
 * The charts of size and estimates where there is no Metrics tab around them: each is given which unit and which days, and
 * finds everything else itself. The services are the real ones and only the network is stood in for.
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

// A browser draws only where there is room, and there is none here, so the two scatter charts say what they are handed.
vi.mock("../../components/Common/Charts/FeatureSizeScatterPlotChart", () => ({
	default: ({
		sizeDataPoints,
		hiddenCount,
		sizePercentileValues,
		estimationData,
	}: {
		sizeDataPoints: { name: string; size: number }[];
		hiddenCount?: number | null;
		sizePercentileValues?: { percentile: number; value: number }[];
		estimationData?: {
			featureEstimations: {
				featureId: number;
				estimationDisplayValue: string;
			}[];
		};
	}) => (
		<div>
			<p data-testid="sizes">
				{sizeDataPoints.map(({ name, size }) => `${name}=${size}`).join(",")}
			</p>
			<p data-testid="left-out">{String(hiddenCount)}</p>
			<p data-testid="size-lines">
				{sizePercentileValues
					?.map(({ percentile, value }) => `${percentile}=${value}`)
					.join(",")}
			</p>
			<p data-testid="estimates">
				{estimationData?.featureEstimations
					.map(
						(estimate) =>
							`${estimate.featureId}=${estimate.estimationDisplayValue}`,
					)
					.join(",") ?? ""}
			</p>
		</div>
	),
}));

vi.mock("../../components/Common/Charts/EstimationVsCycleTimeChart", () => ({
	default: ({
		data,
	}: {
		data: {
			dataPoints: { estimationDisplayValue: string; cycleTime: number }[];
		};
	}) => (
		<p data-testid="points">
			{data.dataPoints
				.map((point) => `${point.estimationDisplayValue}=${point.cycleTime}`)
				.join(",")}
		</p>
	),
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

const CHARTS = [
	"FeatureSizeChart",
	"FeatureSizePercentilesTile",
	"EstimateAgainstCycleTimeChart",
	"WorkDistributionChart",
] as const;
type ChartName = (typeof CHARTS)[number];

const LEAF_UNIT = { level: 1, number: 7 };
const UPPER_UNIT = { level: 3, number: 12 };
const NINE_DAYS: Days = { from: "2026-09-22", to: "2026-09-30" };
const NINE_DAYS_BEFORE: Days = { from: "2026-09-13", to: "2026-09-21" };

const answersOf = (level: number): Answers =>
	level === 1 ? sample.leafUnit : sample.upperUnit;

/** A range in which the unit has no Feature and no Work Item. */
const nothingIn = (level: number): Answers => {
	const { flowMetrics } = level === 1 ? sample.leafUnit : sample.upperUnit;
	return {
		flowMetrics: {
			...flowMetrics,
			featureSizes: {
				...flowMetrics.featureSizes,
				items: [],
				hiddenCount: 0,
				percentiles: [],
			},
			sizeAgainstEstimate: flowMetrics.sizeAgainstEstimate && {
				...flowMetrics.sizeAgainstEstimate,
				featureEstimations: [],
			},
			estimateAgainstCycleTime: {
				...flowMetrics.estimateAgainstCycleTime,
				dataPoints: [],
				items: [],
			},
			cycleTimes: { items: [] },
		},
		flowMetricsOn: { itemsInProgress: [] },
	};
};

const isAQuestion = ({ url }: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql");

const theServerAnswers = (
	reply: (question: Question) => Promise<void> = async () => {},
	answers: (level: number) => Answers = answersOf,
) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForBlackoutDays(config)) return { data: { blackoutPeriods: [] } };
			if (isAQuestion(config)) {
				const question = questionIn(config);
				await reply(question);
				return answerTo(question, answers(question.variables.level as number));
			}
			if (config.url?.includes("/features")) return [];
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
					}
				: { id, name: "Checkout", features: [], involvedTeams: [] };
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
const openTheCharts = (
	unit = LEAF_UNIT,
	names: readonly ChartName[] = CHARTS,
) => {
	const charts = names.map((name) => [name, chartNamed(name)] as const);
	const place = (range: Days) => (
		<QueryClientProvider client={queryClient}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={getApiServices()}>
						{charts.map(([name, Chart]) => (
							<section key={name} aria-label={name}>
								<Chart unit={unit} range={range} />
							</section>
						))}
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	const { rerender } = render(place(NINE_DAYS));
	return (range: Days) => rerender(place(range));
};

const theChart = (name: ChartName) =>
	within(screen.getByRole("region", { name }));
const says = async (name: ChartName, testId: string, text: string) =>
	vi.waitFor(() =>
		expect(theChart(name).getByTestId(testId).textContent).toBe(text),
	);
const sizeOfPercentile = async (percentile: number, size: number) =>
	expect(
		await theChart("FeatureSizePercentilesTile").findByTestId(
			`percentile-row-${percentile}`,
		),
	).toHaveTextContent(new RegExp(`^${size}\\b`));
/** The row of a parent in the work distribution, with its share and count. */
const parentRow = (parent: string) =>
	theChart("WorkDistributionChart")
		.getByRole("cell", { name: parent })
		.closest("tr") as HTMLElement;

const questions = () =>
	server.mock.calls
		.filter(([config]) => isAQuestion(config))
		.map(([config]) => questionIn(config));
const asked = (name: string) =>
	questions()
		.flatMap(askedIn)
		.filter((part) => part.name === name)
		.map(({ choices }) => choices);
const metricsAddressesAsked = () =>
	server.mock.calls
		.map(([config]) => String(config.url))
		.filter((url) => url.includes("/metrics/"));

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("The charts of size and estimates outside the Metrics tab", () => {
	it.each([
		[
			"a leaf unit",
			LEAF_UNIT,
			"Pay by invoice=3,Address search=2,Shared basket=5",
			"2",
			"50=3,70=5,85=5,95=5",
			"",
			3,
		],
		[
			"an upper unit",
			UPPER_UNIT,
			"Pay by card=5,Card number is cut off=6,Refund a payment=11,Pay by invoice=0",
			"0",
			"50=5,70=6,85=6,95=6",
			"20121=5,20123=8,20124=3",
			5,
		],
	] as const)(
		"shows the four of %s from a unit and a range alone, asking each answer once",
		async (_, unit, sizes, leftOut, lines, estimates, median) => {
			theServerAnswers();

			openTheCharts(unit);

			await says("FeatureSizeChart", "sizes", sizes);
			await says("FeatureSizeChart", "left-out", leftOut);
			await says("FeatureSizeChart", "size-lines", lines);
			await says("FeatureSizeChart", "estimates", estimates);
			await sizeOfPercentile(50, median);
			await says("EstimateAgainstCycleTimeChart", "points", "5=6,8=7");
			await vi.waitFor(() =>
				expect(parentRow("PAY-1")).toHaveTextContent("80.0%4"),
			);
			expect(parentRow("No Parent")).toHaveTextContent("20.0%1");
			for (const name of [
				"featureSizes",
				"estimateAgainstCycleTime",
				"cycleTimes",
			]) {
				expect(asked(name), name).toEqual([
					expect.objectContaining({ ...unit, ...NINE_DAYS }),
				]);
			}
			expect(asked("itemsInProgress")).toEqual([
				expect.objectContaining({ ...unit, day: NINE_DAYS.to }),
			]);
			expect(asked("sizeAgainstEstimate")).toHaveLength(
				estimates === "" ? 0 : 1,
			);
			expect(metricsAddressesAsked()).toEqual([]);
		},
	);

	it.each([
		["a leaf unit", LEAF_UNIT, "Pay by card"],
		["an upper unit", UPPER_UNIT, "Refund a payment"],
	] as const)(
		"lists the items of the clicked parent of the work distribution of %s",
		async (_, unit, name) => {
			theServerAnswers();
			openTheCharts(unit, ["WorkDistributionChart"]);
			await vi.waitFor(() => expect(parentRow("PAY-1")).toBeInTheDocument());

			fireEvent.click(parentRow("PAY-1"));

			const list = await screen.findByRole("dialog");
			expect(list).toHaveTextContent("for PAY-1 (4 items)");
			expect(within(list).getAllByText(name).length).toBeGreaterThan(0);
			expect(within(list).queryByText("Pay by invoice")).toBeNull();
		},
	);

	it.each([
		["a leaf unit", LEAF_UNIT],
		["an upper unit", UPPER_UNIT],
	] as const)(
		"shows each chart of %s as empty when the range holds nothing",
		async (_, unit) => {
			theServerAnswers(undefined, nothingIn);

			openTheCharts(unit);

			await says("FeatureSizeChart", "sizes", "");
			await says("FeatureSizeChart", "left-out", "0");
			await says("EstimateAgainstCycleTimeChart", "points", "");
			expect(
				await theChart("WorkDistributionChart").findByText(
					"No work items to display",
				),
			).toBeVisible();
			await vi.waitFor(() =>
				expect(
					theChart("FeatureSizePercentilesTile").queryByRole("progressbar"),
				).toBeNull(),
			);
			expect(
				theChart("FeatureSizePercentilesTile").queryByTestId(
					"percentile-row-50",
				),
			).toBeNull();
			for (const name of CHARTS) {
				expect(theChart(name).queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
			}
		},
	);

	it.each([
		["FeatureSizeChart", "featureSizes", "EstimateAgainstCycleTimeChart"],
		["FeatureSizePercentilesTile", "featureSizes", "WorkDistributionChart"],
		["FeatureSizeChart", "sizeAgainstEstimate", "WorkDistributionChart"],
		[
			"EstimateAgainstCycleTimeChart",
			"estimateAgainstCycleTime",
			"FeatureSizeChart",
		],
		["WorkDistributionChart", "cycleTimes", "FeatureSizeChart"],
		[
			"WorkDistributionChart",
			"itemsInProgress",
			"EstimateAgainstCycleTimeChart",
		],
	] as const)(
		"%s shows a spinner, then says %s could not be loaded, while another chart shows",
		async (name, field, neighbour) => {
			const fail: (() => void)[] = [];
			theServerAnswers((question) =>
				askedIn(question).some((part) => part.name === field)
					? new Promise((_, reject) =>
							fail.push(() => reject(new Error("the server is gone"))),
						)
					: Promise.resolve(),
			);
			openTheCharts(UPPER_UNIT);
			await vi.waitFor(() => expect(fail).not.toHaveLength(0));

			expect(theChart(name).getByRole("progressbar")).toBeInTheDocument();
			await actAndSettle(() => {
				for (const failed of fail) failed();
			});

			expect(
				await theChart(name).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			await vi.waitFor(() =>
				expect(theChart(neighbour).queryByRole("progressbar")).toBeNull(),
			);
			expect(
				theChart(neighbour).queryByText(COULD_NOT_LOAD_MESSAGE),
			).toBeNull();
		},
	);

	it("offers the forecast of a Feature of an upper unit in the list behind the size chart", async () => {
		const user = userEvent.setup();
		theServerAnswers();
		openTheCharts(UPPER_UNIT, ["FeatureSizeChart"]);
		await says("FeatureSizeChart", "left-out", "0");
		const feature = sample.upperUnit.flowMetrics.featureSizes.items.find(
			({ name }) => name === "Pay by card",
		);
		const expected = parseLocalDate(
			feature?.forecasts.dates[0].expectedDate ?? "",
		) as Date;

		await user.click(
			theChart("FeatureSizeChart").getByTestId("widget-view-data-featureSize"),
		);
		await screen.findByRole("dialog");
		await turnColumn(user, "forecasts", true);

		const row = within(screen.getByRole("dialog"))
			.getByText("Pay by card")
			.closest<HTMLElement>("[role='row']") as HTMLElement;
		expect(
			within(row).getByTestId("feature-forecast-cell"),
			"WHAT: the list behind the size chart holds no forecast for a Feature. WHY: the reader can turn the column on and would find it empty. HOW: ask for the forecasts of the items.",
		).toHaveTextContent(expected.toLocaleDateString());
	});

	it("dims the earlier chart under a spinner while a new range is on its way, then shows its answer", async () => {
		theServerAnswers();
		const show = openTheCharts(LEAF_UNIT, ["FeatureSizeChart"]);
		const earlier = "Pay by invoice=3,Address search=2,Shared basket=5";
		await says("FeatureSizeChart", "sizes", earlier);
		const frame = () =>
			theChart("FeatureSizeChart").getByTestId("widget-shell-body-featureSize");
		const held: (() => void)[] = [];
		theServerAnswers(
			() => new Promise((answered) => held.push(answered)),
			nothingIn,
		);

		show(NINE_DAYS_BEFORE);
		await vi.waitFor(() =>
			expect(asked("featureSizes").at(-1)).toMatchObject(NINE_DAYS_BEFORE),
		);

		expect(
			theChart("FeatureSizeChart").getByRole("progressbar"),
		).toBeInTheDocument();
		expect(frame()).toHaveStyle({ opacity: "0.4" });
		expect(theChart("FeatureSizeChart").getByTestId("sizes").textContent).toBe(
			earlier,
		);
		theServerAnswers(undefined, nothingIn);
		await actAndSettle(() => {
			for (const answered of held) answered();
		});

		await says("FeatureSizeChart", "sizes", "");
		await vi.waitFor(() =>
			expect(
				theChart("FeatureSizeChart").queryByRole("progressbar"),
			).toBeNull(),
		);
		expect(frame()).not.toHaveStyle({ opacity: "0.4" });
	});
});
