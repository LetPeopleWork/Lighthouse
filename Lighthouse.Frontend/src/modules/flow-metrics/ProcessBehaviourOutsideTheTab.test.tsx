import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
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
import { turnColumn } from "../../tests/WorkItemsDialogTestKit";
import { lightTheme } from "../../utils/theme/appThemes";
import sample from "./samples/process-behaviour-answers.json";

/**
 * A process behaviour chart where there is no Metrics tab around it: it is given which unit, which days and which metric, and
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

// A browser draws only where there is room, and there is none here, so the chart says its values, its lines and its points.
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
			series: { data: number[] }[];
			children: ReactNode;
		}) => (
			<Points.Provider value={series[0].data}>
				<div data-testid="plot">{series[0].data.join(",")}</div>
				{children}
			</Points.Provider>
		),
		MarkPlot: ({
			onItemClick,
		}: {
			onItemClick: (event: unknown, point: { dataIndex: number }) => void;
		}) => (
			<>
				{useContext(Points).map((value, dataIndex) => (
					<button
						type="button"
						// biome-ignore lint/suspicious/noArrayIndexKey: a point is its place on the chart
						key={dataIndex}
						data-testid="point"
						onClick={(event) => onItemClick(event, { dataIndex })}
					>
						{value}
					</button>
				))}
			</>
		),
		ChartsReferenceLine: ({ label }: { label: string }) => (
			<p data-testid="line">{label}</p>
		),
		LinePlot: () => null,
		ChartsXAxis: () => null,
		ChartsYAxis: () => null,
		ChartsTooltip: () => null,
	};
});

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
	readonly metric: string;
}>;

// Looked up rather than imported, so that a chart that is not there yet fails a check instead of the whole file.
const entries = import.meta.glob<Record<string, unknown>>("./index.ts", {
	eager: true,
});
const theChart = (): ChartOutsideTheTab => {
	const chart = entries["./index.ts"].ProcessBehaviourChart;
	expect(
		chart,
		"WHAT: the module offers no process behaviour chart that stands alone. WHY: a page or a report has only a unit, a range and a metric, not the Metrics tab. HOW: export ProcessBehaviourChart, which takes the three and finds the rest itself.",
	).toBeDefined();
	return chart as ChartOutsideTheTab;
};

const LEAF_UNIT = { level: 1, number: 7 };
const UPPER_UNIT = { level: 3, number: 12 };
const TEN_DAYS: Days = { from: "2026-09-21", to: "2026-09-30" };
const TEN_DAYS_BEFORE: Days = { from: "2026-09-11", to: "2026-09-20" };

type Values = Record<string, unknown>;
type Answers = Record<string, unknown>;

const throughput = sample.leafUnit.THROUGHPUT;
/** The same answer with one day on which nothing is expected to happen. */
const withABlackoutDay = {
	...sample.leafUnit,
	THROUGHPUT: {
		...throughput,
		points: throughput.points.map((point, index) => ({
			...point,
			isBlackout: index === 2,
		})),
	},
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

type Question = {
	readonly document: DocumentNode;
	readonly variables: Values;
};
type Reply = (question: Question) => Promise<Answers>;

/** Only what was asked for, under the names it was asked by, as the server answers. */
const askedOf = (
	source: unknown,
	fields: readonly FieldNode[],
	question: Question,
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
			const { metric, view } = argumentsOf(first, question.variables);
			const suffix = view === "FILTERED" ? "_FILTERED" : "";
			const key =
				first.name.value === "processBehaviour"
					? `${metric}${suffix}`
					: first.name.value;
			const below = same.flatMap(({ selectionSet }) =>
				fieldsAt(selectionSet?.selections ?? [], question.document),
			);
			return [name, askedOf((source as Values)[key], below, question)];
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

const metricsAsked = ({ document, variables }: Question) =>
	topFieldsOf(document)
		.flatMap((unit) => below(unit, document))
		.flatMap((metrics) => below(metrics, document))
		.map(
			(field) =>
				`${field.name.value}:${argumentsOf(field, variables).metric ?? ""}`,
		);

const isAQuestion = ({ url }: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql");
const questionIn = (config: InternalAxiosRequestConfig): Question => {
	const { query, variables } = JSON.parse(config.data);
	return { document: parse(query), variables };
};

const theServerAnswers = (reply: Reply) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForLevels(config)) return { data: { levels: [] } };
			if (asksForBlackoutDays(config)) return { data: { blackoutPeriods: [] } };
			if (isAQuestion(config)) {
				const question = questionIn(config);
				const source = { unit: { flowMetrics: await reply(question) } };
				const { document } = question;
				return { data: askedOf(source, topFieldsOf(document), question) };
			}
			// The unit that was asked for, as the server answers.
			const id = Number(/\/units\/(\d+)/.exec(config.url ?? "")?.[1]);
			return config.url?.endsWith("/settings")
				? { id, name: "Checkout", doingStates: ["In Progress"] }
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

const openTheChart = (unit = LEAF_UNIT, metric = "THROUGHPUT") => {
	const Chart = theChart();
	const place = (range: Days) => (
		<QueryClientProvider client={queryClient}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={getApiServices()}>
						<Chart unit={unit} range={range} metric={metric} />
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	const { rerender } = render(place(TEN_DAYS));
	return (range: Days) => rerender(place(range));
};

const questions = () =>
	server.mock.calls
		.filter(([config]) => isAQuestion(config) && !asksForLevels(config))
		.map(([config]) => questionIn(config));
const asked = () => [...new Set(questions().flatMap(metricsAsked))];

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("A process behaviour chart outside the Metrics tab", () => {
	it.each([
		["a leaf unit", LEAF_UNIT, sample.leafUnit],
		["an upper unit", UPPER_UNIT, sample.upperUnit],
	] as const)(
		"draws the chart of %s and lists the items of a point from a unit, a range and a metric alone",
		async (_, unit, answers) => {
			theServerAnswers(async () => answers);

			openTheChart(unit);

			expect(await screen.findByTestId("plot")).toHaveTextContent(
				"0,0,2,0,0,0,0,0,1,0",
			);
			expect(
				screen.getAllByTestId("line").map(({ textContent }) => textContent),
			).toEqual(["Average = 0", "UNPL = 0"]);
			fireEvent.click(screen.getAllByTestId("point")[2]);
			const list = await screen.findByRole("dialog");
			expect(within(list).getByText("Pay by card")).toBeInTheDocument();
			expect(
				within(list).getByText("Card number is cut off"),
			).toBeInTheDocument();
			expect(within(list).queryByText("Refund a payment")).toBeNull();
			for (const question of questions()) {
				expect(question.variables).toMatchObject({ ...unit, ...TEN_DAYS });
			}
			expect(asked()).toEqual(["processBehaviour:THROUGHPUT"]);
		},
	);

	it("offers the forecast of a Feature of an upper unit in the list behind a point", async () => {
		const user = userEvent.setup();
		const sized = sample.upperUnit.FEATURE_SIZE;
		const expected = "2026-10-12";
		const forecasts = {
			dates: [
				{
					percentile: 85,
					expectedDate: expected,
					beyondHorizon: false,
					horizonYears: 5,
					filterApplied: false,
					excludedSummary: null,
				},
			],
			unitsWithoutForecast: [],
			outlookReasons: [],
		};
		theServerAnswers(async () => ({
			...sample.upperUnit,
			FEATURE_SIZE: {
				...sized,
				items: sized.items.map((item) => ({ ...item, forecasts })),
			},
		}));
		openTheChart(UPPER_UNIT, "FEATURE_SIZE");
		await screen.findByTestId("plot");

		fireEvent.click(screen.getAllByTestId("point")[0]);
		await screen.findByRole("dialog");
		await turnColumn(user, "forecasts", true);

		const cells = within(screen.getByRole("dialog")).getAllByTestId(
			"feature-forecast-cell",
		);
		expect(
			cells[0],
			"WHAT: the list behind a point holds no forecast for a Feature. WHY: the reader can turn the column on and would find it empty. HOW: ask for the forecasts of the items.",
		).toHaveTextContent("10/12/2026");
	});

	it("asks about the metric it is given", async () => {
		theServerAnswers(async () => sample.upperUnit);

		openTheChart(UPPER_UNIT, "FEATURE_SIZE");

		expect(await screen.findByTestId("plot")).toHaveTextContent("3,1,4");
		expect(asked()).toEqual(["processBehaviour:FEATURE_SIZE"]);
	});

	it("marks the blackout days of the answer", async () => {
		theServerAnswers(async () => withABlackoutDay);

		openTheChart();
		await screen.findByTestId("plot");

		expect(screen.getByTestId("blackout-overlay")).toBeInTheDocument();
	});

	it("shows a spinner, then says it could not be loaded, and asks again once the days change", async () => {
		const fail: (() => void)[] = [];
		theServerAnswers(
			() =>
				new Promise((_, reject) =>
					fail.push(() => reject(new Error("the server is gone"))),
				),
		);
		const show = openTheChart();
		await vi.waitFor(() => expect(fail).not.toHaveLength(0));

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByTestId("plot")).toBeNull();
		expect(screen.queryByText("No data available")).toBeNull();
		await actAndSettle(() => {
			for (const failed of fail) failed();
		});
		expect(await screen.findByText(COULD_NOT_LOAD_MESSAGE)).toBeVisible();
		theServerAnswers(async () => sample.leafUnit);
		show(TEN_DAYS_BEFORE);

		expect(await screen.findByTestId("plot")).toBeVisible();
		expect(screen.queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
		expect(questions().at(-1)?.variables).toMatchObject(TEN_DAYS_BEFORE);
	});
});
