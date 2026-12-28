import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { differenceInCalendarDays } from "date-fns";
import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import sample from "../../../modules/flow-metrics/samples/throughput-and-arrivals-answers.json";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	createHeldMetricsService,
	deferred,
	type HeldMetricsService,
} from "../../../tests/HeldMetricsService";
import {
	createMockApiServiceContext,
	createMockBlackoutPeriodService,
} from "../../../tests/MockApiServiceProvider";
import { BaseMetricsView } from "./BaseMetricsView";
import type { CategoryKey } from "./categoryMetadata";
import type { DateWindowPreset } from "./dateWindow";
import { COULD_NOT_LOAD_MESSAGE } from "./WidgetShell";

/**
 * How the Metrics tab asks for throughput and arrivals: over GraphQL, each answer once however many charts need it.
 * Every answer is held until the test gives it. The other metrics are never answered, so their charts keep waiting.
 */
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

vi.mock("./DashboardHeader", () => ({
	default: ({
		presets,
		onSelectPreset,
		onSelectCategory,
	}: {
		presets?: readonly DateWindowPreset[];
		onSelectPreset?: (days: number) => void;
		onSelectCategory: (key: CategoryKey) => void;
	}) => (
		<div>
			{presets?.map(({ days, label }) => (
				<button type="button" key={days} onClick={() => onSelectPreset?.(days)}>
					{label}
				</button>
			))}
			{(["flow-overview", "flow-metrics", "portfolio"] as const).map((key) => (
				<button type="button" key={key} onClick={() => onSelectCategory(key)}>
					{`Open ${key}`}
				</button>
			))}
		</div>
	),
}));

vi.mock("./Dashboard", () => ({
	default: ({ items }: { items: { id: string; node: ReactNode }[] }) =>
		items.map((item) => <div key={item.id}>{item.node}</div>),
}));

const METRIC =
	/(?:(\w+)\s*:\s*)?\b(throughputComparison|throughput|arrivalsComparison|arrivals)\b/g;

const REST_READS = [
	"getThroughput",
	"getThroughputInfo",
	"getArrivals",
	"getArrivalsInfo",
];

type Metric =
	"throughput" | "arrivals" | `${"throughput" | "arrivals"}Comparison`;
type Question = {
	/** What the question is called, which tells the questions of one chart from those of another. */
	readonly operation: string;
	readonly metrics: { readonly name: Metric; readonly answeredAs: string }[];
	readonly filtered: boolean;
	readonly level: unknown;
	readonly number: unknown;
	/** How many days lie between the first and the last day asked about. */
	readonly days: number;
	readonly answer: ReturnType<typeof deferred<unknown>>;
	settled: boolean;
};

let questions: Question[];
let rest: HeldMetricsService;

const daysBetween = (from: string, to: string) =>
	differenceInCalendarDays(new Date(to), new Date(from));

const theServerTakesTheQuestion = async (
	config: InternalAxiosRequestConfig,
) => {
	const { query, variables } = JSON.parse(config.data);
	const fields = String(query).replace(/^\s*query\s+\w+/, "");
	const question: Question = {
		operation: /query\s+(\w+)/.exec(String(query))?.[1] ?? "",
		metrics: [...fields.matchAll(METRIC)].map(([, alias, name]) => ({
			name: name as Metric,
			answeredAs: alias ?? name,
		})),
		filtered:
			/\bFILTERED\b/.test(fields) ||
			Object.values(variables).includes("FILTERED"),
		level: variables.level,
		number: variables.number,
		days: daysBetween(variables.from, variables.to),
		answer: deferred<unknown>(),
		settled: false,
	};
	questions.push(question);
	return {
		data: await question.answer.promise,
		status: 200,
		statusText: "",
		headers: {},
		config,
	};
};

const waiting = (metric?: Metric, days?: number) =>
	questions.filter(
		(question) =>
			!question.settled &&
			(metric === undefined ||
				question.metrics.some(({ name }) => name === metric)) &&
			(days === undefined || question.days === days),
	);

/** The sample, with the length of the range as its total, so that a chart shows which range it answers. */
const answerTo = ({ metrics, days, level, filtered }: Question) => {
	const samples = level === 1 ? sample.leafUnit : sample.upperUnit;
	return {
		data: {
			unit: {
				flowMetrics: Object.fromEntries(
					metrics.map(({ name, answeredAs }) => [
						answeredAs,
						filtered
							? samples.throughputFiltered
							: { ...samples[name], total: days },
					]),
				),
			},
		},
	};
};

const theServerAnswers = (metric?: Metric, days?: number) =>
	actAndSettle(() => {
		for (const question of waiting(metric, days)) {
			question.settled = true;
			question.answer.resolve(answerTo(question));
		}
	});

const theServerFails = (metric: Metric) =>
	actAndSettle(() => {
		for (const question of waiting(metric)) {
			question.settled = true;
			question.answer.reject(new Error("the server is gone"));
		}
	});

const leafUnit = () =>
	Object.assign(new Team(), {
		id: 7,
		name: "Checkout",
		hasForecastFilter: true,
	});
const upperUnit = () =>
	Object.assign(new Portfolio(), { id: 12, name: "Payments" });

