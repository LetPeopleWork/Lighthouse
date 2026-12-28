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
import sample from "../../../modules/flow-metrics/samples/time-and-blocked-answers.json";
import {
	ApiServiceContext,
	getApiServices,
} from "../../../services/Api/ApiServiceContext";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import { actAndSettle } from "../../../tests/actAndSettle";
import { lightTheme } from "../../../utils/theme/appThemes";
import { BaseMetricsView } from "./BaseMetricsView";
import type { CategoryKey } from "./categoryMetadata";
import type { DateWindowPreset } from "./dateWindow";
import { COULD_NOT_LOAD_MESSAGE } from "./WidgetShell";

/**
 * How the Metrics tab asks for the charts of where time goes: over GraphQL, lists only when they are opened, and never an
 * earlier answer as the current one. Every answer is held until the test gives it.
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

// A browser draws only where there is room, and there is none here, so a bar chart says its bars and offers each to click.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	BarChart: ({
		dataset,
		xAxis,
		series,
		onItemClick,
	}: {
		dataset?: { label: string; value: number }[];
		xAxis?: { data?: string[] }[];
		series: { data?: (number | null)[] }[];
		onItemClick?: (event: unknown, bar: { dataIndex: number }) => void;
	}) => {
		const labels = dataset?.map(({ label }) => label) ?? xAxis?.[0]?.data ?? [];
		const heightOf = (index: number) =>
			dataset?.[index].value ??
			series.reduce((sum, { data }) => sum + (data?.[index] ?? 0), 0);
		return (
			<>
				<p data-testid="bars">
					{labels
						.map((label, index) => `${label}=${+heightOf(index).toFixed(2)}`)
						.join(",")}
				</p>
				{labels.map((label, dataIndex) => (
					<button
						type="button"
						key={label}
						onClick={() => onItemClick?.(null, { dataIndex })}
					>
						{`Open the ${label} bar`}
					</button>
				))}
			</>
		);
	},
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
			{(["flow-overview", "flow-metrics"] as const).map((key) => (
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

type Values = Record<string, unknown>;

type Question = {
	readonly document: DocumentNode;
	readonly variables: Values;
	readonly answer: {
		readonly resolve: (value: unknown) => void;
		readonly reject: (reason: Error) => void;
	};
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

const below = (field: FieldNode, document: DocumentNode) =>
	fieldsAt(field.selectionSet?.selections ?? [], document);
const topFieldsOf = (document: DocumentNode): FieldNode[] =>
	document.definitions.flatMap((definition) =>
		definition.kind === Kind.OPERATION_DEFINITION
			? fieldsAt(definition.selectionSet.selections, document)
			: [],
	);

/** Each thing asked for, with the choices of the range or day and its own. */
const askedIn = ({
	document,
	variables,
}: Pick<Question, "document" | "variables">) =>
	topFieldsOf(document)
		.flatMap((unit) => below(unit, document))
		.flatMap((metrics) =>
			below(metrics, document).map((field) => ({
				name: field.name.value,
				choices: {
					...argumentsOf(metrics, variables),
					...argumentsOf(field, variables),
				} as Values,
			})),
		);

/** The name under which the samples hold what a field asks for, given its choices. */
const keyOf = (field: FieldNode, variables: Values) => {
	const { itemIds, definitionId } = argumentsOf(field, variables);
	const chosen = (itemIds as number[] | undefined)?.length;
	if (field.name.value === "timePerState" && definitionId)
		return "timePerStateToReview";
	const isNarrowable = ["timePerState", "timeInState"].includes(
		field.name.value,
	);
	return isNarrowable && chosen
		? `${field.name.value}Chosen`
		: field.name.value;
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
			const key = keyOf(same[0], question.variables);
			const inside = same.flatMap((field) => below(field, question.document));
			return [name, askedOf((source as Values)[key], inside, question)];
		}),
	);
};

type Answers = { readonly flowMetrics: Values; readonly flowMetricsOn: Values };

const answersWith = (percent: number): Answers => ({
	...sample.leafUnit,
	flowMetrics: {
		...sample.leafUnit.flowMetrics,
		flowEfficiency: {
			...sample.leafUnit.flowMetrics.flowEfficiency,
			efficiencyPercent: percent,
		},
		blockedCounts: [{ recordedAt: "2026-09-30", blockedCount: percent }],
	},
});

