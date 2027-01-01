import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, fireEvent, render, screen, within } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import type { ComponentType, ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { COULD_NOT_LOAD_MESSAGE } from "../../pages/Common/MetricsView/WidgetShell";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../tests/actAndSettle";
import { deferred } from "../../tests/HeldMetricsService";
import { asksForLevels } from "../../tests/levelsAsked";
import { lightTheme } from "../../utils/theme/appThemes";
import sample from "./samples/work-in-progress-answers.json";

/**
 * The chart of work in progress over time where there is no Metrics tab around it: it is given which unit and which days, and finds
 * everything else itself. The services are the real ones and only the network is stood in for.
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

// A browser draws a line only where there is room, and there is none here, so the line says its values.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	LineChart: ({
		series,
		onLineClick,
	}: {
		series: { data: number[] }[];
		onLineClick: (event: unknown, point: { dataIndex: number }) => void;
	}) => (
		<button
			type="button"
			data-testid="line"
			onClick={(event) => onLineClick(event, { dataIndex: 4 })}
		>
			{series[0].data.join(",")}
		</button>
	),
}));

type Days = { readonly from: string; readonly to: string };
type ChartOutsideTheTab = ComponentType<{
	readonly unit: { readonly level: number; readonly number: number };
	readonly range: Days;
}>;

// Looked up rather than imported, so that a chart that is not there yet fails a check instead of the whole file.
const entries = import.meta.glob<Record<string, unknown>>("./index.ts", {
	eager: true,
});
const theChart = (): ChartOutsideTheTab => {
	const chart = entries["./index.ts"].WorkInProgressChart;
	expect(
		chart,
		"WHAT: the module offers no chart of work in progress that stands alone. WHY: a page or a report has only a unit and a range, not the Metrics tab. HOW: export WorkInProgressChart, which takes the two and finds the rest itself.",
	).toBeDefined();
	return chart as ChartOutsideTheTab;
};

const LEAF_UNIT = { level: 1, number: 7 };
const TEN_DAYS: Days = { from: "2026-09-21", to: "2026-09-30" };
const TEN_DAYS_BEFORE: Days = { from: "2026-09-11", to: "2026-09-20" };
const TEN_DAYS_EARLIER: Days = { from: "2026-09-01", to: "2026-09-10" };

const answer = sample.leafUnit.flowMetrics.workInProgress;
type Answer = typeof answer;
type Reply = () => Promise<Answer>;

/** An answer that can be told from the sample: nothing was in progress on any of its days. */
const nothing: Answer = {
	...answer,
	days: answer.days.map(() => ({ itemIds: [] })),
	items: [],
};
/** An answer unlike both: one item on every day. */
const oneADay: Answer = {
	...answer,
	days: answer.days.map(() => ({ itemIds: [10073] })),
	items: answer.items.filter(({ id }) => id === 10073),
};
const lineOf = ({ days }: Answer) =>
	days.map(({ itemIds }) => itemIds.length).join(",");

const unit = {
	id: 7,
	name: "Checkout",
	hasForecastFilter: false,
	lastUpdated: "2026-10-02T07:00:00Z",
	systemWIPLimit: 4,
	features: [],
	involvedTeams: [],
};
const settings = { id: 7, name: "Checkout" };

const theServerAnswers = (reply: Reply) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForLevels(config)) return { data: { levels: [] } };
			if (config.url?.endsWith("/graphql")) {
				const workInProgress = await reply();
				return { data: { unit: { flowMetrics: { workInProgress } } } };
			}
			return config.url?.endsWith("/settings") ? settings : unit;
		};
		return {
			data: await answered(),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});

const place = (children: ReactNode) => (
	<QueryClientProvider client={queryClient}>
		<ThemeProvider theme={lightTheme}>
			<MemoryRouter>
				<ApiServiceContext.Provider value={getApiServices()}>
					{children}
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</ThemeProvider>
	</QueryClientProvider>
);

const openTheChart = () => {
	const Chart = theChart();
	const { rerender } = render(
		place(<Chart unit={LEAF_UNIT} range={TEN_DAYS} />),
	);
	return (range: Days) =>
		rerender(place(<Chart unit={LEAF_UNIT} range={range} />));
};

const line = () => screen.getByTestId("line").textContent;
const theFrame = () =>
	screen
		.getByTestId("line")
		.closest<HTMLElement>("[data-testid^='widget-shell-body-']");

const theQuestionsAsked = () =>
	server.mock.calls.filter(
		([config]) => config.url?.endsWith("/graphql") && !asksForLevels(config),
	);

