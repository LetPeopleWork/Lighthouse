import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import type { ComponentType } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { COULD_NOT_LOAD_MESSAGE } from "../../pages/Common/MetricsView/WidgetShell";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../tests/actAndSettle";
import { asksForBlackoutDays } from "../../tests/blackoutDaysAsked";
import {
	answerTo,
	askedIn,
	type Question,
	questionIn,
} from "../../tests/timeAndBlockedServer";
import { lightTheme } from "../../utils/theme/appThemes";

/**
 * The charts of where time goes, where there is no Metrics tab around them: each is given which unit and which days, and finds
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

// A browser draws only where there is room, and there is none here, so a bar chart says its bars and offers each to click.
vi.mock("@mui/x-charts", async (importOriginal) => ({
	...(await importOriginal<typeof import("@mui/x-charts")>()),
	BarChart: (await import("../../tests/SpokenBarChart")).SpokenBarChart,
}));

type Days = { readonly from: string; readonly to: string };
type Unit = { readonly level: number; readonly number: number };
type ChartOutsideTheTab = ComponentType<{
	readonly unit: Unit;
	readonly range: Days;
}>;

// Looked up rather than imported, so that a chart that is not there yet fails a check instead of the whole file.
const entries = import.meta.glob<Record<string, unknown>>("./index.ts", {
	eager: true,
});
const chartNamed = (name: string): ChartOutsideTheTab => {
	const chart = entries["./index.ts"][name];
	expect(
		chart,
		`WHAT: the module offers no ${name} that stands alone. WHY: a page or a report has only a unit and a range, not the Metrics tab. HOW: export ${name}, which takes the two and finds the rest itself.`,
	).toBeDefined();
	return chart as ChartOutsideTheTab;
};

const CHARTS = [
	"BlockedTile",
	"BlockedOverTimeChart",
	"TimePerStateChart",
	"FlowEfficiencyTile",
] as const;
type ChartName = (typeof CHARTS)[number];

const LEAF_UNIT = { level: 1, number: 7 };
const UPPER_UNIT = { level: 3, number: 12 };
const NINE_DAYS: Days = { from: "2026-09-22", to: "2026-09-30" };
const DAY_BEFORE_THEM = "2026-09-21";
const NINE_DAYS_BEFORE: Days = { from: "2026-09-13", to: "2026-09-21" };

const BLOCKED_BARS =
	"2026-09-21=1,2026-09-22=1,2026-09-23=1,2026-09-24=2,2026-09-25=2,2026-09-26=2,2026-09-27=2,2026-09-28=2,2026-09-29=1,2026-09-30=1";

const isAQuestion = ({ url }: InternalAxiosRequestConfig) =>
	url?.endsWith("/graphql");

const theServerAnswers = (
	reply: (question: Question) => Promise<void> = async () => {},
) =>
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = async () => {
			if (asksForBlackoutDays(config)) return { data: { blackoutPeriods: [] } };
			if (isAQuestion(config)) {
				const question = questionIn(config);
				await reply(question);
				return answerTo(question);
			}
			const id = Number(
				/\/(?:teams|portfolios|units)\/(\d+)/.exec(config.url ?? "")?.[1],
			);
			return config.url?.endsWith("/settings")
				? {
						id,
						name: "Checkout",
						doingStates: ["In Progress", "Review"],
						waitStates: ["Review"],
						stateMappings: [],
						cycleTimeDefinitions: [],
					}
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

/** Each chart in a region of its own, as a report would place them side by side. */
const openTheCharts = (
	unit = LEAF_UNIT,
	names: readonly ChartName[] = CHARTS,
) => {
	const charts = names.map((name) => [name, chartNamed(name)] as const);
	const place = (range: Days) => (
		<QueryClientProvider client={queryClient}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={getApiServices()}>
						{charts.map(([name, Chart]) => (
							<section key={name} aria-label={name}>
								<Chart unit={unit} range={range} />
							</section>
						))}
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>
	);
	const { rerender } = render(place(NINE_DAYS));
	return (range: Days) => rerender(place(range));
};

