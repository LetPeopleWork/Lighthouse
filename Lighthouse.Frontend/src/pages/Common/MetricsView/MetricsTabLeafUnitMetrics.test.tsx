import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { format, subDays } from "date-fns";
import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { Team } from "../../../models/Team/Team";
import type { IWorkItem } from "../../../models/WorkItem";
import sample from "../../../modules/flow-metrics/samples/leaf-unit-metrics-answers.json";
import {
	ApiServiceContext,
	getApiServices,
} from "../../../services/Api/ApiServiceContext";
import type { IMetricsService } from "../../../services/Api/MetricsService";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	type Answers,
	answerTo,
	type Question,
	questionIn,
} from "../../../tests/timeAndBlockedServer";
import { cellText } from "../../../tests/WorkItemsDialogTestKit";
import { lightTheme } from "../../../utils/theme/appThemes";
import { BaseMetricsView } from "./BaseMetricsView";
import type { CategoryKey } from "./categoryMetadata";
import type { DateWindowPreset } from "./dateWindow";
import { COULD_NOT_LOAD_MESSAGE } from "./WidgetShell";

/**
 * How the Metrics tab asks for SLE risk and the Features in progress: over GraphQL, and never an answer of another unit or
 * range as the current one.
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

// A browser draws only where there is room, and there is none here, so the aging chart says what it is handed.
vi.mock("../../../components/Common/Charts/WorkItemAgingChart", () => ({
	default: ({
		inProgressItems,
	}: {
		inProgressItems: { referenceId: string }[];
	}) => (
		<p data-testid="aging-items">
			{inProgressItems.map(({ referenceId }) => referenceId).join(",")}
		</p>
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

const inProgress = sample.leafUnit.flowMetricsOn.featuresInProgress.items;
const ALL_ITEMS = inProgress.map((item) => item.referenceId).join(",");

const answersFor = (number: number): Answers => {
	const comparison = sample.leafUnit.flowMetrics.featuresWorkedOnComparison;
	const metrics = {
		itemsInProgress: inProgress,
		cycleTimes: { percentiles: [] },
		ageInStatePercentiles: [],
		workItemAgePercentiles: [],
		wipComparison: comparison,
		featuresWorkedOnComparison: comparison,
		featuresInProgress: {
			items: inProgress,
			hiddenCount: number === 7 ? 1 : 3,
		},
	};
	return {
		flowMetrics: metrics,
		flowMetricsOn: metrics,
		sleRisk:
			number === 7
				? ["EP-1", "EP-2"].map((referenceId) => ({
						referenceId,
						risk: 100,
						finishedItemsStillOpenAtThisAge: 5,
						finishedItemsThatWentOnToMiss: 4,
					}))
				: [],
	} as Answers;
};

type Asked = Question & { readonly query: string };

const asksFor = (question: Asked, field: string) =>
	new RegExp(`\\b${field}\\b`).test(question.query);

/** What these rows are about; the other charts of the tab keep waiting. */
const isAnswered = (question: Asked) =>
	[
		"sleRisk",
		"featuresInProgress",
		"featuresWorkedOnComparison",
		"itemsInProgress",
		"wipComparison",
		"ageInStatePercentiles",
		"workItemAgePercentiles",
	].some((field) => asksFor(question, field)) ||
	(asksFor(question, "cycleTimes") &&
		asksFor(question, "percentiles") &&
		!asksFor(question, "items"));

let questions: Asked[];
let restCalls: string[];
let queryClient: QueryClient;
let held: (question: Asked) => Promise<void>;

const theServerTakes = async (config: InternalAxiosRequestConfig) => {
	const respond = (data: unknown) => ({
		data,
		status: 200,
		statusText: "",
		headers: {},
		config,
	});
	if (config.url?.endsWith("/graphql")) {
		const question = {
			...questionIn(config),
			query: JSON.parse(config.data).query as string,
		};
		questions.push(question);
		if (!isAnswered(question)) return new Promise<never>(() => {});
		await held(question);
		return respond(
			answerTo(
				{ ...question, variables: { ...question.variables, number: 7 } },
				answersFor(question.variables.number as number),
			),
		);
	}
	if (config.url?.endsWith("/blackout-periods")) return respond([]);
	if (config.url?.includes("/features")) return respond([]);
	if (config.url?.includes("/metrics/")) {
		restCalls.push(config.url);
		return respond([]);
	}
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
		systemWIPLimit: 6,
		serviceLevelExpectationProbability: 85,
		serviceLevelExpectationRange: 5,
	});
};