const askedAbout = () =>
	theQuestionsAsked().map(([config]) => JSON.parse(config.data).variables);
const theQuestions = () =>
	theQuestionsAsked().map(([config]) => String(JSON.parse(config.data).query));

/** The kept answer for the range that starts on that day, which stays readable after it is forgotten. */
const answerKeptFor = ({ from }: Days) => {
	const kept = queryClient
		.getQueryCache()
		.findAll()
		.find(({ queryKey }) => {
			const key = JSON.stringify(queryKey);
			return key.includes("workInProgress") && key.includes(from);
		});
	expect(
		kept,
		"WHAT: no answer is kept for that range. WHY: a late answer can only be told from one that never came. HOW: keep each answer by its unit and range.",
	).toBeDefined();
	return kept as NonNullable<typeof kept>;
};

/** Lets whatever an arrived answer set off reach the screen. */
const theScreenCatchesUp = () =>
	act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

let queryClient: QueryClient;

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("The chart of work in progress outside the Metrics tab", () => {
	it("draws the items in progress per day with the limit, from a unit and a range alone", async () => {
		theServerAnswers(async () => answer);

		openTheChart();

		expect(await screen.findByTestId("line")).toHaveTextContent(lineOf(answer));
		expect(
			screen.getByText("Work Items In Progress Over Time"),
		).toBeInTheDocument();
		expect(screen.getByText("System WIP Limit")).toBeInTheDocument();
		expect(askedAbout()).toEqual([{ ...LEAF_UNIT, ...TEN_DAYS }]);
		expect(theQuestions().join()).toContain("workInProgress");
		expect(theQuestions().join()).not.toMatch(
			/forecasts|staleness|predictability|itemsInProgress/,
		);
		fireEvent.click(screen.getByTestId("line"));
		const list = await screen.findByRole("dialog");
		expect(within(list).getByText("Refund a payment")).toBeInTheDocument();
		expect(within(list).getByText("Pay by invoice")).toBeInTheDocument();
		expect(within(list).queryByText("Pay by card")).toBeNull();
	});

	it("shows only a spinner until the first answer arrives", async () => {
		const first = deferred<Answer>();
		theServerAnswers(() => first.promise);

		openTheChart();
		await vi.waitFor(() => expect(theQuestionsAsked()).toHaveLength(1));

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByTestId("line")).toBeNull();
		expect(screen.queryByText("No data available")).toBeNull();
		await actAndSettle(() => first.resolve(answer));
		expect(await screen.findByTestId("line")).toBeVisible();
		expect(screen.queryByRole("progressbar")).toBeNull();
	});

	it("says that it could not be loaded, and asks again once the days change", async () => {
		theServerAnswers(() => Promise.reject(new Error("the server is gone")));
		const show = openTheChart();

		expect(await screen.findByText(COULD_NOT_LOAD_MESSAGE)).toBeVisible();
		expect(theQuestionsAsked()).toHaveLength(1);
		theServerAnswers(async () => answer);
		show(TEN_DAYS_BEFORE);

		expect(await screen.findByTestId("line")).toHaveTextContent(lineOf(answer));
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		expect(askedAbout()[1]).toEqual({ ...LEAF_UNIT, ...TEN_DAYS_BEFORE });
	});

	it("dims the older chart while a new range is on its way and never shows a late answer", async () => {
		theServerAnswers(async () => answer);
		const show = openTheChart();
		await screen.findByTestId("line");
		const held: ((late: Answer) => void)[] = [];
		theServerAnswers(() => new Promise((resolve) => held.push(resolve)));

		show(TEN_DAYS_BEFORE);
		await vi.waitFor(() => expect(held).toHaveLength(1));
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(theFrame()).toHaveStyle({ opacity: "0.4" });
		show(TEN_DAYS_EARLIER);
		await vi.waitFor(() => expect(held).toHaveLength(2));
		const late = answerKeptFor(TEN_DAYS_BEFORE);
		await actAndSettle(() => held[0](nothing));
		await vi.waitFor(() => expect(late.state.status).toBe("success"));
		await theScreenCatchesUp();

		expect(line()).toBe(lineOf(answer));
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(askedAbout().slice(1)).toEqual([
			{ ...LEAF_UNIT, ...TEN_DAYS_BEFORE },
			{ ...LEAF_UNIT, ...TEN_DAYS_EARLIER },
		]);
		await actAndSettle(() => held[1](oneADay));

		await vi.waitFor(() => expect(line()).toBe(lineOf(oneADay)));
		expect(screen.queryByRole("progressbar")).toBeNull();
		expect(theFrame()).not.toHaveStyle({ opacity: "0.4" });
	});
});
