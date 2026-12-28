import { ThemeProvider } from "@mui/material/styles";
import {
	notifyManager,
	QueryClient,
	QueryClientProvider,
} from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import type { ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Team } from "../../../models/Team/Team";
import type { StateCategory } from "../../../models/WorkItem";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ITeamMetricsService } from "../../../services/Api/MetricsService";
import { TeamMetricsService } from "../../../services/Api/TeamMetricsService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { actAndSettle } from "../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import {
	type MetricsMethod,
	usualAnswer,
} from "../../../tests/HeldMetricsService";
import {
	createMockApiServiceContext,
	createMockBlackoutPeriodService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import {
	day,
	rowOrder,
	theDialog,
} from "../../../tests/WorkItemsDialogTestKit";
import { lightTheme } from "../../../utils/theme/appThemes";
import TeamMetricsView from "./TeamMetricsView";

// The server's answers are given as they travel, so the page, its requests and what it reads from
// the answers are tested together.
const server = vi.hoisted(() => ({ get: vi.fn() }));
vi.mock("axios", async (importOriginal) => {
	const { default: axios } = await importOriginal<typeof import("axios")>();
	return {
		default: {
			...axios,
			create: () => ({ ...axios.create(), get: server.get }),
		},
	};
});

vi.mock("../../../services/Api/askGraphQl", async (importOriginal) => ({
	...(await importOriginal<object>()),
	askGraphQl: (await import("../../../tests/flowMetricsFromService"))
		.askGraphQl,
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
		isLoading: false,
	}),
}));

// Only the widgets that show a Team's Features are drawn; the others have nothing to say here.
vi.mock("../../Common/MetricsView/Dashboard", () => ({
	default: ({ items }: { items?: { id: string; node: ReactNode }[] }) => (
		<div>
			{items
				?.filter(({ id }) =>
					[
						"featuresWorkedOnOverview",
						"featureSizePercentiles",
						"featureSize",
					].includes(id),
				)
				.map(({ id, node }) => (
					<div key={id}>{node}</div>
				))}
		</div>
	),
}));

// The chart is drawn as one dot for each point it is handed.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	ChartsContainer: ({
		series,
	}: {
		series: { data: { groupKey: string }[] }[];
	}) => (
		<div>
			{series
				.flatMap(({ data }) => data)
				.map(({ groupKey }) => (
					<i key={groupKey} data-testid="dot" />
				))}
		</div>
	),
}));

// The query library tells components about an answer on a later timer tick, which act() does not
// wait for. Telling them in the same tick lets each answered request show before the next step.
notifyManager.setScheduler(queueMicrotask);

const ANY_HIDDEN_LINE = /more \w+ you can't open/;
const COULD_NOT_LOAD =
	"This chart couldn't be loaded. Change the dates or reload to try again.";

const TILE = "featuresWorkedOnOverview";
const CHART = "featureSize";
const PERCENTILES = "featureSizePercentiles";

const atlas = (() => {
	const team = new Team();
	team.id = 1;
	team.name = "Atlas";
	team.featureWip = 4;
	team.useFixedDatesForThroughput = true;
	return team;
})();

/** One Feature as the server sends it. */
const aFeature = (
	id: number,
	name: string,
	stateCategory: StateCategory,
	size: number,
) => ({
	id,
	referenceId: `EP-${id}`,
	name,
	type: "Feature",
	state: stateCategory === "Done" ? "Done" : "In Progress",
	stateCategory,
	url: null,
	startedDate: day("2026-09-01"),
	closedDate: day("2026-10-01"),
	cycleTime: 10 + id,
	workItemAge: 10 + id,
	parentWorkItemReference: "",
	isBlocked: false,
	size,
	projects: [],
	remainingWork: {},
	totalWork: {},
	forecasts: [],
});

