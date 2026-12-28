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
import { Children, isValidElement, type ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import sample from "../../../modules/flow-metrics/samples/cycle-times-answers.json";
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
 * How the Metrics tab asks for Cycle Times and ages: over GraphQL, each answer once however many charts need it, and for a Cycle
 * Time of the unit's own only what depends on it. Every answer is held until the test gives it.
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

// A browser draws only where there is room, and there is none here, so the plot says how many days its dots stand for and its lines.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	ChartsContainer: ({
		series,
		children,
	}: {
		series: { data: { y: number }[] }[];
		children: ReactNode;
	}) => (
		<>
			<div data-testid="plot">
				{series[0].data
					.map(({ y }) => y)
					.sort((one, other) => one - other)
					.join(",")}
			</div>
			{Children.toArray(children)
				.filter((child) =>
					isValidElement<{ label?: string; y?: number }>(child),
				)
				.filter(({ props }) => props.label && props.y !== undefined)
				.map(({ key, props }) => (
					<p key={key} data-testid="line">{`${props.label} at ${props.y}`}</p>
				))}
		</>
	),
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
	"getCycleTimeData",
	"getCycleTimePercentiles",
	"getCycleTimePercentilesInfo",
	"getCycleTimeOutliers",
	"getWithinSleInfo",
	"getAgeInStatePercentiles",
	"getWorkItemAgePercentiles",
];

const TO_REVIEW = 4;

const answersOf = (kind: "leafUnit" | "upperUnit") => ({
	// The aging chart weighs the items against their SLE risk, which only a leaf unit has.
	sleRisk: kind === "leafUnit" ? [] : null,
	flowMetrics: {
		...itemsInProgressSample[kind].flowMetrics,
		...sample[kind].flowMetrics,
	},
	flowMetricsOn: {
		...itemsInProgressSample[kind].flowMetricsOn,
		...sample[kind].flowMetricsOn,
	},
});
type Answers = {
	readonly flowMetrics: Values;
	readonly flowMetricsOn: Values;
};

const onlyWith = (id: number): Answers => {
	const answers = answersOf("leafUnit");
	const { cycleTimes } = sample.leafUnit.flowMetrics;
	return {
		...answers,
		flowMetrics: {
			...answers.flowMetrics,
			cycleTimes: {
				...cycleTimes,
				items: cycleTimes.items.filter((item) => item.id === id),
				outliers: { ...cycleTimes.outliers, itemIds: [] },
			},
		},
	};
};
/** Two answers that can be told from the sample and from each other. */
const onlyTheRefund = onlyWith(10073);
const onlyTheReceipt = onlyWith(10076);

const DOTS_OF_THE_SAMPLE = "2,3,4,6,7";

type Question = {
	readonly document: DocumentNode;
	readonly variables: Values;
	readonly answer: ReturnType<typeof deferred<unknown>>;
	settled: boolean;
};

type Values = Record<string, unknown>;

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