const theChart = (name: ChartName) =>
	within(screen.getByRole("region", { name }));
const shows = async (name: ChartName, testId: string, text: string) =>
	expect(await theChart(name).findByTestId(testId)).toHaveTextContent(text, {
		normalizeWhitespace: false,
	});

/** What each chart of the leaf unit says once it has its answer. */
const ITS_NUMBERS: Record<ChartName, [testId: string, text: string]> = {
	BlockedTile: ["blocked-overview-count", "2"],
	BlockedOverTimeChart: ["bars", BLOCKED_BARS],
	TimePerStateChart: ["bars", "In Progress=7.04,Review=9.56"],
	FlowEfficiencyTile: ["flow-efficiency-percent", "42%"],
};
const showsItsNumbers = (name: ChartName) => shows(name, ...ITS_NUMBERS[name]);

const questions = () =>
	server.mock.calls
		.filter(([config]) => isAQuestion(config))
		.map(([config]) => questionIn(config));
const asked = (name: string) =>
	questions()
		.flatMap(askedIn)
		.filter((part) => part.name === name)
		.map(({ choices }) => choices);
const metricsAddressesAsked = () =>
	server.mock.calls
		.map(([config]) => String(config.url))
		.filter((url) => url.includes("/metrics/"));

const rowOf = (list: HTMLElement, name: string) =>
	within(list).getByText(name).closest('[role="row"]') as HTMLElement;

beforeEach(() => {
	server.mockReset();
	queryClient = new QueryClient();
});

