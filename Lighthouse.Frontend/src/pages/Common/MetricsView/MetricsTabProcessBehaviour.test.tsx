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
import { format, subDays } from "date-fns";
import {
	type DocumentNode,
	type FieldNode,
	Kind,
	parse,
	type SelectionNode,
	valueFromASTUntyped,
} from "graphql";
import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import sample from "../../../modules/flow-metrics/samples/cycle-times-answers.json";
import processBehaviourSample from "../../../modules/flow-metrics/samples/process-behaviour-answers.json";
import itemsInProgressSample from "../../../modules/flow-metrics/samples/work-in-progress-answers.json";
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
import { lightTheme } from "../../../utils/theme/appThemes";
import { BaseMetricsView } from "./BaseMetricsView";
import type { CategoryKey } from "./categoryMetadata";
import type { DateWindowPreset } from "./dateWindow";
import { COULD_NOT_LOAD_MESSAGE } from "./WidgetShell";

/**
 * How the Metrics tab asks for the process behaviour charts and the charts over time: over GraphQL, each answer once however many
 * charts need it. Every answer is held until the test gives it.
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

// A browser draws only where there is room, and there is none here, so a chart says its values and offers its points.
vi.mock("@mui/x-charts", async (importOriginal) => {
	const { createContext, useContext } =
		await vi.importActual<typeof import("react")>("react");
	const Points = createContext<readonly number[]>([]);
	return {
		...(await importOriginal<typeof import("@mui/x-charts")>()),
		ChartsContainer: ({
			series,
			children,
		}: {
			series: { data: (number | { y: number })[] }[];
			children: ReactNode;
		}) => {
			const values: number[] = series[0].data.map((point) =>
				typeof point === "number" ? point : point.y,
			);
			return (
				<Points.Provider value={values}>
					<div data-testid="plot">{values.map(String).join(",")}</div>
					{children}
				</Points.Provider>
			);
		},
		MarkPlot: ({
			onItemClick,
		}: {
			onItemClick?: (event: unknown, point: { dataIndex: number }) => void;
		}) => (
			<>
				{useContext(Points).map((_, dataIndex) => (
					<button
						type="button"
						// biome-ignore lint/suspicious/noArrayIndexKey: a point is its place on the chart
						key={dataIndex}
						data-testid="point"
						onClick={(event) => onItemClick?.(event, { dataIndex })}
					>
						{dataIndex}
					</button>
				))}
			</>
		),
		LineChart: ({ series }: { series: { data?: (number | null)[] }[] }) => (
			<p data-testid="series">
				{series.map(({ data }) => data?.join(",")).join("|")}
			</p>
		),
		LinePlot: () => null,
		ChartsXAxis: () => null,
		ChartsYAxis: () => null,
		ChartsTooltip: () => null,
		ChartsReferenceLine: () => null,
		ScatterPlot: () => null,
		// The bars of the neighbouring charts need the real container, which is not there.
		BarPlot: () => null,
		useDrawingArea: () => ({ left: 0, top: 0, width: 100, height: 100 }),
	};
});

vi.mock("@mui/x-charts/hooks", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts/hooks")>()),
	useDrawingArea: () => ({ left: 0, top: 0, width: 100, height: 100 }),
	useXScale: () =>
		Object.assign((moment: number) => moment, {
			domain: () => [Date.UTC(2026, 8, 1), Date.UTC(2026, 10, 1)],
		}),
	useYScale: () =>
		Object.assign((value: number) => value, { domain: () => [0, 100] }),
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
			{(
				[
					"flow-overview",
					"flow-metrics",
					"predictability",
					"portfolio",
				] as const
			).map((key) => (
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

const REST_READS = [
	"getThroughputPbc",
	"getWipPbc",
	"getTotalWorkItemAgePbc",
	"getCycleTimePbc",
	"getArrivalsPbc",
	"getFeatureSizePbc",
	"getPercentilesOverTime",
	"getProcessBehaviorOverTime",
	"getWithinSleOverTime",
	"getTotalWorkItemAge",
	"getArrivals",
];

type Values = Record<string, unknown>;
type Answers = {
	readonly flowMetrics: Values;
	readonly flowMetricsOn: Values;
};

const answersOf = (
	kind: "leafUnit" | "upperUnit",
	changed: Values = {},
): Answers => ({
	flowMetrics: {
		...itemsInProgressSample[kind].flowMetrics,
		...sample[kind].flowMetrics,
		...processBehaviourSample[kind],
		...changed,
	},
	flowMetricsOn: {
		...itemsInProgressSample[kind].flowMetricsOn,
		...sample[kind].flowMetricsOn,
	},
});

type Question = {
	readonly document: DocumentNode;
	readonly variables: Values;
	readonly answer: ReturnType<typeof deferred<unknown>>;
	settled: boolean;
};

const isField = (node: SelectionNode): node is FieldNode =>
	node.kind === Kind.FIELD;

/** The fields a question asks for at one place, with those of its fragments. */
const fieldsAt = (
	nodes: readonly SelectionNode[],
	document: DocumentNode,
): FieldNode[] =>
	nodes.flatMap((node) => {
		if (isField(node)) return [node];
		const fragment =
			node.kind === Kind.INLINE_FRAGMENT
				? node
				: document.definitions.find(
						(definition) =>
							definition.kind === Kind.FRAGMENT_DEFINITION &&
							definition.name.value === node.name.value,
					);
		return fragment && "selectionSet" in fragment && fragment.selectionSet
			? fieldsAt(fragment.selectionSet.selections, document)
			: [];
	});

