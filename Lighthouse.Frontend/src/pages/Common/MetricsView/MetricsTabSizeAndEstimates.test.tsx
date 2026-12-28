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
import { type ReactNode, useState } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import sample from "../../../modules/flow-metrics/samples/size-and-estimates-answers.json";
import {
	ApiServiceContext,
	getApiServices,
} from "../../../services/Api/ApiServiceContext";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	type Answers,
	type Question as Asked,
	answerTo,
	askedIn,
	questionIn,
} from "../../../tests/timeAndBlockedServer";
import { lightTheme } from "../../../utils/theme/appThemes";
import { BaseMetricsView } from "./BaseMetricsView";
import type { CategoryKey } from "./categoryMetadata";
import type { DateWindowPreset } from "./dateWindow";
import { COULD_NOT_LOAD_MESSAGE } from "./WidgetShell";

/**
 * How the Metrics tab asks for the charts of size and estimates: over GraphQL, each answer once, and never an earlier
 * answer as the current one. Every answer is held until the test gives it.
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

// A browser draws only where there is room, and there is none here, so the two scatter charts say what they are handed.
vi.mock(
	"../../../components/Common/Charts/FeatureSizeScatterPlotChart",
	() => ({
		default: ({
			sizeDataPoints,
			hiddenCount,
			sizePercentileValues,
		}: {
			sizeDataPoints: { name: string; size: number }[];
			hiddenCount?: number | null;
			sizePercentileValues?: { percentile: number; value: number }[];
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
			</div>
		),
	}),
);

// The items behind a point are looked up as the real chart does it, from the list it is handed.
vi.mock("../../../components/Common/Charts/EstimationVsCycleTimeChart", () => ({
	default: function SpokenEstimates({
		data,
		workItemLookup,
	}: {
		data: {
			dataPoints: {
				workItemIds: number[];
				estimationDisplayValue: string;
			}[];
		};
		workItemLookup: Map<number, { name: string }>;
	}) {
		const [behind, setBehind] = useState("");
		return (
			<div>
				{data.dataPoints.map((point) => (
					<button
						type="button"
						key={point.estimationDisplayValue}
						onClick={() =>
							setBehind(
								point.workItemIds
									.map((id) => workItemLookup.get(id)?.name)
									.join(","),
							)
						}
					>
						{`Open the point at ${point.estimationDisplayValue}`}
					</button>
				))}
				<p data-testid="behind-the-point">{behind}</p>
			</div>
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

type Question = Asked & {
	readonly answer: {
		readonly resolve: (value: unknown) => void;
		readonly reject: (reason: Error) => void;
	};
	settled: boolean;
};

const answersOf = (level: number): Answers => {
	const unit = level === 1 ? sample.leafUnit : sample.upperUnit;
	const { featureSizes, cycleTimes } = unit.flowMetrics;
	// The overview also asks other things about closed items; they get an empty answer.
	return {
		...unit,
		flowMetrics: {
			...unit.flowMetrics,
			cycleTimes: {
				...cycleTimes,
				percentiles: [],
				outliers: { limit: null, itemIds: [] },
				comparison: featureSizes.comparison.comparison,
			},
		},
	};
};

const onlyTheFirstFeature = (): Answers => {
	const answers = answersOf(1);
	const { featureSizes } = sample.leafUnit.flowMetrics;
	return {
		...answers,
		flowMetrics: {
			...answers.flowMetrics,
			featureSizes: {
				...featureSizes,
				items: featureSizes.items.slice(0, 1),
			},
		},
	};
};

/** The leaf unit with another number of Features left out, to tell the answers of two ranges apart. */
const leavingOut = (hiddenCount: number): Answers => {
	const answers = answersOf(1);
	return {
		...answers,
		flowMetrics: {
			...answers.flowMetrics,
			featureSizes: {
				...sample.leafUnit.flowMetrics.featureSizes,
				hiddenCount,
			},
		},
	};
};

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
		return respond(
			await new Promise((resolve, reject) =>
				questions.push({
					...questionIn(config),
					answer: { resolve, reject },
					settled: false,
				}),
			),
		);
	}
	if (config.url?.endsWith("/blackout-periods")) return respond([]);
	if (config.url?.includes("/features")) return respond([]);
	const id = Number(
		/\/(?:teams|portfolios|units)\/(\d+)/.exec(config.url ?? "")?.[1],
	);
	return respond({
		id,
		name: "Checkout",
		doingStates: ["In Progress"],
		features: [],
		involvedTeams: [],
		cycleTimeDefinitions: [],
	});
};