const payByInvoice = aFeature(1, "Pay by invoice", "Done", 3);
const addressSearch = aFeature(2, "Address search", "Done", 5);
const sharedBasket = aFeature(3, "Shared basket", "Doing", 4);
// Larger than the 85th percentile of the sizes, which is 12, and still open.
const loanCalculator = aFeature(4, "Loan calculator", "Doing", 40);
const creditCheck = aFeature(5, "Credit check", "Done", 7);

const theThreeTheReaderMayOpen = [payByInvoice, addressSearch, sharedBasket];
const allFive = [...theThreeTheReaderMayOpen, loanCalculator, creditCheck];

const answersWithoutTheNumber: [string, unknown][] = [
	["the answer is a bare list", theThreeTheReaderMayOpen],
	[
		"the answer holds the listed Features and nothing else",
		{ items: theThreeTheReaderMayOpen },
	],
];

const failed = () => Promise.reject(new Error("the server could not answer"));

function theServerAnswersBothListsWith(answer: () => Promise<unknown>): void {
	server.get.mockImplementation((url: string) =>
		/\/(featuresInProgress|allFeaturesForSizeChart)\b/.test(url)
			? answer().then((data) => ({ data }))
			: Promise.reject(new Error(`Nobody answers ${url}`)),
	);
}

const theServerLists = (items: unknown[], hiddenCount: number) =>
	theServerAnswersBothListsWith(() => Promise.resolve({ items, hiddenCount }));

/** The two lists come from the server; every other question of the page has its usual answer. */
function theTeamsMetrics(): ITeamMetricsService {
	const real = new TeamMetricsService();
	const usual = (method: string, args: unknown[]) =>
		usualAnswer(method as MetricsMethod, "30 days", args);
	return new Proxy(real, {
		get: (_, method: string) => {
			if (
				method === "getFeaturesInProgress" ||
				method === "getAllFeaturesForSizeChart"
			) {
				return real[method].bind(real);
			}
			// The sizes, their percentiles and the comparison are one answer now, so they agree here too.
			if (method === "getFeatureSizePercentilesInfo") {
				return async (...args: unknown[]) => ({
					...(usual(method, args) as object),
					percentiles: usual("getSizePercentiles", args),
				});
			}
			return (...args: unknown[]) => Promise.resolve(usual(method, args));
		},
	});
}

const widget = (key: string) => screen.getByTestId(`widget-shell-${key}`);
const statusOf = (key: string) => widget(key).dataset.widgetStatus;
const settled = (key: string) =>
	waitFor(() => expect(statusOf(key)).not.toBe("loading"));

async function whenTheMetricsAreOpened(
	key: string,
	terms: Record<string, string> = {},
): Promise<void> {
	localStorage.setItem(
		"lighthouse:metrics:team:1:category",
		key === CHART ? "portfolio" : "flow-overview",
	);
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue(
		Object.entries(terms).map(([term, value], id) => ({
			id,
			key: term,
			defaultValue: term,
			description: "",
			value,
		})),
	);
	const blackoutPeriodService = createMockBlackoutPeriodService();
	blackoutPeriodService.getAll = vi.fn().mockResolvedValue([]);
	const teamMetricsService = theTeamsMetrics();
	flowMetricsComeFrom(teamMetricsService);
	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					teamMetricsService,
					terminologyService,
					blackoutPeriodService,
				})}
			>
				<TerminologyProvider>
					<MemoryRouter>
						<ThemeProvider theme={lightTheme}>
							<TeamMetricsView team={atlas} />
						</ThemeProvider>
					</MemoryRouter>
				</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
	await waitFor(() => widget(key));
	await settled(key);
}

function whenItsDataIsOpened(key: string): HTMLElement {
	const viewData = within(widget(key)).queryByTestId(`widget-view-data-${key}`);
	expect(viewData, "the widget offers View data").not.toBeNull();
	fireEvent.click(viewData as HTMLElement);
	return theDialog();
}

const statusShown = (key: string) => {
	const status = screen.getByTestId(`widget-rag-${key}`);
	return `${status.textContent} ${[status, ...status.querySelectorAll("[aria-label]")].map((part) => part.getAttribute("aria-label") ?? "").join("")}`;
};

