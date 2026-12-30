import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { buildSchema, graphql } from "graphql";
import {
	afterEach,
	beforeAll,
	beforeEach,
	describe,
	expect,
	it,
	vi,
} from "vitest";
import schemaText from "../../../../../schema.graphql?raw";
import { asTheServerResolves } from "../../../../tests/asTheServerResolves";
import {
	openTheReport as openTheReportToChange,
	theServerHolds,
	theStoredReport,
	theWizard,
} from "../../../../tests/ChangedMetricsReportKit";
import { givePlotsASize } from "../../../../tests/givePlotsASize";
import {
	aReportOf,
	openTheReport,
	PAYMENTS,
	theFlowQuestions,
	theServerAnswers,
} from "../../../../tests/MetricsReportKit";
import { openTheAppAt } from "../../../../tests/PrintedMetricsReportKit";
import {
	forgetTheBrowser,
	theCodeOfThePrintPagesIsLoaded,
	thePrintPage,
	thePrintPageIsReady,
} from "../../../../tests/ReportPrintTestKit";
import cycleTimes from "../../../flow-metrics/samples/cycle-times-answers.json";
import processBehaviour from "../../../flow-metrics/samples/process-behaviour-answers.json";
import sizes from "../../../flow-metrics/samples/size-and-estimates-answers.json";
import throughput from "../../../flow-metrics/samples/throughput-and-arrivals-answers.json";
import timeAndBlocked from "../../../flow-metrics/samples/time-and-blocked-answers.json";
import workInProgress from "../../../flow-metrics/samples/work-in-progress-answers.json";
import type { IReportOwner } from "../../models/Report";
import changeAnswers from "../../samples/metrics-report-change-answers.json";
import chartsOffered from "../../samples/report-charts.json";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

interface Section {
	readonly id: string;
	readonly chart: string;
	readonly settings?: Record<string, unknown>;
}

interface Unit {
	readonly hasForecastFilter?: boolean;
	readonly isPremium?: boolean;
	/** The Cycle Times of the unit's own. */
	readonly cycleTimes?: readonly object[];
}

const schema = buildSchema(schemaText);

const A_FILTER = JSON.stringify({
	conditions: [{ fieldKey: "workitem.type", operator: "equals", value: "Bug" }],
});

// The forecasts of the samples' items are left out: no chart here draws one.
const withoutForecasts = <T,>(answer: T): T =>
	JSON.parse(
		JSON.stringify(answer, (name, value) =>
			name === "forecasts" && value ? { ...value, dates: [] } : value,
		),
	);

/** What the server answers about a unit, for every chart of a report. */
const theNumbersOf = (level: number, number: number) => {
	const kind = level === 1 ? "leafUnit" : "upperUnit";
	const closed = withoutForecasts(cycleTimes[kind]);
	const sized = withoutForecasts(sizes[kind]);
	const behaviour: Record<string, unknown> = processBehaviour[kind];
	return {
		level,
		number,
		sleRisk: [],
		flowMetrics: {
			...timeAndBlocked[kind].flowMetrics,
			...sized.flowMetrics,
			...throughput[kind],
			...workInProgress[kind].flowMetrics,
			...closed.flowMetrics,
			withinSleOverTime: behaviour.withinSleOverTime,
			percentilesOverTime: behaviour.percentilesCycleTime,
			processBehaviourOverTime: behaviour.limitsThroughput,
			// Only one of the samples names the items behind its points.
			processBehaviour: ({ metric }: { metric: string }) => ({
				items: [],
				...(behaviour[metric] as object),
			}),
		},
		flowMetricsOn: {
			blockedItems: timeAndBlocked[kind].flowMetricsOn.blockedItems.map(
				(item) => ({ ...item, isFeature: level > 1 }),
			),
			...workInProgress[kind].flowMetricsOn,
			...closed.flowMetricsOn,
		},
	};
};

