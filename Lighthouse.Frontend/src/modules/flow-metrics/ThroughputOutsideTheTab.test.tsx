import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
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
import { dayOfRun } from "../../utils/date/dayOfRun";
import sample from "./samples/throughput-and-arrivals-answers.json";

/**
 * The throughput chart where there is no Metrics tab around it: it is given which unit and which days, and finds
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

// A browser draws bars only where there is room, and there is none here, so each bar says its day and its height.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	BarChart: ({
		dataset,
		onItemClick,
	}: {
		dataset: { day: string; value: number }[];
		onItemClick: (event: unknown, bar: { dataIndex: number }) => void;
	}) => (
		<div>
			{dataset.map(({ day, value }, dataIndex) => (
				<button
					type="button"
					key={day}
					data-testid="bar"
					onClick={(event) => onItemClick(event, { dataIndex })}
				>
					{`${day}: ${value}`}
				</button>
			))}
		</div>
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
	const chart = entries["./index.ts"].ThroughputChart;
	expect(
		chart,
		"WHAT: the module offers no throughput chart that stands alone. WHY: a page or a report has only a unit and a range, not the Metrics tab. HOW: export ThroughputChart, which takes the two and finds the rest itself.",
	).toBeDefined();
	return chart as ChartOutsideTheTab;
};

const LEAF_UNIT = { level: 1, number: 7 };
const UPPER_UNIT = { level: 3, number: 12 };
const TEN_DAYS: Days = { from: "2026-09-21", to: "2026-09-30" };
const TEN_DAYS_BEFORE: Days = { from: "2026-09-11", to: "2026-09-20" };

type Question = {
	readonly query: string;
	readonly variables: Record<string, unknown>;
};
type Answer = { readonly total: number };
type Reply = (question: Question) => Promise<Answer>;

const samplesOf = ({ variables }: Question) =>
	variables.level === UPPER_UNIT.level ? sample.upperUnit : sample.leafUnit;

const asksForTheFilteredView = ({ query, variables }: Question) =>
	/\bFILTERED\b/.test(query) || Object.values(variables).includes("FILTERED");

const fromTheSample: Reply = async (question) =>
	asksForTheFilteredView(question)
		? samplesOf(question).throughputFiltered
		: samplesOf(question).throughput;

const settings = {
	id: 7,
	name: "Checkout",
	forecastFilterRuleSetJson: JSON.stringify({
		version: 1,
		mode: "or",
		conditions: [
			{ fieldKey: "workitem.type", operator: "equals", value: "Bug" },
		],
	}),
};
const unit = {
	id: 7,
	name: "Checkout",
	hasForecastFilter: true,
	lastUpdated: "2026-10-02T07:00:00Z",
	features: [],
	involvedTeams: [],
};

const theServerAnswers = (reply: Reply) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForLevels(config)) return { data: { levels: [] } };
			if (config.url?.endsWith("/graphql")) {
				const throughput = await reply(JSON.parse(config.data));
				return { data: { unit: { flowMetrics: { throughput } } } };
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
		<MemoryRouter>
			<ApiServiceContext.Provider value={getApiServices()}>
				{children}
			</ApiServiceContext.Provider>
		</MemoryRouter>
	</QueryClientProvider>
);

const openTheChart = (of = LEAF_UNIT) => {
	const Chart = theChart();
	const { rerender } = render(place(<Chart unit={of} range={TEN_DAYS} />));
	return (next: { unit?: typeof LEAF_UNIT; range?: Days }) =>
		rerender(place(<Chart unit={of} range={TEN_DAYS} {...next} />));
};

const barsOnScreen = () =>
	screen.getAllByTestId("bar").map((bar) => bar.textContent);

const theFrameAround = (text: RegExp) =>
	screen
		.getByText(text)
		.closest<HTMLElement>("[data-testid^='widget-shell-body-']");

const barsOf = (days: readonly { itemIds: number[] }[]) =>
	days.map(
		({ itemIds }, index) =>
			`${dayOfRun(new Date(2026, 8, 21), index).toLocaleDateString()}: ${itemIds.length}`,
	);

let queryClient: QueryClient;

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("The throughput chart outside the Metrics tab", () => {
	it.each([
		[
			"a leaf unit",
			LEAF_UNIT,
			sample.leafUnit.throughput,
			["ID", "Name", "Type", "State", "Closed", "Cycle Time"],
			["User Story", "Bug"],
			"Total: 3 Work Items",
		],
		[
			"an upper unit",
			UPPER_UNIT,
			sample.upperUnit.throughput,
			["ID", "Name", "Type", "State", "Owned by", "Closed", "Cycle Time"],
			["Epic", "Payments"],
			"Total: 3 Features",
		],
	])(
		"draws a bar per day for %s, counts its items by their own word and opens those behind a bar",
		async (_unit, of, answer, columns, inTheList, total) => {
			theServerAnswers(fromTheSample);

			openTheChart(of);

			expect(await screen.findByText(total)).toBeVisible();
			expect(barsOnScreen()).toEqual(barsOf(answer.days));

			fireEvent.click(screen.getAllByTestId("bar")[2]);

			const list = await screen.findByRole("dialog");
			expect(
				within(list)
					.getAllByRole("columnheader")
					.map((column) => column.textContent),
			).toEqual(columns);
			for (const text of [
				"Pay by card",
				"Card number is cut off",
				...inTheList,
			]) {
				expect(within(list).getAllByText(text)[0]).toBeInTheDocument();
			}
			expect(within(list).queryByText("Refund a payment")).toBeNull();
		},
	);

	it("keeps the chart dimmed until the filtered view has arrived", async () => {
		const filtered = deferred<Answer>();
		theServerAnswers((question) =>
			asksForTheFilteredView(question)
				? filtered.promise
				: fromTheSample(question),
		);
		openTheChart();

		fireEvent.click(await screen.findByLabelText("Use filtered Throughput"));

		expect(await screen.findByRole("progressbar")).toBeInTheDocument();
		expect(screen.getByText("Total: 3 Work Items")).toBeInTheDocument();
		await actAndSettle(() =>
			filtered.resolve(sample.leafUnit.throughputFiltered),
		);
		expect(await screen.findByText("Total: 2 Work Items")).toBeVisible();
		expect(screen.queryByRole("progressbar")).toBeNull();
	});

	it("shows only a spinner until the first answer arrives", async () => {
		const first = deferred<Answer>();
		theServerAnswers(() => first.promise);

		openTheChart();
		await vi.waitFor(() => expect(theQuestionsAsked()).toHaveLength(1));

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(/^Total: /)).toBeNull();
		expect(screen.queryByText("No data available")).toBeNull();

		await actAndSettle(() => first.resolve(sample.leafUnit.throughput));

		expect(await screen.findByText("Total: 3 Work Items")).toBeVisible();
		expect(screen.queryByRole("progressbar")).toBeNull();
	});

	it("says that it could not be loaded, and asks again once the days change", async () => {
		theServerAnswers(() => Promise.reject(new Error("the server is gone")));
		const show = openTheChart();

		expect(await screen.findByText(COULD_NOT_LOAD_MESSAGE)).toBeVisible();
		expect(theQuestionsAsked()).toHaveLength(1);

		theServerAnswers(fromTheSample);
		show({ range: TEN_DAYS_BEFORE });

		expect(await screen.findByText("Total: 3 Work Items")).toBeVisible();
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
	});

	it.each([
		["the days", { range: TEN_DAYS_BEFORE }],
		["the unit", { unit: UPPER_UNIT }],
	])(
		"dims the chart it shows while the answer after a change of %s is on its way",
		async (_changed, next) => {
			theServerAnswers(fromTheSample);
			const show = openTheChart();
			await screen.findByText("Total: 3 Work Items");
			expect(screen.queryByRole("progressbar")).toBeNull();
			const held = deferred<Answer>();
			theServerAnswers(() => held.promise);

			show(next);
			await vi.waitFor(() => expect(theQuestionsAsked()).toHaveLength(2));

			expect(screen.getByRole("progressbar")).toBeInTheDocument();
			expect(theFrameAround(/^Total: 3 /)).toHaveStyle({
				opacity: "0.4",
			});
			await actAndSettle(() =>
				held.resolve(sample.leafUnit.throughputFiltered),
			);
			expect(await screen.findByText(/^Total: 2 /)).toBeVisible();
			expect(theFrameAround(/^Total: 2 /)).not.toHaveStyle({
				opacity: "0.4",
			});
			expect(screen.queryByRole("progressbar")).toBeNull();
		},
	);

	it.each([
		["days", { range: TEN_DAYS_BEFORE }],
		["a unit", { unit: UPPER_UNIT }],
	])(
		"never shows an answer that arrives for %s the reader has left",
		async (_left, next) => {
			const held: ((answer: Answer) => void)[] = [];
			theServerAnswers(() => new Promise((resolve) => held.push(resolve)));
			const show = openTheChart();
			await vi.waitFor(() => expect(held).toHaveLength(1));
			show(next);
			await vi.waitFor(() => expect(held).toHaveLength(2));

			await actAndSettle(() => held[0](sample.leafUnit.throughputFiltered));
			expect(screen.getByRole("progressbar")).toBeInTheDocument();
			await actAndSettle(() => held[1](sample.leafUnit.throughput));

			expect(await screen.findByText(/^Total: 3 /)).toBeVisible();
			expect(screen.queryByText(/^Total: 2 /)).toBeNull();
		},
	);
});

function theQuestionsAsked() {
	return server.mock.calls.filter(
		([config]) => config.url?.endsWith("/graphql") && !asksForLevels(config),
	);
}