beforeEach(() => {
	localStorage.clear();
	server.get.mockReset();
	vi.spyOn(console, "error").mockImplementation(() => undefined);
});

describe("the Features a Team works on, for a reader who may not open all of them", () => {
	it('counts all 5 Features in the tile and its status, and ends its View data list with "2 more Features you can\'t open"', async () => {
		theServerLists(theThreeTheReaderMayOpen, 2);

		await whenTheMetricsAreOpened(TILE);

		expect(screen.getByTestId("features-worked-on-count")).toHaveTextContent(
			/^5$/,
		);
		expect(statusShown(TILE)).toContain(
			"Working on 5 Features, exceeding the limit of 4.",
		);
		expect(widget(TILE)).not.toHaveTextContent(ANY_HIDDEN_LINE);

		const dialog = whenItsDataIsOpened(TILE);
		expect(new Set(rowOrder())).toEqual(new Set(["EP-1", "EP-2", "EP-3"]));
		expect(dialog).toHaveTextContent("2 more Features you can't open");
	});

	it('shows only "1 more Feature you can\'t open" in the View data list when the one Feature worked on cannot be opened', async () => {
		theServerLists([], 1);

		await whenTheMetricsAreOpened(TILE);

		expect(screen.getByTestId("features-worked-on-count")).toHaveTextContent(
			/^1$/,
		);
		const dialog = whenItsDataIsOpened(TILE);
		expect(dialog).toHaveTextContent("1 more Feature you can't open");
		expect(dialog).not.toHaveTextContent("No items to display");
	});

	it("shows the tile and its list without such a line to a reader who may open every Feature", async () => {
		theServerLists(allFive, 0);

		await whenTheMetricsAreOpened(TILE);

		expect(screen.getByTestId("features-worked-on-count")).toHaveTextContent(
			/^5$/,
		);
		const dialog = whenItsDataIsOpened(TILE);
		expect(rowOrder()).toHaveLength(5);
		expect(dialog).not.toHaveTextContent(ANY_HIDDEN_LINE);
	});

	it.each(answersWithoutTheNumber)(
		"shows 0 in the tile, as after a failed load, when the number of Features left out is missing: %s",
		async (_, answer) => {
			theServerAnswersBothListsWith(() => Promise.resolve(answer));

			await whenTheMetricsAreOpened(TILE);
			await actAndSettle(() => undefined);

			expect(screen.getByTestId("features-worked-on-count")).toHaveTextContent(
				/^0$/,
			);
		},
	);
});