/** Lays over the kit's server the report's settings, the unit's numbers, the unit's forecast filter and the licence. */
const alsoAnswering = (
	sections: readonly Section[],
	{ hasForecastFilter = true, isPremium = true, cycleTimes = [] }: Unit = {},
) => {
	const kit = network.getMockImplementation() as (
		config: InternalAxiosRequestConfig,
	) => Promise<{ data: unknown }>;
	const report = { ...aReportOf(), notes: [] };
	/** The report and every number of a unit; anything else stays the kit's. */
	const rootOf = (query: string, asked: { level: number; number: number }) => {
		if (/report\(id/.test(query)) {
			const answered = { ...report, metrics: { ...report.metrics, sections } };
			return {
				unit: { ...asked, report: { report: answered, refusal: null } },
			};
		}
		return {
			unit: ({ level, number }: { level: number; number: number }) =>
				theNumbersOf(level, number),
		};
	};
	const restOnTop = (url: string, data: object) => {
		if (/\/units\/\d+\/settings$/.test(url)) {
			Object.assign(data, {
				forecastFilterRuleSetJson: hasForecastFilter ? A_FILTER : null,
				cycleTimeDefinitions: cycleTimes,
			});
		} else if (url.includes("/license")) {
			Object.assign(data, { canUsePremiumFeatures: isPremium });
		}
	};
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		const answered = await kit(config);
		if (!url.endsWith("/graphql")) {
			restOnTop(url, answered.data as object);
			return answered;
		}
		const { query, variables } = JSON.parse(config.data);
		if (!/report\(id|flowMetrics|sleRisk/.test(query)) return answered;
		const data = await graphql({
			fieldResolver: asTheServerResolves,
			schema,
			source: query,
			variableValues: variables,
			rootValue: rootOf(query, variables),
		});
		return { ...answered, data: structuredClone(data) };
	});
};

const aPageWith = (
	sections: readonly Section[],
	known: Unit & {
		owner?: IReportOwner;
		renamed?: Record<string, string>;
	} = {},
) => {
	theServerAnswers(network, { report: aReportOf(), renamed: known.renamed });
	alsoAnswering(sections, known);
	openTheReport(known.owner);
};

const PLOT = ".MuiChartsSurface-root";

const theFrames = () =>
	[...document.querySelectorAll<HTMLElement>(".MuiPaper-outlined")].filter(
		(paper) =>
			paper.querySelector(
				":scope > div > [data-testid^='widget-shell-body-']",
			) !== null,
	);

/** The frames once every section has its answer. */
const theFramesOnceAnswered = async (count: number) => {
	await waitFor(
		() => {
			expect(theFrames()).toHaveLength(count);
			expect(screen.queryAllByRole("progressbar")).toHaveLength(0);
		},
		{ timeout: 1800 },
	);
	return theFrames();
};

/** Everything a reader could press or pick to change what a chart shows. */
const theControlsIn = (place: HTMLElement) =>
	[
		...place.querySelectorAll(
			".MuiChip-clickable, [aria-pressed], [role='switch'], [role='combobox'], [role='checkbox'], input, select",
		),
	].map(
		(control) =>
			control.getAttribute("aria-label") ?? control.textContent ?? "",
	);

/** The whole list the server offers, so that a chart added later comes under these rows by itself. */
const EVERY_CHART = chartsOffered.upper;

const inThirds = [0, 1, 2].map((third) =>
	EVERY_CHART.filter((_, index) => index % 3 === third),
);

const sectionsOf = (charts: readonly string[]): Section[] =>
	charts.map((chart, index) => ({ id: `s${index + 1}`, chart }));

/** Each chart's control, said with the chart it is on. */
const theControlsByChart = (charts: readonly string[], place: HTMLElement[]) =>
	place.flatMap((frame, index) =>
		theControlsIn(frame).map((control) => `${charts[index]}: ${control}`),
	);

beforeAll(theCodeOfThePrintPagesIsLoaded);

beforeEach(() => {
	network.mockReset();
});

afterEach(() => {
	localStorage.clear();
	forgetTheBrowser();
});

describe("No chart of a metrics report has a control", () => {
	it.each(inThirds.map((charts) => [charts.join(", "), charts]))(
		"on the report page: %s",
		async (_names, charts) => {
			aPageWith(sectionsOf(charts), { owner: PAYMENTS });

			const frames = await theFramesOnceAnswered(charts.length);

			expect(screen.queryAllByText("Could not load.")).toEqual([]);
			expect(theControlsByChart(charts, frames)).toEqual([]);
		},
	);

	it.each(inThirds.map((charts) => [charts.join(", "), charts]))(
		"on paper: %s",
		async (_names, charts) => {
			theServerAnswers(network, { report: aReportOf() });
			alsoAnswering(sectionsOf(charts));

			await openTheAppAt("/print/levels/3/units/12/reports/5");
			await thePrintPageIsReady();

			expect(theControlsIn(thePrintPage())).toEqual([]);
		},
	);
});