const definitionAskedFor = (field: FieldNode, variables: Values): unknown => {
	const argument = field.arguments?.find(
		({ name }) => name.value === "definitionId",
	);
	return argument
		? (valueFromASTUntyped(argument.value, variables) ?? null)
		: null;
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
			const isNamed =
				first.name.value === "cycleTimes" &&
				definitionAskedFor(first, question.variables) === TO_REVIEW;
			const value = (source as Values)[
				isNamed ? "cycleTimesToReview" : first.name.value
			];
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

/** What a question asks for below the metrics of the unit, such as `cycleTimes.items`, each with the Cycle Time it is about. */
const partsOf = ({
	document,
	variables,
}: Pick<Question, "document" | "variables">) =>
	topFieldsOf(document)
		.flatMap((unit) => below(unit, document))
		.flatMap((metrics) => below(metrics, document))
		.flatMap((metric) =>
			metric.name.value === "cycleTimes"
				? below(metric, document).map((part) => ({
						part: `cycleTimes.${part.name.value}`,
						definitionId: definitionAskedFor(metric, variables),
					}))
				: [{ part: metric.name.value, definitionId: null }],
		);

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

const asksOnlyForTheSleRisk = ({ document }: Question) =>
	topFieldsOf(document)
		.flatMap((unit) => below(unit, document))
		.every(({ name }) => name.value === "sleRisk");

/** The other metrics are in neither sample, so their charts keep waiting. */
const isInTheSamples = (question: Question) =>
	asksOnlyForTheSleRisk(question) ||
	partsOf(question).every(({ part }) => {
		const [metric] = part.split(".");
		const { flowMetrics, flowMetricsOn } = answersOf("leafUnit");
		return metric in flowMetrics || metric in flowMetricsOn;
	});

type Reply = {
	/** The questions for this part fail. */
	readonly failing?: string;
	/** Only the questions about the range that starts on this day are answered. */
	readonly from?: string;
	readonly answers?: Answers;
};

/** Answers what is waiting and says how many questions it answered. */
const theServerAnswers = async ({
	failing,
	from,
	answers = answersOf("leafUnit"),
}: Reply = {}) => {
	const waiting = questions.filter(
		(question) =>
			!question.settled &&
			isInTheSamples(question) &&
			(from === undefined || question.variables.from === from),
	);
	await actAndSettle(() => {
		for (const question of waiting) {
			question.settled = true;
			if (partsOf(question).some(({ part }) => part === failing)) {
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
							cycleTimeDefinitions={[
								{
									id: TO_REVIEW,
									name: "To Review",
									startState: "In Progress",
									endState: "Review",
									isValid: true,
								},
							]}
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

/** Everything asked so far, one entry per part and question. */
const asked = () =>
	questions.flatMap((question) =>
		partsOf(question).map((part) => ({ ...part, ...question.variables })),
	);
const timesAsked = (part: string, definitionId: number | null = null) =>
	asked().filter(
		(entry) => entry.part === part && entry.definitionId === definitionId,
	).length;
const daysAskedAbout = (part: string) =>
	asked()
		.filter((entry) => entry.part === part)
		.map((entry) => (entry as Values).day)
		.sort((one, other) => String(one).localeCompare(String(other)));

const isAsked = (part: string, definitionId: number | null = null, times = 1) =>
	waitFor(() =>
		expect(
			timesAsked(part, definitionId),
			`WHAT: ${part} was not asked over GraphQL ${times} time(s). WHY: the tab and every other place read one answer. HOW: read it through the metrics of the unit, once however many charts need it.`,
		).toBe(times),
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
const dots = () =>
	within(frameOf("cycleScatter")).getByTestId("plot").textContent;

const chooseTheWayToReview = async (selector: string) => {
	fireEvent.mouseDown(screen.getByRole("combobox", { name: selector }));
	fireEvent.click(await screen.findByRole("option", { name: "To Review" }));
};

const answersKeptFrom = (from: string) =>
	queryClient
		.getQueryCache()
		.findAll()
		.filter(
			({ queryKey, state }) =>
				JSON.stringify(queryKey).includes(from) && state.status === "success",
		).length;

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

describe("Cycle Times and ages on the Metrics tab", () => {
	it("asks each answer once for all charts that need it, and nothing over REST", async () => {
		openTheTab("flow-overview");
		await isAsked("cycleTimes.items");
		await theServerAnswers();
		press("Open flow-metrics");
		await isAsked("ageInStatePercentiles");
		await isAsked("cycleTimes.outliers");
		await theServerAnswers();
		press("Open predictability");
		await theServerAnswers();
		press("Open portfolio");
		await theServerAnswers();
		press("Open flow-overview");
		await theServerAnswers();

		expect(
			[
				"cycleTimes.items",
				"cycleTimes.percentiles",
				"cycleTimes.comparison",
				"cycleTimes.outliers",
				"withinSle",
				"ageInStatePercentiles",
			].map((part) => timesAsked(part)),
		).toEqual([1, 1, 1, 1, 1, 1]);
		expect(daysAskedAbout("workItemAgePercentiles")).toEqual([
			daysAgo(31),
			daysAgo(0),
		]);
		for (const entry of asked().filter(({ part }) =>
			/cycleTimes|withinSle|ageInState/.test(part),
		)) {
			expect(entry).toMatchObject({
				level: 1,
				number: 7,
				from: daysAgo(30),
				to: daysAgo(0),
				definitionId: null,
			});
		}
		expect(askedOverRest()).toEqual([]);
	});

	it("asks only what depends on a Cycle Time of the unit's own when it is chosen, once for the tile and the chart", async () => {
		openTheTab("flow-overview");
		await isAsked("cycleTimes.percentiles");
		await theServerAnswers();
		await isReadyOnce("percentiles");
		const askedBefore = asked().length;

		await chooseTheWayToReview("Cycle time scope");
		await isAsked("cycleTimes.percentiles", TO_REVIEW);
		await theServerAnswers();

		await waitFor(() =>
			expect(
				within(frameOf("percentiles")).getAllByText("2 days"),
			).toHaveLength(4),
		);
		expect(
			asked()
				.slice(askedBefore)
				.map(({ definitionId }) => definitionId),
		).not.toContain(null);
		press("Open flow-metrics");
		await isAsked("cycleTimes.outliers");
		await theServerAnswers();
		await waitFor(() => expect(dots()).toBe(DOTS_OF_THE_SAMPLE));

		await chooseTheWayToReview("Cycle Time");
		await isAsked("cycleTimes.outliers", TO_REVIEW);
		await theServerAnswers();

		await waitFor(() => expect(dots()).toBe("2,2"));
		expect(
			["items", "percentiles", "comparison", "outliers"].map((part) =>
				timesAsked(`cycleTimes.${part}`, TO_REVIEW),
			),
		).toEqual([1, 1, 1, 1]);
		expect(timesAsked("withinSle")).toBe(1);
		expect(timesAsked("ageInStatePercentiles")).toBe(1);
		expect(askedOverRest()).toEqual([]);
	});

	it("draws the Cycle Time percentiles, the pace per state and, once chosen, the age percentiles in the aging chart", async () => {
		openTheTab("flow-metrics");
		await isAsked("ageInStatePercentiles");
		await isAsked("workItemAgePercentiles", null, 2);
		rest.answer({ method: "getSleRisk" });
		await isReadyOnce("aging");
		const aging = within(frameOf("aging"));
		const lines = () =>
			aging.getAllByTestId("line").map(({ textContent }) => textContent);
		expect(lines()).toEqual(["50% at 4", "70% at 6", "95% at 7"]);
		expect(
			aging.getByRole("button", { name: "Pace percentiles" }),
		).toBeVisible();

		fireEvent.click(aging.getByRole("button", { name: "Work Item Age" }));

		expect(lines()).toEqual(["50% at 1", "95% at 3"]);
	});

	it("dims the older dots while a new range is on its way, never shows a late answer, and does not ask about the last day again", async () => {
		openTheTab("flow-metrics");
		await isAsked("cycleTimes.items");
		await theServerAnswers();
		await isReadyOnce("cycleScatter");

		press("Last 90 days");
		await isAsked("cycleTimes.items", null, 2);
		expect(frameOf("cycleScatter").dataset.widgetStatus).toBe("loading");
		expect(screen.getByTestId("widget-shell-body-cycleScatter")).toHaveStyle({
			opacity: "0.4",
		});
		press("Last 14 days");
		await isAsked("cycleTimes.items", null, 3);
		const late = await theServerAnswers({
			from: daysAgo(90),
			answers: onlyTheRefund,
		});
		await waitFor(() => expect(answersKeptFrom(daysAgo(90))).toBe(late));
		await theScreenCatchesUp();

		expect(dots()).toContain(DOTS_OF_THE_SAMPLE);
		expect(frameOf("cycleScatter").dataset.widgetStatus).toBe("loading");
		await theServerAnswers({ from: daysAgo(14), answers: onlyTheReceipt });

		await waitFor(() => expect(dots()).toBe("3"));
		await isReadyOnce("cycleScatter", {
			from: daysAgo(14),
			answers: onlyTheReceipt,
		});
		expect(
			daysAskedAbout("workItemAgePercentiles").filter(
				(day) => day === daysAgo(0),
			),
		).toHaveLength(1);
	});

	it.each([
		["flow-overview", "withinSle", 1, "withinSle", "percentiles"],
		["flow-overview", "cycleTimes.percentiles", 1, "percentiles", "withinSle"],
		[
			"flow-overview",
			"workItemAgePercentiles",
			2,
			"workItemAgePercentiles",
			"percentiles",
		],
		["flow-metrics", "ageInStatePercentiles", 1, "aging", "cycleScatter"],
	] as const)(
		"on %s only the chart that needs a failed answer to %s says so",
		async (category, failing, times, failed, shown) => {
			openTheTab(category);
			await isAsked(failing, null, times);
			await isAsked("cycleTimes.items");
			await theServerAnswers({ failing });

			expect(
				await within(frameOf(failed)).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			await isReadyOnce(shown, { failing });
		},
	);

	it.each([
		[1, "50 % (3 / 6)"],
		[
			3,
			"No SLE set — define one in settings to see how many Work Items finish within it",
		],
	])(
		"shows a unit on level %i its own percentiles, ages and share within the SLE",
		async (level, share) => {
			openTheTab("flow-overview", level);
			await isAsked("withinSle");
			await isAsked("cycleTimes.percentiles");
			const answers = answersOf(level === 1 ? "leafUnit" : "upperUnit");
			await theServerAnswers({ answers });

			expect(
				await within(frameOf("withinSle")).findByText(share),
			).toBeVisible();
			await isReadyOnce("percentiles", { answers });
			const daysOn = (widgetKey: string) =>
				within(frameOf(widgetKey))
					.getAllByText(/^\d+ days?$/)
					.map(({ textContent }) => textContent);
			expect(daysOn("percentiles")).toEqual([
				"7 days",
				"7 days",
				"6 days",
				"4 days",
			]);
			await waitFor(() =>
				expect(daysOn("workItemAgePercentiles")).toEqual([
					"3 days",
					"3 days",
					"3 days",
					"1 day",
				]),
			);
			expect(new Set(asked().map((entry) => (entry as Values).level))).toEqual(
				new Set([level]),
			);
		},
	);
});
