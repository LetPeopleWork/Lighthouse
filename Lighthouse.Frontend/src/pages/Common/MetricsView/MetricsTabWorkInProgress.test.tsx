import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { differenceInCalendarDays, format } from "date-fns";
import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import sample from "../../../modules/flow-metrics/samples/work-in-progress-answers.json";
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
 * How the Metrics tab asks for current and past work in progress: over GraphQL, each answer once however many charts need it.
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

const FIELD =
	/\b(workInProgress|wipComparison|totalWorkItemAgeComparison|predictabilityComparison|predictability(?=\s*[({])|itemsInProgress|totalWorkItemAge)\b/g;

const REST_READS = [
	"getInProgressItems",
	"getWorkInProgressOverTime",
	"getTotalWorkItemAge",
	"getWipOverviewInfo",
	"getTotalWorkItemAgeInfo",
	"getMultiItemForecastPredictabilityScore",
	"getPredictabilityScoreInfo",
];

type Question = {
	readonly fields: string[];
	readonly day: unknown;
	readonly variables: Record<string, string>;
	readonly answer: ReturnType<typeof deferred<unknown>>;
	settled: boolean;
};

let questions: Question[];
let rest: HeldMetricsService;

const theServerTakesTheQuestion = async (
	config: InternalAxiosRequestConfig,
) => {
	const { query, variables } = JSON.parse(config.data);
	const text = String(query).replace(/^\s*query\s+\w+/, "");
	const question: Question = {
		fields: [...text.matchAll(FIELD)].map(([, name]) => name),
		day: variables.day,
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

const answers = {
	...sample.leafUnit.flowMetrics,
	...sample.leafUnit.flowMetricsOn,
} as Record<string, unknown>;

const answerTo = ({ fields, day }: Question) => ({
	data: {
		unit: {
			[day === undefined ? "flowMetrics" : "flowMetricsOn"]: Object.fromEntries(
				fields.map((field) => [field, answers[field]]),
			),
		},
	},
});

/** Answers everything that is waiting, and fails the questions for the field named. */
const theServerAnswers = (failing?: string) =>
	actAndSettle(() => {
		for (const question of questions.filter(({ settled }) => !settled)) {
			question.settled = true;
			if (failing && question.fields.includes(failing)) {
				question.answer.reject(new Error("the server is gone"));
			} else {
				question.answer.resolve(answerTo(question));
			}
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
		<ThemeProvider theme={lightTheme}>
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
			</MemoryRouter>
		</ThemeProvider>,
	);
}

const press = (label: string) =>
	fireEvent.click(screen.getByText(label, { selector: "button" }));

const timesAsked = (field: string) =>
	questions.filter(({ fields }) => fields.includes(field)).length;

const variablesOf = (field: string) =>
	questions
		.filter(({ fields }) => fields.includes(field))
		.map(({ variables }) => variables);

/** How many days each question about the range spans, and the day it ends on. */
const rangesAskedFor = (field: string) =>
	variablesOf(field).map(({ from, to }) => [
		differenceInCalendarDays(new Date(to), new Date(from)),
		to,
	]);

const today = () => format(new Date(), "yyyy-MM-dd");

const askedOverRest = () =>
	rest.calls
		.map(({ method }) => method)
		.filter((method) => REST_READS.includes(method));

const frameOf = (widgetKey: string) =>
	screen.getByTestId(`widget-shell-${widgetKey}`);
const statusOf = (widgetKey: string) => frameOf(widgetKey).dataset.widgetStatus;

const isAsked = (field: string, times = 1) =>
	waitFor(() =>
		expect(
			timesAsked(field),
			`WHAT: ${field} was not asked over GraphQL ${times} time(s). WHY: the tab and every other place read one answer. HOW: read it through the metrics of the unit, once however many charts need it.`,
		).toBe(times),
	);

beforeEach(() => {
	localStorage.clear();
	questions = [];
	server.mockReset();
	server.mockImplementation(theServerTakesTheQuestion);
});

describe("Work in progress and predictability on the Metrics tab", () => {
	it("asks the items in progress once for all charts that need them, and nothing over REST", async () => {
		openTheTab("flow-overview");
		await isAsked("itemsInProgress");
		await theServerAnswers();
		press("Open flow-metrics");
		await isAsked("workInProgress");
		await theServerAnswers();
		press("Open predictability");
		await isAsked("predictability");
		await theServerAnswers();
		press("Open flow-overview");
		await theServerAnswers();

		expect(
			[
				"itemsInProgress",
				"workInProgress",
				"totalWorkItemAge",
				"wipComparison",
				"totalWorkItemAgeComparison",
				"predictability",
				"predictabilityComparison",
			].map(timesAsked),
		).toEqual([1, 1, 1, 1, 1, 1, 1]);
		const unit = { level: 1, number: 7 };
		expect(variablesOf("itemsInProgress")).toEqual([{ ...unit, day: today() }]);
		expect(variablesOf("totalWorkItemAge")).toEqual([
			{ ...unit, day: today() },
		]);
		expect(rangesAskedFor("workInProgress")).toEqual([[30, today()]]);
		expect(askedOverRest()).toEqual([]);
	});

	it("does not ask about the last day again for a new range that ends on it, and dims the older chart meanwhile", async () => {
		openTheTab("flow-metrics");
		await isAsked("itemsInProgress");
		await isAsked("workInProgress");
		await theServerAnswers();
		await waitFor(() => expect(statusOf("wipOverTime")).toBe("ready"));

		press("Last 90 days");
		await isAsked("workInProgress", 2);

		expect(rangesAskedFor("workInProgress")).toEqual([
			[30, today()],
			[90, today()],
		]);
		expect(statusOf("wipOverTime")).toBe("loading");
		expect(
			within(frameOf("wipOverTime")).getByTestId(
				"widget-shell-body-wipOverTime",
			),
		).toHaveStyle({ opacity: "0.4" });
		expect(timesAsked("itemsInProgress")).toBe(1);
	});

	it("only the charts that need a failed answer say so", async () => {
		openTheTab("flow-metrics");
		await isAsked("workInProgress");
		await isAsked("itemsInProgress");
		await theServerAnswers("itemsInProgress");

		expect(
			await within(frameOf("aging")).findByText(COULD_NOT_LOAD_MESSAGE),
		).toBeVisible();
		await waitFor(() => expect(statusOf("wipOverTime")).toBe("ready"));
	});
});