describe("The other charts of a metrics report", () => {
	it.each<[string, Record<string, boolean>, RegExp]>([
		["work-in-progress-over-time", { wipLimitLine: false }, /System WIP Limit/],
		["cumulative-flow", { trendLine: false }, /Doing Trend/],
	])(
		"leave the line of %s and its legend away where it is switched off, and keep both where nothing is said",
		async (chart, settings, legend) => {
			givePlotsASize();
			aPageWith([
				{ id: "s1", chart, settings },
				{ id: "s2", chart },
			]);

			const [off, untouched] = await theFramesOnceAnswered(2);

			await waitFor(() => expect(untouched.textContent).toMatch(legend));
			expect(off.querySelector(PLOT)).not.toBeNull();
			expect(off.textContent).not.toMatch(legend);
		},
	);

	it("ask for what each section is set to, and for the tab's start where nothing is said", async () => {
		aPageWith([
			{
				id: "s1",
				chart: "percentiles-over-time",
				settings: { percentilesOf: "cycle-time-60" },
			},
			{ id: "s2", chart: "percentiles-over-time" },
			{
				id: "s3",
				chart: "within-sle-over-time",
				settings: { horizonDays: 90 },
			},
			{ id: "s4", chart: "within-sle-over-time" },
			{
				id: "s5",
				chart: "process-behaviour-over-time",
				settings: { metric: "cycle-time" },
			},
			{ id: "s6", chart: "process-behaviour-over-time" },
			{ id: "s7", chart: "throughput", settings: { filtered: true } },
			{
				id: "s8",
				chart: "percentiles-over-time",
				settings: { percentilesOf: "work-item-age" },
			},
		]);

		await theFramesOnceAnswered(8);

		const asked = (name: string, variable: string) =>
			[
				...new Set(
					theFlowQuestions(network)
						.filter((question) => question.name === name)
						.map(({ variables }) =>
							String((variables as Record<string, unknown>)[variable]),
						),
				),
			].sort((one, other) => one.localeCompare(other));
		expect(asked("PercentilesOverTime", "horizon")).toEqual([
			"30",
			"60",
			"null",
		]);
		expect(asked("PercentilesOverTime", "metric")).toEqual([
			"CYCLE_TIME",
			"WORK_ITEM_AGE",
		]);
		expect(asked("WithinSleOverTime", "horizon")).toEqual(["30", "90"]);
		expect(asked("ProcessBehaviourOverTime", "metric")).toEqual([
			"CYCLE_TIME",
			"THROUGHPUT",
		]);
		expect(asked("Throughput", "view")).toContain("FILTERED");
	});

	const FILTERED = [
		{ id: "s1", chart: "throughput", settings: { filtered: true } },
		{ id: "s2", chart: "predictability-score", settings: { filtered: true } },
		{
			id: "s3",
			chart: "throughput-process-behaviour",
			settings: { filtered: true },
		},
		{ id: "s4", chart: "arrivals" },
	];

	it.each<[string, Unit, string]>([
		[
			"the forecast filter is gone",
			{ hasForecastFilter: false },
			"There is no forecast filter any more, so filtered Delivery Rate cannot be shown.",
		],
		[
			"the licence is gone",
			{ isPremium: false },
			"Filtered Delivery Rate needs a Premium licence.",
		],
	])(
		"say why in place of a filtered chart when %s, and draw the others",
		async (_what, unit, sentence) => {
			aPageWith(FILTERED, {
				...unit,
				renamed: { throughput: "Delivery Rate" },
			});

			const [items, score, limits, other] = await theFramesOnceAnswered(4);

			for (const lost of [items, score, limits]) {
				expect(within(lost).getByText(sentence)).toBeVisible();
				expect(lost.querySelector(PLOT)).toBeNull();
			}
			expect(within(other).queryByText(sentence)).toBeNull();
			await waitFor(() => expect(other.querySelector(PLOT)).not.toBeNull());
		},
	);

	it.each<[string, number, Unit, string]>([
		[
			"no longer exists",
			99,
			{},
			"The Cycle Time chosen for this section no longer exists.",
		],
		[
			"can no longer be worked out",
			4,
			{ cycleTimes: [{ id: 4, name: "To Review", isValid: false }] },
			'The Cycle Time "To Review" cannot be worked out until its states are fixed.',
		],
	])(
		"say in the section that the chosen Cycle Time of the time per state %s",
		async (_why, namedCycleTime, unit, sentence) => {
			aPageWith(
				[{ id: "s1", chart: "time-per-state", settings: { namedCycleTime } }],
				unit,
			);

			const [lost] = await theFramesOnceAnswered(1);

			await waitFor(() =>
				expect(within(lost).getByText(sentence)).toBeVisible(),
			);
			expect(lost.querySelector(PLOT)).toBeNull();
		},
	);

	const TO_REVIEW: Unit = {
		cycleTimes: [{ id: 4, name: "To Review", isValid: true }],
	};

	/** What the frame says apart from its heading. */
	const saidIn = (frame: HTMLElement, words: RegExp) =>
		within(frame).queryAllByText(words, {
			ignore: "h6, h6 *, script, style",
		});

	it.each<[string, string, Record<string, unknown>, RegExp]>([
		[
			"that the percentiles are of the age",
			"percentiles-over-time",
			{ percentilesOf: "work-item-age" },
			/\bAge\b/,
		],
		[
			"the horizon of the percentiles",
			"percentiles-over-time",
			{ percentilesOf: "cycle-time-60" },
			/\b60 days\b/,
		],
		[
			"the horizon of the share within the target",
			"within-sle-over-time",
			{ horizonDays: 90 },
			/\b90 days\b/,
		],
		[
			"the measure of the limits over time",
			"process-behaviour-over-time",
			{ metric: "cycle-time" },
			/Lead Time/,
		],
		[
			"that the items completed are filtered",
			"throughput",
			{ filtered: true },
			/Filtered Delivery Rate/,
		],
		[
			"that the score is filtered",
			"predictability-score",
			{ filtered: true },
			/Filtered Delivery Rate/,
		],
		[
			"that the limits of the completed are filtered",
			"throughput-process-behaviour",
			{ filtered: true },
			/Filtered Delivery Rate/,
		],
		[
			"which Cycle Time of the unit's own the time per state is for",
			"time-per-state",
			{ namedCycleTime: 4 },
			/To Review/,
		],
		[
			"which Cycle Time of the unit's own the items closed are measured by",
			"cycle-time-scatterplot",
			{ namedCycleTime: 4 },
			/To Review/,
		],
	])(
		"say %s where the selector stood",
		async (_what, chart, settings, words) => {
			givePlotsASize();
			aPageWith([{ id: "s1", chart, settings }], {
				...TO_REVIEW,
				renamed: { throughput: "Delivery Rate", cycleTime: "Lead Time" },
			});

			const [frame] = await theFramesOnceAnswered(1);

			await waitFor(() => expect(saidIn(frame, words)).not.toHaveLength(0));
			expect(theControlsIn(frame)).toEqual([]);
		},
	);

	it.each<[string, string, RegExp]>([
		["that it is filtered", "throughput", /Filtered/],
		["a Cycle Time of the unit's own", "cycle-time-scatterplot", /To Review/],
	])(
		"do not say %s where the section is not set so",
		async (_what, chart, words) => {
			givePlotsASize();
			aPageWith([{ id: "s1", chart }], TO_REVIEW);

			const [frame] = await theFramesOnceAnswered(1);

			await waitFor(() => expect(frame.querySelector(PLOT)).not.toBeNull());
			expect(saidIn(frame, words)).toHaveLength(0);
		},
	);

	it("show both the completed and the ongoing time per state", async () => {
		givePlotsASize();
		aPageWith([{ id: "s1", chart: "time-per-state" }]);

		const [frame] = await theFramesOnceAnswered(1);

		expect(within(frame).getAllByText(/^Completed/)).not.toHaveLength(0);
		expect(within(frame).getAllByText(/^Ongoing/)).not.toHaveLength(0);
		expect(within(frame).queryByRole("button", { name: /items/i })).toBeNull();
		expect(theControlsIn(frame)).toEqual([]);
	});
});