const argumentsOf = (field: FieldNode, variables: Values): Values =>
	Object.fromEntries(
		(field.arguments ?? []).map(({ name, value }) => [
			name.value,
			valueFromASTUntyped(value, variables),
		]),
	);

const LIMITS_OF: Record<string, string> = {
	THROUGHPUT: "limitsThroughput",
	WORK_IN_PROGRESS: "limitsWorkInProgress",
	CYCLE_TIME: "limitsCycleTime",
	FEATURE_SIZE: "limitsFeatureSize",
};

/** The name under which the answers hold what a field asks for. */
const keyOf = (field: FieldNode, variables: Values) => {
	const { metric, view, horizon } = argumentsOf(field, variables);
	switch (field.name.value) {
		case "processBehaviour":
			return `${metric}${view === "FILTERED" ? "_FILTERED" : ""}`;
		case "percentilesOverTime":
			if (metric !== "CYCLE_TIME") return "percentilesAge";
			return horizon === 30
				? "percentilesCycleTime"
				: `percentilesCycleTime${horizon}`;
		case "processBehaviourOverTime": {
			const limits = LIMITS_OF[String(metric)];
			if (!limits)
				throw new Error(`The samples hold no recorded limits of ${metric}.`);
			return limits;
		}
		default:
			return field.name.value;
	}
};

/** Only what was asked for, under the names it was asked by, as the server answers. */
const askedOf = (
	source: unknown,
	fields: readonly FieldNode[],
	question: Pick<Question, "document" | "variables">,
): unknown => {
	if (Array.isArray(source))
		return source.map((entry) => askedOf(entry, fields, question));
	if (source === null || typeof source !== "object") return source;
	const names = [
		...new Set(fields.map(({ alias, name }) => (alias ?? name).value)),
	];
	return Object.fromEntries(
		names.map((name) => {
			const same = fields.filter(
				(field) => (field.alias ?? field.name).value === name,
			);
			const [first] = same;
			const key = keyOf(first, question.variables);
			// The sample writes items out only where a test reads them; the server always answers a list.
			const value =
				(source as Values)[key] ?? (key === "items" ? [] : undefined);
			const below = same.flatMap(({ selectionSet }) =>
				fieldsAt(selectionSet?.selections ?? [], question.document),
			);
			return [name, askedOf(value, below, question)];
		}),
	);
};