describe("the Feature Size chart of a Team, for a reader who may not open all its Features", () => {
	it('draws a dot only for the Features the reader may open, and says "2 more Features you can\'t open" below the chart and at the end of its View data list', async () => {
		theServerLists(theThreeTheReaderMayOpen, 2);

		await whenTheMetricsAreOpened(CHART);

		expect(widget(CHART)).toHaveTextContent("2 more Features you can't open");
		expect(screen.getAllByTestId("dot")).toHaveLength(2);
		fireEvent.click(
			screen.getByRole("button", { name: "In Progress visibility toggle" }),
		);
		expect(screen.getAllByTestId("dot")).toHaveLength(3);

		const dialog = whenItsDataIsOpened(CHART);
		expect(new Set(rowOrder())).toEqual(new Set(["EP-1", "EP-2", "EP-3"]));
		expect(dialog).toHaveTextContent("2 more Features you can't open");
	});

	it('judges only the Features the reader may open: "All active Features are within the expected size range" while a larger one cannot be opened', async () => {
		theServerLists(theThreeTheReaderMayOpen, 2);

		await whenTheMetricsAreOpened(CHART);

		expect(statusOf(CHART)).toBe("ready");
		expect(statusShown(CHART)).toContain(
			"All active Features are within the expected size range",
		);
	});

	it('shows no such line to a reader who may open every Feature, and its status warns of the larger one: "1 Feature(s) exceed the 85th percentile"', async () => {
		theServerLists(allFive, 0);

		await whenTheMetricsAreOpened(CHART);

		expect(statusOf(CHART)).toBe("ready");
		expect(screen.getAllByTestId("dot")).toHaveLength(3);
		expect(statusShown(CHART)).toContain(
			"1 Feature(s) exceed the 85th percentile",
		);
		expect(widget(CHART)).not.toHaveTextContent(ANY_HIDDEN_LINE);
	});

	it("says \"1 more Epic you can't open\", in the instance's own word, instead of an empty chart when the reader may open none", async () => {
		theServerLists([], 1);

		await whenTheMetricsAreOpened(CHART, {
			feature: "Epic",
			features: "Epics",
		});

		expect(widget(CHART)).toHaveTextContent("1 more Epic you can't open");
		expect(widget(CHART)).not.toHaveTextContent("No Epics to show.");
		expect(whenItsDataIsOpened(CHART)).toHaveTextContent(
			"1 more Epic you can't open",
		);
	});

	it('still says "No Features to show." without such a line when the Team has no Features', async () => {
		theServerLists([], 0);

		await whenTheMetricsAreOpened(CHART);

		expect(widget(CHART)).toHaveTextContent("No Features to show.");
		expect(widget(CHART)).not.toHaveTextContent(ANY_HIDDEN_LINE);
	});

	it.each([
		{
			opens: "some of the Features",
			items: theThreeTheReaderMayOpen,
			hiddenCount: 2,
			line: "2 more Features you can't open",
		},
		{
			opens: "none of the Features",
			items: [],
			hiddenCount: 1,
			line: "1 more Feature you can't open",
		},
	])(
		'takes the line away while other dates load and when they cannot be loaded, and does not say "No Features to show." while they load, for a reader who may open $opens',
		async ({ items, hiddenCount, line }) => {
			theServerLists(items, hiddenCount);
			await whenTheMetricsAreOpened(CHART);
			expect(widget(CHART)).toHaveTextContent(line);

			theServerAnswersBothListsWith(failed);
			fireEvent.click(
				screen.getByRole("button", { name: /^Previous \d+ days/ }),
			);

			// Nothing is awaited between these checks, so the chart is loading for all of them.
			expect(statusOf(CHART)).toBe("loading");
			expect(widget(CHART)).not.toHaveTextContent(ANY_HIDDEN_LINE);
			expect(widget(CHART)).not.toHaveTextContent("No Features to show.");

			await waitFor(() => expect(statusOf(CHART)).toBe("error"));
			expect(widget(CHART)).toHaveTextContent(COULD_NOT_LOAD);
			expect(widget(CHART)).not.toHaveTextContent(ANY_HIDDEN_LINE);
		},
	);

	it.each(answersWithoutTheNumber)(
		'says "This chart couldn\'t be loaded" when the number of Features left out is missing: %s',
		async (_, answer) => {
			theServerAnswersBothListsWith(() => Promise.resolve(answer));

			await whenTheMetricsAreOpened(CHART);

			expect(widget(CHART)).toHaveTextContent(COULD_NOT_LOAD);
		},
	);
});

describe("the Feature Size Percentiles of a Team, for a reader who may not open all its Features", () => {
	it('lists the closed Features the reader may open in View data without a line about the others, and its status says "All active Features are within the expected size range"', async () => {
		theServerLists(theThreeTheReaderMayOpen, 2);

		await whenTheMetricsAreOpened(PERCENTILES);

		expect(statusOf(PERCENTILES)).toBe("ready");
		expect(statusShown(PERCENTILES)).toContain(
			"All active Features are within the expected size range",
		);
		const dialog = whenItsDataIsOpened(PERCENTILES);
		expect(new Set(rowOrder())).toEqual(new Set(["EP-1", "EP-2"]));
		expect(dialog).not.toHaveTextContent(ANY_HIDDEN_LINE);
	});
});