/**
 * Answers for the unit and the licence at once. The server of a changed report never answers about a unit, so
 * these are not passed on to it.
 */
const theUnitAnswers = ({
	hasForecastFilter = true,
	isPremium = true,
}: Unit) => {
	const kit = network.getMockImplementation() as (
		config: InternalAxiosRequestConfig,
	) => Promise<{ data: unknown }>;
	const answered = (config: InternalAxiosRequestConfig, data: object) =>
		Promise.resolve({
			data,
			status: 200,
			statusText: "OK",
			headers: {},
			config,
		});
	network.mockImplementation((config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		if (url.includes("/license")) {
			return answered(config, {
				hasLicense: isPremium,
				isValid: isPremium,
				canUsePremiumFeatures: isPremium,
			});
		}
		if (/\/units\/\d+\/settings$/.test(url)) {
			return answered(config, {
				id: 7,
				name: "Checkout",
				doingStates: [],
				forecastFilterRuleSetJson: hasForecastFilter ? A_FILTER : null,
				cycleTimeDefinitions: [],
			});
		}
		if (/\/units\/\d+$/.test(url)) {
			return answered(config, {
				id: 7,
				name: "Checkout",
				lastUpdated: "2026-10-02T07:00:00Z",
				systemWIPLimit: 0,
				features: [],
				involvedTeams: [],
			});
		}
		return kit(config);
	});
};

