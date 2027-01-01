import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, fireEvent, render, screen, within } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { format } from "date-fns";
import {
	type DocumentNode,
	type FieldNode,
	Kind,
	parse,
	type SelectionNode,
	valueFromASTUntyped,
} from "graphql";
import type { ComponentType, ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { COULD_NOT_LOAD_MESSAGE } from "../../pages/Common/MetricsView/WidgetShell";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../tests/actAndSettle";
import { asksForBlackoutDays } from "../../tests/blackoutDaysAsked";
import { asksForLevels } from "../../tests/levelsAsked";
import { lightTheme } from "../../utils/theme/appThemes";
import sample from "./samples/cycle-times-answers.json";

/**
 * The scatterplot of Cycle Times where there is no Metrics tab around it: it is given which unit and which days, and finds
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

// A browser draws only where there is room, and there is none here, so the plot says its dots and its lines.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	ChartsContainer: ({
		series,
		children,
	}: {
		series: { data: { x: number; y: number }[] }[];
		children: ReactNode;
	}) => (
		<div data-testid="plot">
			{series[0].data.map(({ x, y }) => (
				<i key={`${x}-${y}`} data-dot={`${format(x, "yyyy-MM-dd")}: ${y}`} />
			))}
			<ul>{children}</ul>
		</div>
	),
	ChartsReferenceLine: ({ label, y }: { label: string; y: number }) => (
		<li data-testid="line">{`${label} at ${y}`}</li>
	),
	ScatterPlot: () => null,
	ChartsXAxis: () => null,
	ChartsYAxis: () => null,
	ChartsTooltip: () => null,
	useDrawingArea: () => ({ left: 0, top: 0, width: 100, height: 100 }),
}));

// Every moment from the start of September to the end of October lies at its own time stamp.
vi.mock("@mui/x-charts/hooks", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts/hooks")>()),
	useDrawingArea: () => ({ left: 0, top: 0, width: 100, height: 100 }),
	useXScale: () =>
		Object.assign((moment: number) => moment, {
			domain: () => [Date.UTC(2026, 8, 1), Date.UTC(2026, 10, 1)],
		}),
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
	const chart = entries["./index.ts"].CycleTimeScatterplot;
	expect(
		chart,
		"WHAT: the module offers no scatterplot of Cycle Times that stands alone. WHY: a page or a report has only a unit and a range, not the Metrics tab. HOW: export CycleTimeScatterplot, which takes the two and finds the rest itself.",
	).toBeDefined();
	return chart as ChartOutsideTheTab;
};

const LEAF_UNIT = { level: 1, number: 7 };
const TO_REVIEW = 4;
const TEN_DAYS: Days = { from: "2026-09-21", to: "2026-09-30" };
const TEN_DAYS_BEFORE: Days = { from: "2026-09-11", to: "2026-09-20" };
const TEN_DAYS_EARLIER: Days = { from: "2026-09-01", to: "2026-09-10" };

const answer = sample.leafUnit.flowMetrics;
type Answer = typeof answer;

const onlyWith = (...ids: number[]): Answer => ({
	...answer,
	cycleTimes: {
		...answer.cycleTimes,
		items: answer.cycleTimes.items.filter(({ id }) => ids.includes(id)),
		outliers: { ...answer.cycleTimes.outliers, itemIds: [] },
	},
});
/** Two answers that can be told from the sample and from each other. */
const onlyTheRefund = onlyWith(10073);
const onlyTheReceipt = onlyWith(10076);

const DOTS_OF_THE_SAMPLE = [
	"2026-09-23: 2",
	"2026-09-23: 6",
	"2026-09-24: 3",
	"2026-09-25: 4",
	"2026-09-29: 7",
];

const unit = {
	id: 7,
	name: "Checkout",
	hasForecastFilter: false,
	lastUpdated: "2026-10-02T07:00:00Z",
	serviceLevelExpectationProbability: 85,
	serviceLevelExpectationRange: 5,
	features: [],
	involvedTeams: [],
};
const settings = {
	id: 7,
	name: "Checkout",
	doingStates: ["In Progress", "Review"],
	cycleTimeDefinitions: [
		{
			id: TO_REVIEW,
			name: "To Review",
			startState: "In Progress",
			endState: "Review",
			isValid: true,
		},
	],
};
const blackoutPeriods = [
	{ id: 1, start: "2026-09-26", end: "2026-09-26", description: "Moving day" },
];

type Question = {
	readonly document: DocumentNode;
	readonly variables: Values;
};
type Reply = (question: Question) => Promise<Answer>;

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

const isAQuestion = ({ url }: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql");
const questionIn = (config: InternalAxiosRequestConfig): Question => {
	const { query, variables } = JSON.parse(config.data);
	return { document: parse(query), variables };
};

const theServerAnswers = (
	reply: Reply,
	readBlackoutPeriods: () => Promise<unknown> = async () => blackoutPeriods,
) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForLevels(config)) return { data: { levels: [] } };
			if (asksForBlackoutDays(config))
				return { data: { blackoutPeriods: await readBlackoutPeriods() } };
			if (isAQuestion(config)) {
				const question = questionIn(config);
				const source = { unit: { flowMetrics: await reply(question) } };
				const { document } = question;
				return { data: askedOf(source, topFieldsOf(document), question) };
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

const dots = () =>
	[...screen.getByTestId("plot").querySelectorAll<HTMLElement>("[data-dot]")]
		.map(({ dataset }) => dataset.dot)
		.sort((one, other) => String(one).localeCompare(String(other)));
const theDotsAre = (expected: readonly string[]) =>
	vi.waitFor(() => expect(dots()).toEqual(expected));
const lines = () =>
	screen.getAllByTestId("line").map(({ textContent }) => textContent);
const blackoutDaysDrawn = () => [
	...new Set(
		[...screen.getByTestId("blackout-overlay").querySelectorAll("rect")].map(
			(day) => format(Number(day.getAttribute("x")), "yyyy-MM-dd"),
		),
	),
];
const theFrame = () =>
	screen
		.getByTestId("plot")
		.closest<HTMLElement>("[data-testid^='widget-shell-body-']");

const theQuestionsAsked = () =>
	server.mock.calls
		.filter(
			([config]) =>
				isAQuestion(config) &&
				!asksForBlackoutDays(config) &&
				!asksForLevels(config),
		)
		.map(([config]) => questionIn(config));
const partsAsked = () => [
	...new Set(
		theQuestionsAsked()
			.flatMap(partsOf)
			.map(({ part }) => part),
	),
];
const rangesAsked = () => [
	...new Set(theQuestionsAsked().map(({ variables }) => variables.from)),
];

/** The answers kept for the range that starts on that day, which stay readable after they are forgotten. */
const answersKeptFor = ({ from }: Days) => {
	const kept = queryClient
		.getQueryCache()
		.findAll()
		.filter(({ queryKey }) => JSON.stringify(queryKey).includes(from));
	expect(
		kept,
		"WHAT: no answer is kept for that range. WHY: a late answer can only be told from one that never came. HOW: keep each answer by its unit and range.",
	).not.toHaveLength(0);
	return kept;
};

/** Lets whatever an arrived answer set off reach the screen. */
const theScreenCatchesUp = () =>
	act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

let queryClient: QueryClient;

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("The scatterplot of Cycle Times outside the Metrics tab", () => {
	it("draws the closed items, the percentiles, the Service Level Expectation and the blackout days from a unit and a range alone", async () => {
		theServerAnswers(async () => answer);

		openTheChart();
		await screen.findByTestId("plot");

		await theDotsAre(DOTS_OF_THE_SAMPLE);
		expect(lines()).toEqual([
			"50% at 4",
			"70% at 6",
			"95% at 7",
			"SLE: 85% @ 5 days or less at 5",
		]);
		await vi.waitFor(() => expect(blackoutDaysDrawn()).toEqual(["2026-09-26"]));
		for (const { variables } of theQuestionsAsked()) {
			expect(variables).toMatchObject({ ...LEAF_UNIT, ...TEN_DAYS });
		}
		expect(
			partsAsked().sort((one, other) =>
				String(one).localeCompare(String(other)),
			),
		).toEqual([
			"cycleTimes.items",
			"cycleTimes.outliers",
			"cycleTimes.percentiles",
		]);
	});

	it("sets the item above the limit apart and lists it on demand", async () => {
		theServerAnswers(async () => answer);
		openTheChart();
		await vi.waitFor(() =>
			expect(screen.getByTestId("outlier-chip")).toHaveTextContent("1 outlier"),
		);

		fireEvent.click(screen.getByTestId("outlier-chip"));

		const list = await screen.findByRole("dialog");
		expect(
			within(list).getByText(
				"Work Items with a Cycle Time above the upper natural process limit (14.2 days)",
			),
		).toBeInTheDocument();
		expect(
			within(list).getByText("Pay in another currency"),
		).toBeInTheDocument();
		expect(within(list).queryByText("Pay by card")).toBeNull();
	});

	it("offers the Cycle Times the unit defined and draws the one that is chosen", async () => {
		theServerAnswers(async () => answer);
		openTheChart();
		await screen.findByTestId("plot");

		fireEvent.mouseDown(screen.getByRole("combobox", { name: "Cycle Time" }));
		fireEvent.click(await screen.findByRole("option", { name: "To Review" }));

		await theDotsAre(["2026-09-23: 2", "2026-09-24: 2"]);
	});

	it("shows only a spinner until the first answers arrive", async () => {
		const arrive: (() => void)[] = [];
		theServerAnswers(
			() => new Promise((resolve) => arrive.push(() => resolve(answer))),
		);

		openTheChart();
		await vi.waitFor(() => expect(arrive).not.toHaveLength(0));

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByTestId("plot")).toBeNull();
		expect(screen.queryByText("No data available")).toBeNull();
		theServerAnswers(async () => answer);
		await actAndSettle(() => {
			for (const answered of arrive) answered();
		});
		expect(await screen.findByTestId("plot")).toBeVisible();
		await vi.waitFor(() =>
			expect(screen.queryByRole("progressbar")).toBeNull(),
		);
	});

	it("says that it could not be loaded, and asks again once the days change", async () => {
		theServerAnswers(() => Promise.reject(new Error("the server is gone")));
		const show = openTheChart();

		expect(await screen.findByText(COULD_NOT_LOAD_MESSAGE)).toBeVisible();
		theServerAnswers(async () => answer);
		show(TEN_DAYS_BEFORE);

		await screen.findByTestId("plot");
		await theDotsAre(DOTS_OF_THE_SAMPLE);
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		expect(rangesAsked()).toEqual([TEN_DAYS.from, TEN_DAYS_BEFORE.from]);
	});

	it("still draws the items when the blackout days cannot be read", async () => {
		theServerAnswers(
			async () => answer,
			() => Promise.reject(new Error("the server is gone")),
		);

		openTheChart();
		await screen.findByTestId("plot");
		await theScreenCatchesUp();

		await theDotsAre(DOTS_OF_THE_SAMPLE);
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		expect(screen.queryByTestId("blackout-overlay")).toBeNull();
	});

	it("dims the older chart while a new range is on its way and never shows a late answer", async () => {
		theServerAnswers(async () => answer);
		const show = openTheChart();
		await screen.findByTestId("plot");
		await theDotsAre(DOTS_OF_THE_SAMPLE);
		const held: { from: unknown; answered: (late: Answer) => void }[] = [];
		theServerAnswers(
			({ variables }) =>
				new Promise((answered) =>
					held.push({ from: variables.from, answered }),
				),
		);
		const answersArriveFor = ({ from }: Days, arrived: Answer) =>
			actAndSettle(() => {
				for (const question of held.filter((asked) => asked.from === from))
					question.answered(arrived);
			});
		const isAskedAbout = ({ from }: Days) =>
			vi.waitFor(() =>
				expect(held.filter((asked) => asked.from === from)).not.toHaveLength(0),
			);

		show(TEN_DAYS_BEFORE);
		await isAskedAbout(TEN_DAYS_BEFORE);
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(theFrame()).toHaveStyle({ opacity: "0.4" });
		show(TEN_DAYS_EARLIER);
		await isAskedAbout(TEN_DAYS_EARLIER);
		const late = answersKeptFor(TEN_DAYS_BEFORE);
		await answersArriveFor(TEN_DAYS_BEFORE, onlyTheRefund);
		await vi.waitFor(() =>
			expect(late.map(({ state }) => state.status)).toContain("success"),
		);
		await theScreenCatchesUp();

		expect(dots()).toEqual(expect.arrayContaining(DOTS_OF_THE_SAMPLE));
		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		await answersArriveFor(TEN_DAYS_EARLIER, onlyTheReceipt);

		await theDotsAre(["2026-09-24: 3"]);
		expect(screen.queryByRole("progressbar")).toBeNull();
		expect(theFrame()).not.toHaveStyle({ opacity: "0.4" });
	});
});