let questions: Question[];
let restCalls: string[];
let queryClient: QueryClient;

const theServerTakes = async (config: InternalAxiosRequestConfig) => {
	const respond = (data: unknown) => ({
		data,
		status: 200,
		statusText: "",
		headers: {},
		config,
	});
	if (config.url?.endsWith("/graphql")) {
		const { query, variables } = JSON.parse(config.data);
		return respond(
			await new Promise((resolve, reject) =>
				questions.push({
					document: parse(query),
					variables,
					answer: { resolve, reject },
					settled: false,
				}),
			),
		);
	}
	if (config.url?.endsWith("/blackout-periods")) return respond([]);
	const id = Number(
		/\/(?:teams|portfolios|units)\/(\d+)/.exec(config.url ?? "")?.[1],
	);
	return respond({
		id,
		name: "Checkout",
		doingStates: ["In Progress", "Review"],
		features: [],
		involvedTeams: [],
		cycleTimeDefinitions: [{ id: 4, name: "To Review", isValid: true }],
	});
};

/** The charts that have not moved ask over REST; here their answers never come. */
const restThatNeverAnswers = () =>
	new Proxy(
		{},
		{
			get: (_, method) =>
				method === "then"
					? undefined
					: () => {
							restCalls.push(String(method));
							return new Promise(() => {});
						},
		},
	) as IMetricsService<IWorkItem>;

const OF_THIS_SLICE = [
	"timePerState",
	"timeInState",
	"timePerStateCandidates",
	"flowEfficiency",
	"blockedCounts",
	"blockedItems",
];

type Reply = {
	/** The questions for this field fail. */
	readonly failing?: string;
	/** Only the questions for this field are answered. */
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
	answers,
}: Reply = {}) => {
	const waiting = questions.filter((question) => {
		const parts = askedIn(question);
		return (
			!question.settled &&
			parts.every(({ name }) => OF_THIS_SLICE.includes(name)) &&
			(about === undefined || parts.some(({ name }) => name === about)) &&
			(from === undefined || parts.some(({ choices }) => choices.from === from))
		);
	});
	await actAndSettle(() => {
		for (const question of waiting) {
			question.settled = true;
			if (askedIn(question).some(({ name }) => name === failing)) {
				question.answer.reject(new Error("the server is gone"));
				continue;
			}
			const unit =
				answers ??
				(question.variables.level === 1 ? sample.leafUnit : sample.upperUnit);
			question.answer.resolve({
				data: askedOf({ unit }, topFieldsOf(question.document), question),
			});
		}
	});
	return waiting.length;
};

const leafUnit = () => Object.assign(new Team(), { id: 7, name: "Checkout" });
const upperUnit = () =>
	Object.assign(new Portfolio(), { id: 12, name: "Payments" });