const topFieldsOf = (document: DocumentNode): FieldNode[] =>
	document.definitions.flatMap((definition) =>
		definition.kind === Kind.OPERATION_DEFINITION
			? fieldsAt(definition.selectionSet.selections, document)
			: [],
	);
const below = (field: FieldNode, document: DocumentNode) =>
	fieldsAt(field.selectionSet?.selections ?? [], document);

/**
 * What a question asks for below the metrics of the unit, with its choices, such as `withinSleOverTime:30` or, for a process
 * behaviour chart, `processBehaviour:THROUGHPUT.items`.
 */
const partsOf = ({
	document,
	variables,
}: Pick<Question, "document" | "variables">) =>
	topFieldsOf(document)
		.flatMap((unit) => below(unit, document))
		.flatMap((metrics) => below(metrics, document))
		.flatMap((field) => {
			const { metric, view, horizon } = argumentsOf(field, variables);
			const part = [
				field.name.value,
				metric,
				view === "FILTERED" ? view : undefined,
				horizon,
			]
				.filter(Boolean)
				.join(":");
			return field.name.value === "processBehaviour"
				? below(field, document).map(({ name }) => `${part}.${name.value}`)
				: [part];
		});

let questions: Question[];
let rest: HeldMetricsService;
let queryClient: QueryClient;