describe("The charts of where time goes outside the Metrics tab", () => {
	it.each([
		["a leaf unit", LEAF_UNIT, "2"],
		["an upper unit", UPPER_UNIT, "1"],
	] as const)(
		"shows the four of %s from a unit and a range alone, asking each answer once and no list yet",
		async (_, unit, blocked) => {
			theServerAnswers();

			openTheCharts(unit);

			await shows("BlockedTile", "blocked-overview-count", blocked);
			await shows("BlockedOverTimeChart", "bars", BLOCKED_BARS);
			await shows("TimePerStateChart", "bars", "In Progress=7.04,Review=9.56");
			await shows("FlowEfficiencyTile", "flow-efficiency-percent", "42%");
			expect(asked("timePerState")).toEqual([
				expect.objectContaining({ ...unit, ...NINE_DAYS }),
			]);
			expect(asked("flowEfficiency")).toEqual([
				expect.objectContaining({ ...unit, ...NINE_DAYS }),
			]);
			expect(asked("blockedCounts")).toEqual([
				expect.objectContaining({
					...unit,
					from: DAY_BEFORE_THEM,
					to: NINE_DAYS.to,
				}),
			]);
			expect(asked("blockedItems")).toEqual([
				expect.objectContaining({ ...unit, day: NINE_DAYS.to }),
			]);
			expect(asked("timeInState")).toEqual([]);
			expect(asked("timePerStateCandidates")).toEqual([]);
			expect(metricsAddressesAsked()).toEqual([]);
		},
	);

	it("colours the time of a waiting state apart", async () => {
		theServerAnswers();

		openTheCharts(LEAF_UNIT, ["TimePerStateChart"]);

		await shows(
			"TimePerStateChart",
			"bar-colours",
			`In Progress=${lightTheme.palette.primary.main},Review=${lightTheme.palette.error.main}`,
		);
	});

	it.each([
		["a leaf unit", LEAF_UNIT, ["Refund a payment", "Pay by invoice"], ""],
		[
			"an upper unit",
			UPPER_UNIT,
			["Pay by invoice"],
			"showing 1 of 2 — earlier per-item detail isn't recorded this far back",
		],
	] as const)(
		"asks for the blocked items of a clicked day of %s only on the click",
		async (_, unit, names, note) => {
			theServerAnswers();
			openTheCharts(unit, ["BlockedOverTimeChart"]);
			await screen.findByTestId("bars");
			expect(asked("blockedItems").map(({ day }) => day)).not.toContain(
				"2026-09-24",
			);

			fireEvent.click(
				screen.getByRole("button", { name: "Open the 2026-09-24 bar" }),
			);

			const list = await screen.findByRole("dialog");
			expect(await within(list).findByText(names[0])).toBeInTheDocument();
			for (const name of names) {
				expect(within(list).getByText(name)).toBeInTheDocument();
			}
			expect(list).toHaveTextContent("Over Time — 2026-09-24");
			expect(list.textContent?.includes("showing")).toBe(note !== "");
			expect(list.textContent?.includes(note)).toBe(true);
			expect(asked("blockedItems")).toContainEqual(
				expect.objectContaining({ ...unit, day: "2026-09-24" }),
			);
		},
	);

	it.each([
		["a leaf unit", LEAF_UNIT],
		["an upper unit", UPPER_UNIT],
	] as const)(
		"lists the items of a state of %s with their days only once its bar is opened",
		async (_, unit) => {
			theServerAnswers();
			openTheCharts(unit, ["TimePerStateChart"]);
			await screen.findByTestId("bars");
			expect(asked("timeInState")).toEqual([]);

			fireEvent.click(
				screen.getByRole("button", { name: "Open the In Progress bar" }),
			);

			const list = await screen.findByRole("dialog");
			await within(list).findByText("Pay by invoice");
			expect(
				rowOf(list, "Pay by invoice").querySelector(
					'[data-field="daysContributed"]',
				),
			).toHaveTextContent(/^4$/);
			expect(
				rowOf(list, "Card number is cut off").querySelector(
					'[data-field="daysContributed"]',
				),
			).toHaveTextContent(/^1$/);
			expect(asked("timeInState")).toEqual([
				expect.objectContaining({
					...unit,
					...NINE_DAYS,
					state: "In Progress",
				}),
			]);
		},
	);

	it.each([
		["BlockedTile", "blockedItems", "FlowEfficiencyTile"],
		["BlockedOverTimeChart", "blockedCounts", "TimePerStateChart"],
		["TimePerStateChart", "timePerState", "BlockedOverTimeChart"],
		["FlowEfficiencyTile", "flowEfficiency", "BlockedTile"],
	] as const)(
		"%s shows a spinner, then says it could not be loaded, while the other charts show",
		async (name, field, neighbour) => {
			const fail: (() => void)[] = [];
			theServerAnswers((question) =>
				askedIn(question).some((part) => part.name === field)
					? new Promise((_, reject) =>
							fail.push(() => reject(new Error("the server is gone"))),
						)
					: Promise.resolve(),
			);
			const show = openTheCharts();
			await vi.waitFor(() => expect(fail).not.toHaveLength(0));

			expect(theChart(name).getByRole("progressbar")).toBeInTheDocument();
			expect(theChart(name).queryByTestId("bars")).toBeNull();
			expect(theChart(name).queryByTestId("blocked-overview-count")).toBeNull();
			expect(
				theChart(name).queryByTestId("flow-efficiency-percent"),
			).toBeNull();
			await actAndSettle(() => {
				for (const failed of fail) failed();
			});
			expect(
				await theChart(name).findByText(COULD_NOT_LOAD_MESSAGE),
			).toBeVisible();
			expect(
				theChart(neighbour).queryByText(COULD_NOT_LOAD_MESSAGE),
			).toBeNull();
			expect(theChart(neighbour).queryByRole("progressbar")).toBeNull();
			await showsItsNumbers(neighbour);

			theServerAnswers();
			show(NINE_DAYS_BEFORE);

			await vi.waitFor(() => {
				expect(theChart(name).queryByText(COULD_NOT_LOAD_MESSAGE)).toBeNull();
				expect(theChart(name).queryByRole("progressbar")).toBeNull();
			});
			await showsItsNumbers(name);
		},
	);
});