/**
 * The charts that have not moved ask over REST; here their answers never come. The tab tells a unit on level 1 from an upper
 * one by whether its service can list the Features in progress.
 */
const restThatNeverAnswers = (level: number) =>
	new Proxy(
		{},
		{
			has: (_, method) => method === "getFeaturesInProgress" && level === 1,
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
	"featureSizes",
	"sizeAgainstEstimate",
	"estimateAgainstCycleTime",
	"cycleTimes",
	"itemsInProgress",
];

type Reply = {
	/** The questions for this field fail. */
	readonly failing?: string;
	/** Only the questions about the range that starts on this day are answered. */
	readonly from?: string;
	readonly answers?: Answers;
};

/** Answers what is waiting and says how many questions it answered. */
const theServerAnswers = async ({ failing, from, answers }: Reply = {}) => {
	const waiting = questions.filter((question) => {
		const parts = askedIn(question);
		return (
			!question.settled &&
			parts.every(({ name }) => OF_THIS_SLICE.includes(name)) &&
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
			question.answer.resolve(
				answerTo(
					question,
					answers ?? answersOf(question.variables.level as number),
				),
			);
		}
	});
	return waiting.length;
};

function openTheTab(category: CategoryKey, level = 1) {
	const entity =
		level === 1
			? Object.assign(new Team(), { id: 7, name: "Checkout" })
			: Object.assign(new Portfolio(), { id: 12, name: "Payments" });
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
							metricsService={restThatNeverAnswers(level)}
							title="Work Items"
							defaultDateRange={30}
							doingStates={["In Progress"]}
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
		/FeaturesForSizeChart|FeatureSize|EstimationVsCycleTime|CycleTimeData/.test(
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
const saidBy = (widgetKey: string, testId: string) =>
	within(frameOf(widgetKey)).getByTestId(testId).textContent;
const parentRow = (parent: string) =>
	within(frameOf("workDistribution"))
		.getByRole("cell", { name: parent })
		.closest("tr") as HTMLElement;

const answersKept = () =>
	queryClient
		.getQueryCache()
		.findAll()
		.filter(({ state }) => state.status === "success").length;

/** Lets whatever an arrived answer set off reach the screen. */
const theScreenCatchesUp = () =>
	act(() => new Promise<void>((resolve) => setTimeout(resolve, 0)));

const LEAF_SIZES = "Pay by invoice=3,Address search=2,Shared basket=5";

beforeEach(() => {
	localStorage.clear();
	questions = [];
	restCalls = [];
	queryClient = new QueryClient();
	server.mockReset();
	server.mockImplementation(theServerTakes);
});

describe("The charts of size and estimates on the Metrics tab", () => {
	it.each([
		[
			1,
			7,
			LEAF_SIZES,
			"2",
			"50=3,70=5,85=5,95=5",
			3,
			["Pay by card", "Refund a payment"],
		],
		[
			3,
			12,
			"Pay by card=5,Card number is cut off=6,Refund a payment=11,Pay by invoice=0",
			"0",
			"50=5,70=6,85=6,95=6",
			5,
			["Pay by card", "Refund a payment"],
		],
	] as const)(
		"asks a unit on level %i once for each answer, shares one for the size tile and chart, and asks nothing over REST",
		async (level, number, sizes, leftOut, lines, median, behind) => {
			const unit = { level, number };
			const range = { ...unit, from: daysAgo(30), to: daysAgo(0) };
			openTheTab("flow-overview", level);
			await isAsked("featureSizes");
			await isReadyOnce("featureSizePercentiles");
			expect(
				within(frameOf("featureSizePercentiles")).getByTestId(
					"percentile-row-50",
				),
			).toHaveTextContent(new RegExp(`^${median}\\b`));

			press("Open portfolio");
			await isReadyOnce("featureSize");
			await isReadyOnce("estimationVsCycleTime");
			await isReadyOnce("workDistribution");

			expect(saidBy("featureSize", "sizes")).toBe(sizes);
			expect(saidBy("featureSize", "left-out")).toBe(leftOut);
			expect(saidBy("featureSize", "size-lines")).toBe(lines);
			for (const [point, name] of [
				["5", behind[0]],
				["8", behind[1]],
			]) {
				fireEvent.click(
					screen.getByRole("button", { name: `Open the point at ${point}` }),
				);
				expect(saidBy("estimationVsCycleTime", "behind-the-point")).toBe(name);
			}
			expect(parentRow("PAY-1")).toHaveTextContent("80.0%4");
			fireEvent.click(parentRow("No Parent"));
			const list = await screen.findByRole("dialog");
			expect(within(list).getByText("Pay by invoice")).toBeInTheDocument();
			expect(within(list).queryByText("Pay by card")).toBeNull();
			for (const name of [
				"featureSizes",
				"estimateAgainstCycleTime",
				"cycleTimes",
			]) {
				expect(
					asked(name).filter((choices) => choices.definitionId === undefined),
					name,
				).toContainEqual(expect.objectContaining(range));
			}
			expect(asked("featureSizes")).toHaveLength(1);
			expect(asked("estimateAgainstCycleTime")).toHaveLength(1);
			expect(asked("sizeAgainstEstimate")).toHaveLength(level === 1 ? 0 : 1);
			expect(asked("itemsInProgress")).toContainEqual(
				expect.objectContaining({ ...unit, day: daysAgo(0) }),
			);
			expect(movedOverRest()).toEqual([]);
		},
	);

	it("never shows an answer of an earlier range under the current one", async () => {
		openTheTab("portfolio");
		await isAsked("featureSizes");
		await isReadyOnce("featureSize", { answers: leavingOut(41) });
		await isReadyOnce("workDistribution");

		press("Last 90 days");
		await isAsked("featureSizes", 2);
		expect(statusOf("featureSize")).toBe("loading");
		expect(statusOf("workDistribution")).toBe("loading");
		expect(frameOf("featureSize")).not.toHaveTextContent("41");
		press("Last 14 days");
		await isAsked("featureSizes", 3);
		const keptBefore = answersKept();
		const late = await theServerAnswers({
			from: daysAgo(90),
			answers: leavingOut(52),
		});
		await waitFor(() => expect(answersKept()).toBe(keptBefore + late));
		await theScreenCatchesUp();

		expect(late).toBeGreaterThan(0);
		expect(statusOf("featureSize")).toBe("loading");
		expect(frameOf("featureSize")).not.toHaveTextContent("52");
		await isReadyOnce("featureSize", {
			from: daysAgo(14),
			answers: leavingOut(63),
		});
		expect(saidBy("featureSize", "left-out")).toBe("63");
	});

	it("dims the earlier sizes for a reader who comes back after the range has changed", async () => {
		openTheTab("portfolio");
		await isAsked("featureSizes");
		await isReadyOnce("featureSize");

		press("Open flow-metrics");
		press("Last 90 days");
		press("Open portfolio");
		await waitFor(() =>
			expect(asked("featureSizes")).toContainEqual(
				expect.objectContaining({ from: daysAgo(90) }),
			),
		);

		const frame = () =>
			within(frameOf("featureSize")).getByTestId(
				"widget-shell-body-featureSize",
			);
		expect(statusOf("featureSize")).toBe("loading");
		expect(frame()).toHaveStyle({ opacity: "0.4" });
		expect(saidBy("featureSize", "sizes")).toBe(LEAF_SIZES);
		await isReadyOnce("featureSize", {
			from: daysAgo(90),
			answers: onlyTheFirstFeature(),
		});
		expect(saidBy("featureSize", "sizes")).toBe("Pay by invoice=3");
		expect(frame()).not.toHaveStyle({ opacity: "0.4" });
	});

	it.each([
		["featureSizes", "flow-overview", "featureSizePercentiles", undefined, 1],
		["featureSizes", "portfolio", "featureSize", "estimationVsCycleTime", 1],
		["sizeAgainstEstimate", "portfolio", "featureSize", "workDistribution", 3],
		[
			"estimateAgainstCycleTime",
			"portfolio",
			"estimationVsCycleTime",
			"featureSize",
			1,
		],
		["cycleTimes", "portfolio", "workDistribution", "featureSize", 1],
		[
			"itemsInProgress",
			"portfolio",
			"workDistribution",
			"estimationVsCycleTime",
			1,
		],
	] as const)(
		"when %s cannot be loaded on %s, %s says so",
		async (failing, category, failed, shown, level) => {
			openTheTab(category, level);
			await isAsked(failing);

			await waitFor(async () => {
				await theServerAnswers({ failing });
				expect(
					within(frameOf(failed)).getByText(COULD_NOT_LOAD_MESSAGE),
				).toBeVisible();
			});
			if (shown) await isReadyOnce(shown, { failing });
			expect(movedOverRest()).toEqual([]);
		},
	);
});