const theServerTakesTheQuestion = async (
	config: InternalAxiosRequestConfig,
) => {
	const { query, variables } = JSON.parse(config.data);
	const question: Question = {
		document: parse(query),
		variables,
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

const IN_THE_SAMPLES = [
	"processBehaviour",
	"percentilesOverTime",
	"processBehaviourOverTime",
	"withinSleOverTime",
	...Object.keys(answersOf("leafUnit").flowMetrics),
	...Object.keys(answersOf("leafUnit").flowMetricsOn),
];
/** The other metrics are in no sample, so their charts keep waiting. */
const isInTheSamples = (question: Question) =>
	partsOf(question).every((part) =>
		IN_THE_SAMPLES.includes(part.split(/[:.]/)[0]),
	);

const isAbout = (question: Question, wanted: string) =>
	partsOf(question).some(
		(part) => part === wanted || part.startsWith(`${wanted}.`),
	);

type Reply = {
	/** The questions for this part fail. */
	readonly failing?: string;
	/** Only the questions for this part are answered. */
	readonly about?: string;
	/** Only the questions about the range that starts on this day are answered. */
	readonly from?: string;
	readonly answers?: Answers;
};

/** Answers what is waiting and says how many questions it answered. */
const theServerAnswers = async ({
	failing,
	about,
	from,
	answers = answersOf("leafUnit"),
}: Reply = {}) => {
	const waiting = questions.filter(
		(question) =>
			!question.settled &&
			isInTheSamples(question) &&
			(about === undefined || isAbout(question, about)) &&
			(from === undefined || question.variables.from === from),
	);
	await actAndSettle(() => {
		for (const question of waiting) {
			question.settled = true;
			if (failing !== undefined && isAbout(question, failing)) {
				question.answer.reject(new Error("the server is gone"));
			} else {
				question.answer.resolve({
					data: askedOf(
						{ unit: answers },
						topFieldsOf(question.document),
						question,
					),
				});
			}
		}
	});
	return waiting.length;
};

const leafUnit = () =>
	Object.assign(new Team(), {
		id: 7,
		name: "Checkout",
		serviceLevelExpectationProbability: 85,
		serviceLevelExpectationRange: 5,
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
	const whichUnit = { entity, level };
	render(
		<ThemeProvider theme={lightTheme}>
			<MemoryRouter>
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({ blackoutPeriodService })}
					>
						<BaseMetricsView
							{...whichUnit}
							metricsService={rest.service as IMetricsService<IWorkItem>}
							title="Work Items"
							defaultDateRange={30}
							doingStates={["In Progress", "Review"]}
							hasForecastFilter={true}
						/>
					</ApiServiceContext.Provider>
				</QueryClientProvider>
			</MemoryRouter>
		</ThemeProvider>,
	);
}

const press = (label: string) =>
	fireEvent.click(screen.getByText(label, { selector: "button" }));

const daysAgo = (days: number) =>
	format(subDays(new Date(), days), "yyyy-MM-dd");

const questionsAbout = (part: string) =>
	questions.filter((question) => isAbout(question, part));
const timesAsked = (part: string) => questionsAbout(part).length;
const partsAsked = () => questions.flatMap(partsOf);

const isAsked = (part: string, times = 1) =>
	waitFor(() =>
		expect(
			timesAsked(part),
			`WHAT: ${part} was not asked over GraphQL ${times} time(s). WHY: the tab and every other place read one answer. HOW: read it through the metrics of the unit, once however many charts need it.`,
		).toBeGreaterThanOrEqual(times),
	);

const askedOverRest = () =>
	rest.calls
		.map(({ method }) => method)
		.filter((method) => REST_READS.includes(method));

const frameOf = (widgetKey: string) =>
	screen.getByTestId(`widget-shell-${widgetKey}`);
/** A chart may ask for the rest once it has the first answer, so answers are given until it is ready. */
const isReadyOnce = (widgetKey: string, reply?: Reply) =>
	waitFor(async () => {
		await theServerAnswers(reply);
		expect(frameOf(widgetKey).dataset.widgetStatus, widgetKey).toBe("ready");
	});
const statusOf = (widgetKey: string) => frameOf(widgetKey).dataset.widgetStatus;
const plotOf = (widgetKey: string) =>
	within(frameOf(widgetKey)).getByTestId("plot").textContent;
const seriesOf = (widgetKey: string) =>
	within(frameOf(widgetKey)).getByTestId("series").textContent;

const answersKept = () =>
	queryClient
		.getQueryCache()
		.findAll()
		.filter(({ state }) => state.status === "success").length;

/** Lets whatever an arrived answer set off reach the screen. */
const theScreenCatchesUp = () =>
	act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

beforeEach(() => {
	localStorage.clear();
	questions = [];
	queryClient = new QueryClient();
	server.mockReset();
	server.mockImplementation(theServerTakesTheQuestion);
});

const recordedPercentiles = (value: number) => {
	const days = [
		{
			recordedAt: "2026-09-24",
			p50: value,
			p70: value,
			p85: value,
			p95: value,
		},
	];
	return {
		percentilesCycleTime: days,
		percentilesCycleTime60: days,
		percentilesCycleTime90: days,
	};
};
const recordedLimits = (value: number) => {
	const days = [
		{ recordedAt: "2026-09-24", unpl: value, average: value, lnpl: value },
	];
	return {
		limitsThroughput: days,
		limitsWorkInProgress: days,
		limitsCycleTime: days,
	};
};
const recordedShare = (value: number) => {
	const { withinSleOverTime } = processBehaviourSample.leafUnit;
	return {
		withinSleOverTime: {
			...withinSleOverTime,
			currentSlePercentile: 85,
			currentSleDays: 5,
			days: withinSleOverTime.days.map((day) => ({
				...day,
				sharePercent: value,
			})),
		},
	};
};

const throughputPoints = (value: number) => {
	const { THROUGHPUT } = processBehaviourSample.leafUnit;
	return {
		...THROUGHPUT,
		points: THROUGHPUT.points.map((point) => ({ ...point, yValue: value })),
	};
};

const toggle = (widgetKey: string, name: string) =>
	fireEvent.click(
		within(frameOf(widgetKey)).getByRole("button", { name: name }),
	);
const chooseHorizonOfPercentiles = (days: string) =>
	fireEvent.click(screen.getByTestId(`percentiles-horizon-${days}`));
const chooseMetricOverTime = (metric: string) =>
	fireEvent.click(screen.getByTestId(`pbc-metric-${metric}`));

const METRICS_OF_A_LEAF_UNIT = [
	"THROUGHPUT",
	"ARRIVALS",
	"WORK_IN_PROGRESS",
	"TOTAL_WORK_ITEM_AGE",
	"CYCLE_TIME",
];

describe("Process behaviour charts and charts over time on the Metrics tab", () => {
	it.each([
		[1, "leafUnit", METRICS_OF_A_LEAF_UNIT],
		[3, "upperUnit", [...METRICS_OF_A_LEAF_UNIT, "FEATURE_SIZE"]],
	] as const)(
		"asks a unit on level %i once for each answer its charts need, and nothing over REST",
		async (level, kind, metrics) => {
			const answers = answersOf(kind);
			openTheTab("predictability", level);
			await Promise.all(
				metrics.map((metric) => isAsked(`processBehaviour:${metric}.items`)),
			);
			await isAsked("percentilesOverTime:CYCLE_TIME:30");
			await isAsked("processBehaviourOverTime:THROUGHPUT");
			await isAsked("withinSleOverTime:30");
			await theServerAnswers({ answers });
			press("Open flow-metrics");
			await isAsked("processBehaviour:WORK_IN_PROGRESS");
			await theServerAnswers({ answers });
			await isReadyOnce("loadBalanceMatrix", { answers });
			await isReadyOnce("totalWorkItemAgeOverTime", { answers });
			press("Open predictability");
			await theServerAnswers({ answers });
			await isReadyOnce("wipPbc", { answers });

			for (const metric of metrics) {
				expect(timesAsked(`processBehaviour:${metric}.items`), metric).toBe(1);
				expect(
					timesAsked(`processBehaviour:${metric}`),
					metric,
				).toBeLessThanOrEqual(2);
			}
			expect(
				[
					"percentilesOverTime:CYCLE_TIME:30",
					"processBehaviourOverTime:THROUGHPUT",
					"withinSleOverTime:30",
				].map(timesAsked),
			).toEqual([1, 1, 1]);
			expect(partsAsked().some((part) => part.includes("FEATURE_SIZE"))).toBe(
				level > 1,
			);
			for (const { variables } of questions.filter((question) =>
				partsOf(question).some((part) => part.startsWith("processBehaviour")),
			)) {
				expect(variables).toMatchObject({
					level,
					from: daysAgo(30),
					to: daysAgo(0),
				});
			}
			expect(askedOverRest()).toEqual([]);
		},
	);

	it.each([
		[
			"the Throughput chart of a leaf unit",
			1,
			"leafUnit",
			"throughputPbc",
			2,
			["Pay by card", "Card number is cut off"],
			"Refund a payment",
		],
		[
			"the Feature size chart of a upper unit",
			3,
			"upperUnit",
			"featureSizePbc",
			0,
			["Pay by card"],
			"Card number is cut off",
		],
	] as const)(
		"lists exactly the items of the clicked point of %s",
		async (_chart, level, kind, widgetKey, point, listed, notListed) => {
			const answers = answersOf(kind);
			openTheTab("predictability", level);
			await isAsked("processBehaviour:THROUGHPUT.items");
			await isReadyOnce(widgetKey, { answers });

			fireEvent.click(
				within(frameOf(widgetKey)).getAllByTestId("point")[point],
			);

			const list = await screen.findByRole("dialog");
			for (const name of listed) {
				expect(within(list).getByText(name)).toBeInTheDocument();
			}
			expect(within(list).queryByText(notListed)).toBeNull();
		},
	);

	it("asks the filtered view of the throughput chart alone when it is chosen", async () => {
		const answers = answersOf("leafUnit", {
			THROUGHPUT_FILTERED: throughputPoints(9),
		});
		openTheTab("predictability");
		await isAsked("processBehaviour:THROUGHPUT.items");
		await isReadyOnce("throughputPbc", { answers });
		await isReadyOnce("arrivalsPbc", { answers });

		fireEvent.click(
			within(frameOf("throughputPbc")).getByLabelText(/^Use filtered/),
		);
		await isAsked("processBehaviour:THROUGHPUT:FILTERED.items");
		await isReadyOnce("throughputPbc", { answers });

		await waitFor(() =>
			expect(plotOf("throughputPbc")).toBe("9,9,9,9,9,9,9,9,9,9"),
		);
		expect(plotOf("arrivalsPbc")).not.toContain("9");
		expect(timesAsked("processBehaviour:ARRIVALS:FILTERED")).toBe(0);
		expect(timesAsked("processBehaviour:ARRIVALS.items")).toBe(1);
	});

	it.each([
		[
			"percentiles over time",
			"percentilesOverTime",
			recordedPercentiles,
			[
				"percentilesOverTime:CYCLE_TIME:30",
				"percentilesOverTime:CYCLE_TIME:60",
				"percentilesOverTime:CYCLE_TIME:90",
			],
			() => chooseHorizonOfPercentiles("60"),
			() => chooseHorizonOfPercentiles("90"),
		],
		[
			"limits over time",
			"pbcOverTime",
			recordedLimits,
			[
				"processBehaviourOverTime:THROUGHPUT",
				"processBehaviourOverTime:WORK_IN_PROGRESS",
				"processBehaviourOverTime:CYCLE_TIME",
			],
			() => chooseMetricOverTime("wip"),
			() => chooseMetricOverTime("cycletime"),
		],
		[
			"the share within the SLE over time",
			"withinSleOverTime",
			recordedShare,
			["withinSleOverTime:30", "withinSleOverTime:60", "withinSleOverTime:90"],
			() => toggle("withinSleOverTime", "60 days"),
			() => toggle("withinSleOverTime", "90 days"),
		],
	] as const)(
		"never shows an earlier choice of %s as ready while the chosen one is on its way",
		async (_chart, widgetKey, recorded, parts, chooseSecond, chooseThird) => {
			const [first, second, third] = parts;
			openTheTab("predictability");
			await isAsked(first);
			await isReadyOnce(widgetKey, {
				answers: answersOf("leafUnit", recorded(41)),
			});
			expect(seriesOf(widgetKey)).toContain("41");

			chooseSecond();
			await isAsked(second);
			expect(statusOf(widgetKey)).toBe("loading");
			chooseThird();
			await isAsked(third);
			const keptBefore = answersKept();
			const late = await theServerAnswers({
				about: second,
				answers: answersOf("leafUnit", recorded(52)),
			});
			await waitFor(() => expect(answersKept()).toBe(keptBefore + late));
			await theScreenCatchesUp();

			expect(statusOf(widgetKey)).toBe("loading");
			expect(
				within(frameOf(widgetKey)).queryByText(/52/, {
					selector: "[data-testid='series']",
				}),
			).toBeNull();
			await theServerAnswers({
				about: third,
				answers: answersOf("leafUnit", recorded(63)),
			});
			await waitFor(() => expect(seriesOf(widgetKey)).toContain("63"));
			expect(statusOf(widgetKey)).toBe("ready");
		},
	);

	it("never shows an answer of an earlier range under the current one", async () => {
		const answering = (value: number) =>
			answersOf("leafUnit", {
				...recordedPercentiles(value),
				THROUGHPUT: throughputPoints(value),
			});
		openTheTab("predictability");
		await isAsked("processBehaviour:THROUGHPUT.items");
		await isReadyOnce("throughputPbc", { answers: answering(41) });
		await isReadyOnce("percentilesOverTime", { answers: answering(41) });

		press("Last 90 days");
		await isAsked("processBehaviour:THROUGHPUT.items", 2);
		await isAsked("percentilesOverTime:CYCLE_TIME:30", 2);
		expect(statusOf("throughputPbc")).toBe("loading");
		expect(statusOf("percentilesOverTime")).toBe("loading");
		press("Last 14 days");
		await isAsked("processBehaviour:THROUGHPUT.items", 3);
		await isAsked("percentilesOverTime:CYCLE_TIME:30", 3);
		const keptBefore = answersKept();
		const late = await theServerAnswers({
			from: daysAgo(90),
			answers: answering(52),
		});
		await waitFor(() => expect(answersKept()).toBe(keptBefore + late));
		await theScreenCatchesUp();

		expect(statusOf("throughputPbc")).toBe("loading");
		expect(statusOf("percentilesOverTime")).toBe("loading");
		expect(plotOf("throughputPbc")).not.toContain("52");
		expect(seriesOf("percentilesOverTime")).not.toContain("52");
		await isReadyOnce("throughputPbc", {
			from: daysAgo(14),
			answers: answering(63),
		});
		await isReadyOnce("percentilesOverTime", {
			from: daysAgo(14),
			answers: answering(63),
		});
		expect(plotOf("throughputPbc")).toContain("63");
		expect(seriesOf("percentilesOverTime")).toContain("63");
	});

	it.each([
		[
			"the Throughput chart",
			"the Arrivals chart",
			"predictability",
			1,
			"processBehaviour:THROUGHPUT",
			"throughputPbc",
			"arrivalsPbc",
		],
		[
			"the Arrivals chart",
			"the Throughput chart",
			"predictability",
			1,
			"processBehaviour:ARRIVALS",
			"arrivalsPbc",
			"throughputPbc",
		],
		[
			"the WIP chart",
			"the Total Work Item Age chart",
			"predictability",
			1,
			"processBehaviour:WORK_IN_PROGRESS",
			"wipPbc",
			"totalWorkItemAgePbc",
		],
		[
			"the Total Work Item Age chart",
			"the WIP chart",
			"predictability",
			1,
			"processBehaviour:TOTAL_WORK_ITEM_AGE",
			"totalWorkItemAgePbc",
			"wipPbc",
		],
		[
			"the Cycle Time chart",
			"the WIP chart",
			"predictability",
			1,
			"processBehaviour:CYCLE_TIME",
			"cycleTimePbc",
			"wipPbc",
		],
		[
			"the Feature size chart",
			"the Cycle Time chart",
			"predictability",
			3,
			"processBehaviour:FEATURE_SIZE",
			"featureSizePbc",
			"cycleTimePbc",
		],
		[
			"percentiles over time",
			"the share within the SLE over time",
			"predictability",
			1,
			"percentilesOverTime:CYCLE_TIME:30",
			"percentilesOverTime",
			"withinSleOverTime",
		],
		[
			"limits over time",
			"percentiles over time",
			"predictability",
			1,
			"processBehaviourOverTime:THROUGHPUT",
			"pbcOverTime",
			"percentilesOverTime",
		],
		[
			"the share within the SLE over time",
			"limits over time",
			"predictability",
			1,
			"withinSleOverTime:30",
			"withinSleOverTime",
			"pbcOverTime",
		],
		[
			"load balance",
			"the Cycle Time scatterplot",
			"flow-metrics",
			1,
			"processBehaviour:WORK_IN_PROGRESS",
			"loadBalanceMatrix",
			"cycleScatter",
		],
		[
			"load balance",
			"the Cycle Time scatterplot",
			"flow-metrics",
			1,
			"processBehaviour:TOTAL_WORK_ITEM_AGE",
			"loadBalanceMatrix",
			"cycleScatter",
		],
	] as const)(
		"says that %s could not be loaded while %s still shows",
		async (_failed, _shown, category, level, failing, failed, shown) => {
			const answers = answersOf(level === 1 ? "leafUnit" : "upperUnit");
			openTheTab(category, level);
			await isAsked(failing);
			await theServerAnswers({ failing, answers });

			expect(
				await within(frameOf(failed)).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			await isReadyOnce(shown, { failing, answers });
		},
	);
});