function openTheTab(category: CategoryKey, level = 1) {
	const entity = level === 1 ? leafUnit() : upperUnit();
	const kind = level === 1 ? "team" : "portfolio";
	localStorage.setItem(
		`lighthouse:metrics:${kind}:${entity.id}:category`,
		category,
	);
	rest = createHeldMetricsService(kind);
	const blackoutPeriodService = createMockBlackoutPeriodService();
	blackoutPeriodService.getAll = vi.fn().mockResolvedValue([]);
	// Handed over together, because the tab does not name the level among its properties until it asks by level.
	const whichUnit = { entity, level };
	render(
		<MemoryRouter>
			<QueryClientProvider client={new QueryClient()}>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({ blackoutPeriodService })}
				>
					<BaseMetricsView
						{...whichUnit}
						metricsService={rest.service as IMetricsService<IWorkItem>}
						title="Work Items"
						defaultDateRange={30}
						doingStates={["In Progress"]}
						hasForecastFilter={level === 1}
					/>
				</ApiServiceContext.Provider>
			</QueryClientProvider>
		</MemoryRouter>,
	);
}

const press = (label: string) =>
	fireEvent.click(screen.getByText(label, { selector: "button" }));

const everyMetricAsked = () =>
	questions.flatMap(({ metrics }) => metrics.map(({ name }) => name)).sort();

const askedOverRest = () =>
	rest.calls
		.map(({ method }) => method)
		.filter((method) => REST_READS.includes(method));

const frameOf = (widgetKey: string) =>
	screen.getByTestId(`widget-shell-${widgetKey}`);
const statusOf = (widgetKey: string) => frameOf(widgetKey).dataset.widgetStatus;
const throughputReads = (total: number) =>
	within(frameOf("throughput")).getByText(`Total: ${total} Work Items`);

const throughputIsAsked = (days: number) =>
	waitFor(() =>
		expect(
			waiting("throughput", days),
			`WHAT: throughput of the last ${days} days was not asked over GraphQL. WHY: the tab and every other place read one answer. HOW: read it through the metrics of the unit.`,
		).toHaveLength(1),
	);

async function openTheChartsWithTheirAnswers() {
	openTheTab("flow-metrics");
	await throughputIsAsked(30);
	await theServerAnswers();
	await waitFor(() => expect(statusOf("throughput")).toBe("ready"));
	throughputReads(30);
}

beforeEach(() => {
	localStorage.clear();
	questions = [];
	server.mockReset();
	server.mockImplementation(theServerTakesTheQuestion);
});

describe("Throughput and arrivals on the Metrics tab", () => {
	it.each([
		["a leaf unit", 1, 7],
		["an upper unit", 3, 12],
	])(
		"asks each answer of %s once, however many charts need it and however often a category is opened",
		async (_unit, level, number) => {
			openTheTab("flow-overview", level);
			await throughputIsAsked(30);
			await theServerAnswers();
			press("Open flow-metrics");
			await waitFor(() => expect(statusOf("arrivals")).toBe("ready"));
			press("Open flow-overview");
			press("Open flow-metrics");
			await theServerAnswers();

			expect(everyMetricAsked()).toEqual([
				"arrivals",
				"arrivalsComparison",
				"throughput",
				"throughputComparison",
			]);
			expect(questions.map((asked) => [asked.level, asked.number])).toEqual(
				questions.map(() => [level, number]),
			);
			expect(askedOverRest()).toEqual([]);
		},
	);

	it("shows the filtered answer once the reader chooses the filtered view", async () => {
		await openTheChartsWithTheirAnswers();

		fireEvent.click(
			within(frameOf("throughput")).getByLabelText("Use filtered Throughput"),
		);
		await waitFor(() => expect(waiting("throughput", 30)).toHaveLength(1));
		await theServerAnswers();

		await waitFor(() => throughputReads(2));
		expect(statusOf("throughput")).toBe("ready");
		expect(askedOverRest()).toEqual([]);
	});

	it("only the charts that need a failed answer say so, and coming back to them does not ask again", async () => {
		openTheTab("flow-metrics");
		await throughputIsAsked(30);
		await theServerFails("arrivals");
		await theServerAnswers();
		const ofTheseCharts = questions.map(({ operation }) => operation);

		press("Open portfolio");
		press("Open flow-metrics");
		await theServerAnswers();

		expect(
			await within(frameOf("arrivals")).findByText(COULD_NOT_LOAD_MESSAGE),
		).toBeVisible();
		expect(statusOf("throughput")).toBe("ready");
		throughputReads(30);
		// The other category has charts of its own, which ask their own questions.
		expect(
			questions
				.map(({ operation }) => operation)
				.filter((operation) => ofTheseCharts.includes(operation)),
		).toEqual(ofTheseCharts);
	});

	it("keeps the older chart dimmed while the new range is on its way and never shows a late answer", async () => {
		await openTheChartsWithTheirAnswers();

		press("Last 90 days");
		await throughputIsAsked(90);
		expect(statusOf("throughput")).toBe("loading");
		throughputReads(30);
		press("Last 7 days");
		await throughputIsAsked(7);
		await theServerAnswers("throughput", 7);
		await waitFor(() => expect(statusOf("throughput")).toBe("ready"));
		await theServerAnswers("throughput", 90);

		expect(statusOf("throughput")).toBe("ready");
		throughputReads(7);
	});

	it("shows the older chart dimmed, not a lone spinner, in a category opened again after the range changed", async () => {
		await openTheChartsWithTheirAnswers();
		press("Open portfolio");
		press("Last 90 days");

		press("Open flow-metrics");
		await throughputIsAsked(90);

		expect(statusOf("throughput")).toBe("loading");
		expect(
			within(frameOf("throughput")).getByTestId("widget-shell-body-throughput"),
		).toHaveStyle({ opacity: "0.4" });
		throughputReads(30);
		expect(
			within(frameOf("throughput")).getByRole("progressbar"),
		).toBeInTheDocument();

		await theServerAnswers();
		await waitFor(() => throughputReads(90));
		expect(statusOf("throughput")).toBe("ready");
	});
});