describe("Filtered throughput in the settings of a section", () => {
	/**
	 * Opens the settings of a throughput section that also names a Cycle Time which is gone. What the panel says
	 * about that one needs the unit and the licence, so once it is said, both have arrived.
	 */
	const theSettingsOfASection = async (
		unit: Unit,
		settings: Record<string, unknown>,
		saidOfTheCycleTime: string,
	) => {
		for (const template of changeAnswers.templates.data.unit.reportTemplates
			.templates) {
			for (const chart of template.charts) {
				Object.assign(chart, {
					settings:
						chart.key === "throughput" ? ["namedCycleTime", "filtered"] : [],
				});
			}
		}
		const report = {
			...theStoredReport,
			metrics: {
				...theStoredReport.metrics,
				sections: [
					{
						id: "s1",
						chart: "throughput",
						settings: { namedCycleTime: 99, ...settings },
					},
				],
			},
		};
		theServerHolds(network, { report, saves: [report] });
		theUnitAnswers(unit);
		openTheReportToChange();
		const user = userEvent.setup();
		await user.click(
			await screen.findByRole("button", { name: "Edit report" }),
		);
		await waitFor(() => expect(theWizard()).toBeVisible());

		await user.click(
			within(theWizard()).getByRole("button", { name: /settings/i }),
		);

		await waitFor(() =>
			expect(within(theWizard()).getByText(saidOfTheCycleTime)).toBeVisible(),
		);
		return within(theWizard()).queryAllByRole("checkbox", {
			name: /^filtered/i,
		});
	};

	it.each<[string, Unit, string, number]>([
		[
			"is offered with a licence and a forecast filter",
			{},
			"No longer exists",
			1,
		],
		[
			"is not offered without a licence",
			{ isPremium: false },
			"Needs a Premium licence",
			0,
		],
		[
			"is not offered without a forecast filter",
			{ hasForecastFilter: false },
			"No longer exists",
			0,
		],
	])("%s", async (_name, unit, said, offered) => {
		expect(await theSettingsOfASection(unit, {}, said)).toHaveLength(offered);
	});

	it.each<[string, Unit, string]>([
		[
			"the forecast filter is gone",
			{ hasForecastFilter: false },
			"No longer exists",
		],
		["the licence is gone", { isPremium: false }, "Needs a Premium licence"],
	])(
		"stays offered and ticked for a filtered section when %s, so that it can be switched off",
		async (_what, unit, said) => {
			const offered = await theSettingsOfASection(
				unit,
				{ filtered: true },
				said,
			);

			expect(offered).toHaveLength(1);
			expect(offered[0]).toBeChecked();
		},
	);
});