function openTheTab(category: CategoryKey, level = 1) {
	const entity = level === 1 ? leafUnit() : upperUnit();
	const kind = level === 1 ? "team" : "portfolio";
	localStorage.setItem(
		`lighthouse:metrics:${kind}:${entity.id}:category`,
		category,
	);
	const whichUnit = { entity, level };
	render(
		<ThemeProvider theme={lightTheme}>
			<MemoryRouter>
				<QueryClientProvider client={queryClient}>
					<ApiServiceContext.Provider value={getApiServices()}>
						<BaseMetricsView
							{...whichUnit}
							metricsService={restThatNeverAnswers()}
							title="Work Items"
							defaultDateRange={30}
							doingStates={["In Progress", "Review"]}
							waitStates={["Review"]}
							cycleTimeDefinitions={[
								{ id: 4, name: "To Review", isValid: true } as never,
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

const asked = (name: string) =>
	questions
		.flatMap(askedIn)
		.filter((part) => part.name === name)
		.map(({ choices }) => choices);

const isAsked = (name: string, times = 1) =>
	waitFor(() =>
		expect(
			asked(name).length,
			`WHAT: ${name} was not asked over GraphQL ${times} time(s). WHY: the tab and every other place read one answer. HOW: read it through the metrics of the unit.`,
		).toBeGreaterThanOrEqual(times),
	);

const movedOverRest = () =>
	restCalls.filter((method) =>
		/BlockedCountHistory|BlockedItems|FlowEfficiency|CumulativeStateTime/.test(
			method,
		),
	);

const frameOf = (widgetKey: string) =>
	screen.getByTestId(`widget-shell-${widgetKey}`);
const statusOf = (widgetKey: string) => frameOf(widgetKey).dataset.widgetStatus;
/** A chart may ask for the rest once it has the first answer, so answers are given until it is ready. */
const isReadyOnce = (widgetKey: string, reply?: Reply) =>
	waitFor(async () => {
		await theServerAnswers(reply);
		expect(statusOf(widgetKey), widgetKey).toBe("ready");
	});
const barsOf = (widgetKey: string) =>
	within(frameOf(widgetKey)).getByTestId("bars").textContent;
const efficiency = () =>
	within(frameOf("flowEfficiency")).getByTestId("flow-efficiency-percent")
		.textContent;

const openTheBar = (widgetKey: string, bar: string) =>
	fireEvent.click(
		within(frameOf(widgetKey)).getByRole("button", {
			name: `Open the ${bar} bar`,
		}),
	);
const chooseTheCycleTime = async (name: string) => {
	fireEvent.mouseDown(screen.getByLabelText("Cycle time scope"));
	fireEvent.click(await screen.findByRole("option", { name }));
};
const openThePicker = () => {
	const picker = screen.getByRole("combobox", {
		name: "Select contributing Work Items",
	});
	act(() => picker.focus());
	fireEvent.mouseDown(picker);
};
const pickTheItem = async (title: string) =>
	fireEvent.click(
		await screen.findByRole("option", { name: new RegExp(title) }),
	);

const answersKept = () =>
	queryClient
		.getQueryCache()
		.findAll()
		.filter(({ state }) => state.status === "success").length;

/** Lets whatever an arrived answer set off reach the screen. */
const theScreenCatchesUp = () =>
	act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

const drawnStates = () => barsOf("stateTimeCumulative");
const ALL_ITEMS = "In Progress=7.04,Review=9.56";
const CHOSEN_ITEM = "In Progress=5.04,Review=4.71";
const UP_TO_REVIEW = "In Progress=7.04";

beforeEach(() => {
	localStorage.clear();
	questions = [];
	restCalls = [];
	queryClient = new QueryClient();
	server.mockReset();
	server.mockImplementation(theServerTakes);
});

describe("The charts of where time goes on the Metrics tab", () => {
	it.each([
		[1, "2"],
		[3, "1"],
	] as const)(
		"asks a unit on level %i once for each answer, no list before it is opened, and nothing over REST",
		async (level, blocked) => {
			openTheTab("flow-overview", level);
			await isAsked("blockedItems");
			await isAsked("flowEfficiency");
			await isReadyOnce("blockedOverview");
			await isReadyOnce("flowEfficiency");
			expect(
				within(frameOf("blockedOverview")).getByTestId(
					"blocked-overview-count",
				),
			).toHaveTextContent(blocked);
			expect(efficiency()).toBe("42%");

			press("Open flow-metrics");
			await isAsked("timePerState");
			await isReadyOnce("stateTimeCumulative");
			await isReadyOnce("blockedCountHistory");

			expect(drawnStates()).toBe(ALL_ITEMS);
			expect(barsOf("blockedCountHistory")).toContain("2026-09-24=2");
			expect(asked("blockedItems")).toEqual([
				expect.objectContaining({ day: daysAgo(0) }),
			]);
			expect(asked("blockedCounts")).toEqual([
				expect.objectContaining({ from: daysAgo(31), to: daysAgo(0) }),
			]);
			expect(asked("flowEfficiency")).toEqual([
				expect.objectContaining({ from: daysAgo(30), to: daysAgo(0) }),
			]);
			expect(asked("timePerState")).toEqual([
				expect.objectContaining({ from: daysAgo(30), to: daysAgo(0) }),
			]);
			expect(asked("timeInState")).toEqual([]);
			expect(asked("timePerStateCandidates")).toEqual([]);
			for (const { variables } of questions) {
				expect(variables).toMatchObject({ level });
			}
			expect(movedOverRest()).toEqual([]);
		},
	);

	it("asks for the candidates when the picker is opened, and the list of a state for the chosen items only", async () => {
		openTheTab("flow-metrics");
		await isAsked("timePerState");
		await isReadyOnce("stateTimeCumulative");
		expect(asked("timePerStateCandidates")).toEqual([]);

		openThePicker();
		await isAsked("timePerStateCandidates");
		await theServerAnswers();
		await pickTheItem("Pay by card");
		await isAsked("timePerState", 2);
		expect(statusOf("stateTimeCumulative")).toBe("loading");
		await isReadyOnce("stateTimeCumulative");
		expect(drawnStates()).toBe(CHOSEN_ITEM);
		expect(asked("timePerState").at(-1)).toMatchObject({ itemIds: [10071] });
		expect(asked("timeInState")).toEqual([]);

		openTheBar("stateTimeCumulative", "In Progress");
		await isAsked("timeInState");
		await theServerAnswers();

		const list = await screen.findByRole("dialog");
		expect(await within(list).findByText("Pay by invoice")).toBeInTheDocument();
		expect(within(list).queryByText("Refund a payment")).toBeNull();
		expect(list).toHaveTextContent("Work Items contributing to In Progress");
		expect(asked("timeInState")).toEqual([
			expect.objectContaining({ state: "In Progress", itemIds: [10071] }),
		]);
		expect(movedOverRest()).toEqual([]);
	});

	it("says in the list of a state that its items could not be loaded", async () => {
		openTheTab("flow-metrics");
		await isAsked("timePerState");
		await isReadyOnce("stateTimeCumulative");

		openTheBar("stateTimeCumulative", "Review");
		await isAsked("timeInState");
		await theServerAnswers({ failing: "timeInState" });

		expect(
			await within(await screen.findByRole("dialog")).findByText(
				"These Work Items couldn't be loaded. Close and reopen to try again.",
			),
		).toBeVisible();
		expect(asked("timeInState")).toEqual([
			expect.objectContaining({ state: "Review" }),
		]);
	});

	it("never shows an earlier choice of Cycle Time as ready while the chosen one is on its way", async () => {
		openTheTab("flow-metrics");
		await isAsked("timePerState");
		await isReadyOnce("stateTimeCumulative");

		await chooseTheCycleTime("To Review");
		await isAsked("timePerState", 2);

		expect(asked("timePerState").at(-1)).toMatchObject({ definitionId: 4 });
		expect(statusOf("stateTimeCumulative")).toBe("loading");
		expect(drawnStates()).toBe(ALL_ITEMS);
		await isReadyOnce("stateTimeCumulative");
		expect(drawnStates()).toBe(UP_TO_REVIEW);
	});

	it("never shows an answer of an earlier range under the current one", async () => {
		openTheTab("flow-overview");
		await isAsked("flowEfficiency");
		await isReadyOnce("flowEfficiency", { answers: answersWith(41) });

		press("Last 90 days");
		await isAsked("flowEfficiency", 2);
		expect(statusOf("flowEfficiency")).toBe("loading");
		press("Last 14 days");
		await isAsked("flowEfficiency", 3);
		const keptBefore = answersKept();
		const late = await theServerAnswers({
			from: daysAgo(90),
			answers: answersWith(52),
		});
		await waitFor(() => expect(answersKept()).toBe(keptBefore + late));
		await theScreenCatchesUp();

		expect(late).toBeGreaterThan(0);
		expect(statusOf("flowEfficiency")).toBe("loading");
		expect(frameOf("flowEfficiency")).not.toHaveTextContent("52%");
		await isReadyOnce("flowEfficiency", {
			from: daysAgo(14),
			answers: answersWith(63),
		});
		expect(efficiency()).toBe("63%");
	});

	it.each([
		["blockedItems", "flow-overview", "blockedOverview", "flowEfficiency"],
		["flowEfficiency", "flow-overview", "flowEfficiency", "blockedOverview"],
		[
			"blockedCounts",
			"flow-metrics",
			"blockedCountHistory",
			"stateTimeCumulative",
		],
		[
			"blockedItems",
			"flow-metrics",
			"blockedCountHistory",
			"stateTimeCumulative",
		],
		[
			"timePerState",
			"flow-metrics",
			"stateTimeCumulative",
			"blockedCountHistory",
		],
	] as const)(
		"when %s cannot be loaded on %s, %s says so and %s still shows",
		async (failing, category, failed, shown) => {
			openTheTab(category);
			await isAsked(failing);
			await theServerAnswers({ failing });

			expect(
				await within(frameOf(failed)).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			await isReadyOnce(shown, { failing });
			expect(movedOverRest()).toEqual([]);
		},
	);
});