/**
 * The charts that have not moved ask over REST; here their answers never come. The tab may still tell a unit on level 1 from
 * an upper one by whether its service can list the Features in progress.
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

const unitOf = (level: number, number: number) =>
	level === 1
		? Object.assign(new Team(), {
				id: number,
				name: "Checkout",
				serviceLevelExpectationProbability: 85,
				serviceLevelExpectationRange: 5,
			})
		: Object.assign(new Portfolio(), { id: number, name: "Payments" });

function openTheTab(category: CategoryKey, level = 1) {
	const firstNumber = level === 1 ? 7 : 12;
	const kind = level === 1 ? "team" : "portfolio";
	for (const number of [firstNumber, 8]) {
		localStorage.setItem(
			`lighthouse:metrics:${kind}:${number}:category`,
			category,
		);
	}
	const metricsService = restThatNeverAnswers(level);
	const services = getApiServices();
	const tab = (number: number) => {
		const whichUnit = { entity: unitOf(level, number), level };
		return (
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<QueryClientProvider client={queryClient}>
						<ApiServiceContext.Provider value={services}>
							<BaseMetricsView
								{...whichUnit}
								metricsService={metricsService}
								title="Work Items"
								defaultDateRange={30}
								doingStates={["In Progress"]}
								featureWip={3}
							/>
						</ApiServiceContext.Provider>
					</QueryClientProvider>
				</MemoryRouter>
			</ThemeProvider>
		);
	};
	const { rerender } = render(tab(firstNumber));
	return {
		metricsService,
		goToUnit: (number: number) => rerender(tab(number)),
	};
}

const press = (label: string) =>
	fireEvent.click(screen.getByText(label, { selector: "button" }));
const daysAgo = (days: number) =>
	format(subDays(new Date(), days), "yyyy-MM-dd");

const questionsAbout = (field: string) =>
	questions.filter((question) => asksFor(question, field));
const frameOf = (widgetKey: string) =>
	screen.getByTestId(`widget-shell-${widgetKey}`);
const isReady = (widgetKey: string) =>
	waitFor(() =>
		expect(frameOf(widgetKey).dataset.widgetStatus, widgetKey).toBe("ready"),
	);
const shows = (widgetKey: string, testId: string, text: string) =>
	waitFor(() =>
		expect(within(frameOf(widgetKey)).getByTestId(testId).textContent).toBe(
			text,
		),
	);
const movedOverRest = () =>
	restCalls.filter((call) =>
		/SleRisk|sle-?risk|FeaturesWorkedOn|FeaturesInProgress|featuresInProgress/i.test(
			call,
		),
	);

const failing = (field: string) => {
	const fail: (() => void)[] = [];
	held = (question) =>
		asksFor(question, field)
			? new Promise((_, reject) =>
					fail.push(() => reject(new Error("the server is gone"))),
				)
			: Promise.resolve();
	return async () => {
		await waitFor(() =>
			expect(
				fail,
				`WHAT: ${field} was not asked over GraphQL. WHY: the tab and every other place read one answer. HOW: read it through the metrics of the unit.`,
			).not.toHaveLength(0),
		);
		await actAndSettle(() => {
			for (const failed of fail) failed();
		});
	};
};

beforeEach(() => {
	localStorage.clear();
	questions = [];
	restCalls = [];
	held = async () => {};
	queryClient = new QueryClient();
	server.mockReset();
	server.mockImplementation(theServerTakes);
});

describe("SLE risk and Features in progress on the Metrics tab", () => {
	it("shows a leaf unit its items at risk and its Features, with limit and comparison, and asks nothing over REST", async () => {
		const { metricsService } = openTheTab("flow-overview");

		await shows("sleRisk", "sle-risk-count", "2");
		await shows("featuresWorkedOnOverview", "features-worked-on-count", "6");
		await shows(
			"featuresWorkedOnOverview",
			"features-worked-on-limit",
			"Limit: 3",
		);
		await waitFor(() =>
			expect(
				screen.getByTestId("widget-trend-featuresWorkedOnOverview"),
			).toBeInTheDocument(),
		);
		await shows("wipOverview", "wip-overview-count", "5");
		expect(questionsAbout("sleRisk")).toHaveLength(1);
		expect(questionsAbout("featuresInProgress")).toHaveLength(1);
		expect(questionsAbout("featuresInProgress")[0].variables).toMatchObject({
			day: daysAgo(0),
		});
		expect(movedOverRest()).toEqual([]);
		(metricsService as unknown as { getSleRisk: () => void }).getSleRisk();
		expect(movedOverRest()).toHaveLength(1);
	});

	it.each([
		["sleRisk", "flow-overview"],
		["featuresWorkedOnOverview", "flow-overview"],
		["wipOverview", "flow-overview"],
		["aging", "flow-metrics"],
	] as const)(
		"lists behind %s the items with their SLE risk, or every Feature with the number left out",
		async (widgetKey, category) => {
			const user = userEvent.setup();
			openTheTab(category);
			await isReady(widgetKey);

			await user.click(
				await within(frameOf(widgetKey)).findByTestId(
					`widget-view-data-${widgetKey}`,
				),
			);

			const list = await screen.findByRole("dialog");
			expect(
				within(list).getByText("EP-404 (Item not tracked by Lighthouse)"),
			).toBeInTheDocument();
			expect(
				within(list).getByText("Unknown (Item not tracked by Lighthouse)"),
			).toBeInTheDocument();
			if (widgetKey === "featuresWorkedOnOverview") {
				expect(list).toHaveTextContent(/1 more .+ you can't open/);
				expect(
					within(list).queryByRole("columnheader", { name: /Risk$/ }),
				).toBeNull();
				return;
			}
			await waitFor(() => expect(cellText("sleRisk", "EP-1")).toContain("100"));
		},
	);

	it("asks the Features of today only, and hides the comparison of the earlier range until that of the new one is there", async () => {
		openTheTab("flow-overview");
		await shows("featuresWorkedOnOverview", "features-worked-on-count", "6");
		await waitFor(() =>
			expect(
				screen.getByTestId("widget-trend-featuresWorkedOnOverview"),
			).toBeInTheDocument(),
		);
		const release: (() => void)[] = [];
		held = (question) =>
			asksFor(question, "featuresWorkedOnComparison")
				? new Promise((answered) => release.push(answered))
				: Promise.resolve();

		press("Last 90 days");
		await waitFor(() => expect(release).not.toHaveLength(0));

		expect(
			screen.queryByTestId("widget-trend-featuresWorkedOnOverview"),
		).toBeNull();
		await actAndSettle(() => {
			for (const answered of release) answered();
		});
		await waitFor(() =>
			expect(
				screen.getByTestId("widget-trend-featuresWorkedOnOverview"),
			).toBeInTheDocument(),
		);
		expect(
			questionsAbout("featuresWorkedOnComparison").at(-1)?.variables,
		).toMatchObject({ from: daysAgo(90) });
		for (const { variables } of questionsAbout("featuresInProgress")) {
			expect(variables).toMatchObject({ day: daysAgo(0) });
		}
	});

	it("never shows the Features or the risk of an earlier unit as those of the current one", async () => {
		const { goToUnit } = openTheTab("flow-overview");
		await shows("sleRisk", "sle-risk-count", "2");
		await shows("featuresWorkedOnOverview", "features-worked-on-count", "6");
		const release: (() => void)[] = [];
		held = () => new Promise((answered) => release.push(answered));

		goToUnit(8);
		await waitFor(() =>
			expect(
				questionsAbout("featuresInProgress").at(-1)?.variables.number,
			).toBe(8),
		);

		expect(frameOf("featuresWorkedOnOverview")).not.toHaveTextContent("6");
		expect(frameOf("sleRisk")).not.toHaveTextContent("2");
		await waitFor(async () => {
			await actAndSettle(() => {
				for (const answered of release) answered();
			});
			expect(
				within(frameOf("featuresWorkedOnOverview")).getByTestId(
					"features-worked-on-count",
				),
			).toHaveTextContent("8");
		});
		await shows("sleRisk", "sle-risk-count", "—");
	});

	it.each([
		["featuresInProgress", "featuresWorkedOnOverview", "sleRisk"],
		["featuresWorkedOnComparison", "featuresWorkedOnOverview", "wipOverview"],
		["sleRisk", "sleRisk", "featuresWorkedOnOverview"],
	] as const)(
		"when %s cannot be loaded, %s says so and its neighbour shows",
		async (field, failed, shown) => {
			const failIt = failing(field);
			openTheTab("flow-overview");

			await failIt();

			expect(
				await within(frameOf(failed)).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			await isReady(shown);
		},
	);

	it.each([
		["wipOverview", "flow-overview", "wip-overview-count", "5"],
		["aging", "flow-metrics", "aging-items", ALL_ITEMS],
	] as const)(
		"%s shows its items when the SLE risk cannot be loaded",
		async (widgetKey, category, testId, text) => {
			const failIt = failing("sleRisk");
			openTheTab(category);

			await failIt();

			await shows(widgetKey, testId, text);
			await isReady(widgetKey);
		},
	);

	it("has neither tile on an upper unit and asks nothing about them", async () => {
		openTheTab("flow-overview", 3);

		await waitFor(() =>
			expect(questionsAbout("itemsInProgress")).not.toHaveLength(0),
		);

		expect(screen.queryByTestId("widget-shell-sleRisk")).toBeNull();
		expect(
			screen.queryByTestId("widget-shell-featuresWorkedOnOverview"),
		).toBeNull();
		for (const field of [
			"sleRisk",
			"featuresInProgress",
			"featuresWorkedOnComparison",
		]) {
			expect(questionsAbout(field), field).toEqual([]);
		}
		expect(movedOverRest()).toEqual([]);
	});
});
