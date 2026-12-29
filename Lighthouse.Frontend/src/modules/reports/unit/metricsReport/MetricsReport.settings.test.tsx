import {
	fireEvent,
	renderHook,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { buildSchema, graphql } from "graphql";
import type { ReactNode } from "react";
import {
	afterEach,
	beforeAll,
	beforeEach,
	describe,
	expect,
	it,
	onTestFinished,
	vi,
} from "vitest";
import schemaText from "../../../../../schema.graphql?raw";
import {
	type ChartSettings,
	ChartSettingsContext,
	useChartChoice,
} from "../../../../components/Common/Charts/chartSettings";
import { AGING_BACKGROUND_STORAGE_KEY } from "../../../../hooks/useAgingBackground";
import {
	openTheReport as openTheReportToChange,
	theSavesSent,
	theServerHolds,
	theStoredReport,
	theWizard,
} from "../../../../tests/ChangedMetricsReportKit";
import {
	aReportOf,
	openTheReport,
	PAYMENTS,
	theServerAnswers,
	theTitlesAmong,
} from "../../../../tests/MetricsReportKit";
import {
	aServerWith,
	ITS_PRINT_PAGE,
	openTheAppAt,
} from "../../../../tests/PrintedMetricsReportKit";
import {
	forgetTheBrowser,
	theCodeOfThePrintPagesIsLoaded,
	thePrintPage,
	thePrintPageIsReady,
} from "../../../../tests/ReportPrintTestKit";
import {
	closeThePicker,
	openThePicker,
	press,
} from "../../../../tests/SectionsOfAMadeUpType";
import type { IReportOwner } from "../../models/Report";
import changeAnswers from "../../samples/metrics-report-change-answers.json";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const SCATTERPLOT = "cycle-time-scatterplot";
const AGING = "work-item-aging";

interface Section {
	readonly id: string;
	readonly chart: string;
	readonly title?: string;
	readonly settings?: Record<string, unknown>;
}

interface AlsoKnown {
	readonly definitions?: object[];
	readonly outliers?: number[];
}

const schema = buildSchema(schemaText);

/**
 * Lays over a kit's server what it does not know: the titles and settings of the report's sections, answered only where
 * the schema has them and they are asked for, a unit with a Service Level Expectation, and its outliers.
 */
const alsoAnswering = (
	sections: readonly Section[],
	{ definitions = [], outliers }: AlsoKnown = {},
) => {
	const kit = network.getMockImplementation() as (
		config: InternalAxiosRequestConfig,
	) => Promise<{ data: unknown }>;
	const report = { ...aReportOf(), notes: [] };
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		if (url.endsWith("/graphql")) {
			const { query, variables } = JSON.parse(config.data);
			if (/report\(id/.test(query)) {
				const data = await graphql({
					schema,
					source: query,
					variableValues: variables,
					rootValue: {
						unit: {
							level: 1,
							number: 7,
							report: {
								report: {
									...report,
									metrics: { ...report.metrics, sections },
								},
								refusal: null,
							},
						},
					},
				});
				const answered = await kit(config);
				return { ...answered, data: structuredClone(data) };
			}
			const answered = await kit(config);
			if (outliers && /outliers/.test(query)) {
				const data = answered.data as {
					data: { unit: { flowMetrics: { cycleTimes: object } } };
				};
				Object.assign(data.data.unit.flowMetrics.cycleTimes, {
					outliers: { limit: 5, itemIds: outliers },
				});
			}
			return answered;
		}
		const answered = await kit(config);
		if (url.endsWith("/units/7/settings")) {
			Object.assign(answered.data as object, {
				cycleTimeDefinitions: definitions,
			});
		} else if (url.endsWith("/units/7")) {
			Object.assign(answered.data as object, {
				serviceLevelExpectationProbability: 85,
				serviceLevelExpectationRange: 10,
			});
		}
		return answered;
	});
};

const aPageWith = (
	sections: readonly Section[],
	known: AlsoKnown & {
		renamed?: Record<string, string>;
		before?: (asked: string) => Promise<void> | void;
		owner?: IReportOwner;
	} = {},
) => {
	theServerAnswers(network, {
		report: aReportOf(),
		renamed: known.renamed,
		before: known.before,
	});
	alsoAnswering(sections, known);
	openTheReport(known.owner);
};

/** The plot of a chart, which the icons of a section are not. */
const PLOT = ".MuiChartsSurface-root";

/** Gives the plots a size, which jsdom does not: without one a chart draws its lines and no point. */
const givePlotsASize = () => {
	const computed = window.getComputedStyle.bind(window);
	const size = vi
		.spyOn(window, "getComputedStyle")
		.mockImplementation((element, pseudo) =>
			element.matches(PLOT)
				? ({
						width: "800px",
						height: "400px",
						getPropertyValue: () => "",
					} as unknown as CSSStyleDeclaration)
				: computed(element, pseudo),
		);
	onTestFinished(() => size.mockRestore());
};

/** The frames of the sections; the page draws other outlined boxes too. */
const theFrames = () =>
	[...document.querySelectorAll<HTMLElement>(".MuiPaper-outlined")].filter(
		(paper) =>
			paper.querySelector(
				":scope > div > [data-testid^='widget-shell-body-']",
			) !== null,
	);

const theFramesOnceDrawn = async (count: number) => {
	await waitFor(() => {
		expect(theFrames()).toHaveLength(count);
		for (const frame of theFrames()) {
			expect(frame.querySelector(PLOT)).not.toBeNull();
		}
	});
	return theFrames();
};

const headingOf = (frame: HTMLElement) =>
	frame.querySelector("h6")?.textContent ?? "";

/** Everything a reader could press or pick to change what a chart shows. */
const theControlsIn = (within: HTMLElement) =>
	[
		...within.querySelectorAll(
			".MuiChip-clickable, [aria-pressed], [role='switch'], [role='combobox'], [role='checkbox'], input, select",
		),
	].map(
		(control) =>
			control.getAttribute("aria-label") ?? control.textContent ?? "",
	);

beforeAll(theCodeOfThePrintPagesIsLoaded);

beforeEach(() => {
	network.mockReset();
});

afterEach(() => {
	localStorage.clear();
	forgetTheBrowser();
});

describe("A choice of a chart in a report", () => {
	const inAReport = (settings: ChartSettings) => ({
		wrapper: ({ children }: { children: ReactNode }) => (
			<ChartSettingsContext value={settings}>{children}</ChartSettingsContext>
		),
	});

	it("is the given value, with no way to change it", () => {
		const setOwn = vi.fn();

		const { result } = renderHook(
			() => useChartChoice("sleLine", [true, setOwn]),
			inAReport({ sleLine: false }),
		);

		expect(result.current).toEqual([false, undefined]);
	});

	it("is not the background the reader's browser remembers where the report names none", () => {
		const { result } = renderHook(
			() => useChartChoice("background", ["pace", vi.fn()]),
			inAReport({}),
		);

		expect(result.current).toEqual(["off", undefined]);
	});
});

describe("The charts of a metrics report", () => {
	it("draw what each section is set to under its own name, with nothing to switch", async () => {
		localStorage.setItem(AGING_BACKGROUND_STORAGE_KEY, "pace");
		aPageWith([
			{
				id: "s1",
				chart: SCATTERPLOT,
				title: "Lead time",
				settings: { sleLine: false, percentileLines: [85] },
			},
			{ id: "s2", chart: SCATTERPLOT, settings: { percentileLines: [50] } },
			{ id: "s3", chart: AGING },
		]);

		const [titled, copy, aging] = await theFramesOnceDrawn(3);

		await waitFor(() => expect(headingOf(titled)).toBe("Lead time"));
		expect(headingOf(copy)).toMatch(/^Cycle Time Scatterplot \(.+\)$/);
		expect(headingOf(aging)).toBe("Work Item Aging");
		expect(within(titled).queryAllByText("85%")).not.toHaveLength(0);
		expect(within(titled).queryAllByText("50%")).toHaveLength(0);
		expect(titled.textContent).not.toMatch(/SLE/);
		expect(within(copy).queryAllByText("50%")).not.toHaveLength(0);
		expect(within(copy).queryAllByText("85%")).toHaveLength(0);
		expect(copy.textContent).toMatch(/SLE/);
		expect(theFrames().flatMap(theControlsIn)).toEqual([]);
		expect(within(aging).queryAllByTestId("pace-band")).toHaveLength(0);
		expect(localStorage.getItem(AGING_BACKGROUND_STORAGE_KEY)).toBe("pace");
	});

	it("draw the set background and measure, and only the set states, with nothing to switch", async () => {
		localStorage.setItem(AGING_BACKGROUND_STORAGE_KEY, "off");
		aPageWith([
			{ id: "s1", chart: AGING, settings: { background: "pace-percentiles" } },
			{
				id: "s2",
				chart: "feature-size",
				settings: { sizeAgainst: "closed-date", states: ["done"] },
			},
		]);

		const [aging, size] = await theFramesOnceDrawn(2);

		await waitFor(() =>
			expect(within(aging).queryAllByTestId("pace-band")).not.toHaveLength(0),
		);
		expect(within(size).queryAllByText("Closed Date")).not.toHaveLength(0);
		expect(within(size).queryAllByText("Done")).not.toHaveLength(0);
		expect(within(size).queryAllByText("In Progress")).toHaveLength(0);
		expect(theFrames().flatMap(theControlsIn)).toEqual([]);
		expect(localStorage.getItem(AGING_BACKGROUND_STORAGE_KEY)).toBe("off");
	});

	it("start a chart without settings as the Metrics tab does", async () => {
		aPageWith([{ id: "s1", chart: SCATTERPLOT }]);

		const [frame] = await theFramesOnceDrawn(1);

		await waitFor(() =>
			expect(
				within(frame).queryByText("1 outlier is not drawn on the chart."),
			).toBeVisible(),
		);
		expect(within(frame).queryAllByText("95%")).not.toHaveLength(0);
		expect(within(frame).queryAllByText("85%")).toHaveLength(0);
		expect(frame.textContent).toMatch(/SLE/);
		expect(theControlsIn(frame)).toEqual([]);
	});

	it("open the items of a point that is clicked, under the section's own title", async () => {
		givePlotsASize();
		aPageWith([
			{
				id: "s1",
				chart: SCATTERPLOT,
				title: "Lead time",
				settings: { percentileLines: [85] },
			},
		]);
		const [frame] = await theFramesOnceDrawn(1);
		await waitFor(() => expect(headingOf(frame)).toBe("Lead time"));
		expect(screen.queryByRole("dialog")).toBeNull();

		fireEvent.click(
			await within(frame).findByLabelText(/with cycle time 6 days/),
		);

		expect(await screen.findByRole("dialog")).toBeInTheDocument();
	});

	it("say a section with settings could not be loaded, there alone, and draw it as set after Retry", async () => {
		let isGone = true;
		aPageWith(
			[
				{
					id: "s1",
					chart: SCATTERPLOT,
					title: "Lead time",
					settings: { percentileLines: [50] },
				},
				{ id: "s2", chart: "throughput" },
			],
			{
				before: (asked) => {
					if (isGone && asked === "CycleTimePercentiles")
						throw new Error("the server is gone");
				},
			},
		);

		await waitFor(() => expect(theFrames()).toHaveLength(2));
		const [failed, other] = theFrames();
		await waitFor(() => {
			expect(within(failed).getByText("Could not load.")).toBeVisible();
			expect(other.querySelector(PLOT)).not.toBeNull();
		});
		expect(within(other).queryByRole("button", { name: "Retry" })).toBeNull();
		expect(headingOf(failed)).toBe("Lead time");
		isGone = false;
		fireEvent.click(within(failed).getByRole("button", { name: "Retry" }));

		await waitFor(() =>
			expect(within(failed).queryAllByText("50%")).not.toHaveLength(0),
		);
		expect(within(failed).queryAllByText("95%")).toHaveLength(0);
	});

	it("have nothing to switch either in the report of a unit on an upper level", async () => {
		aPageWith(
			[
				{ id: "s1", chart: AGING },
				{ id: "s2", chart: "feature-size" },
			],
			{ owner: PAYMENTS },
		);

		await theFramesOnceDrawn(2);

		await waitFor(() => expect(theFrames().flatMap(theControlsIn)).toEqual([]));
	});

	it.each([
		[[10071, 10072, 10073], true, "3 outliers are not drawn on the chart."],
		[[10071], true, "1 outlier is not drawn on the chart."],
		[[], true, null],
		[[10071], false, null],
	])(
		"say of the outliers %j, hidden %s: %s",
		async (outliers, hidden, line) => {
			aPageWith(
				[{ id: "s1", chart: SCATTERPLOT, settings: { hideOutliers: hidden } }],
				{ outliers },
			);

			const [frame] = await theFramesOnceDrawn(1);

			await waitFor(() => expect(theControlsIn(frame)).toEqual([]));
			expect(
				within(frame).queryByText(/not drawn on the chart/)?.textContent ??
					null,
			).toBe(line);
		},
	);

	it.each<[string, Section, object[], Record<string, string>, string]>([
		[
			"a deleted Cycle Time, in the organisation's word",
			{ id: "s1", chart: SCATTERPLOT, settings: { namedCycleTime: 99 } },
			[],
			{ cycleTime: "Flow Time" },
			"The Flow Time chosen for this section no longer exists.",
		],
		[
			"a Cycle Time whose states are broken",
			{ id: "s1", chart: SCATTERPLOT, settings: { namedCycleTime: 4 } },
			[{ id: 4, name: "Lead Time", endState: "Done", isValid: false }],
			{},
			'The Cycle Time "Lead Time" cannot be worked out until its states are fixed.',
		],
		[
			"estimates that are no longer set up",
			{
				id: "s1",
				chart: "feature-size",
				settings: { sizeAgainst: "estimate" },
			},
			[],
			{},
			"Estimates are no longer set up, so this chart cannot be drawn against them.",
		],
	])(
		"say so in the section of %s, and draw the others",
		async (_what, section, definitions, renamed, sentence) => {
			aPageWith([section, { id: "s2", chart: "throughput" }], {
				definitions,
				renamed,
			});

			expect(await screen.findByText(sentence)).toBeVisible();
			const [lost, other] = theFrames();
			expect(lost).toContainElement(screen.getByText(sentence));
			await waitFor(() => expect(other.querySelector(PLOT)).not.toBeNull());
			expect(lost.querySelector(PLOT)).toBeNull();
		},
	);

	it("say nothing of a lost Cycle Time while the unit is still on its way", async () => {
		let arrives = () => {};
		const unit = new Promise<void>((resolve) => {
			arrives = resolve;
		});
		const sentence = "The Cycle Time chosen for this section no longer exists.";
		aPageWith(
			[{ id: "s1", chart: SCATTERPLOT, settings: { namedCycleTime: 99 } }],
			{ before: (asked) => (asked === "unit" ? unit : undefined) },
		);

		expect(await screen.findByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(sentence)).toBeNull();
		arrives();

		expect(await screen.findByText(sentence)).toBeVisible();
	});
});

describe("The charts of a metrics report on paper", () => {
	const onPaper = async (
		sections: readonly Section[],
		known: AlsoKnown = {},
	) => {
		aServerWith(network, { charts: [] });
		alsoAnswering(sections, known);
		await openTheAppAt(ITS_PRINT_PAGE);
		await thePrintPageIsReady();
		return thePrintPage();
	};

	it("carry the names, settings and outlier line of the page, with nothing to switch", async () => {
		localStorage.setItem(AGING_BACKGROUND_STORAGE_KEY, "pace");

		const paper = await onPaper(
			[
				{
					id: "s1",
					chart: SCATTERPLOT,
					title: "Lead time",
					settings: { sleLine: false, percentileLines: [85] },
				},
				{ id: "s2", chart: AGING },
			],
			{ outliers: [10071] },
		);

		await waitFor(() => expect(paper.querySelector("svg")).not.toBeNull());
		expect(theTitlesAmong("Lead time", "Work Item Aging")).toEqual([
			"Lead time",
			"Work Item Aging",
		]);
		expect(
			within(paper).getByText("1 outlier is not drawn on the chart."),
		).toBeVisible();
		expect(within(paper).queryAllByText("85%")).not.toHaveLength(0);
		expect(within(paper).queryAllByTestId("pace-band")).toHaveLength(0);
		expect(theControlsIn(paper)).toEqual([]);
		expect(localStorage.getItem(AGING_BACKGROUND_STORAGE_KEY)).toBe("pace");
	});

	it("count a section that says its Cycle Time is gone as ready to print", async () => {
		const paper = await onPaper([
			{ id: "s1", chart: SCATTERPLOT, settings: { namedCycleTime: 99 } },
		]);

		expect(
			within(paper).getByText(
				"The Cycle Time chosen for this section no longer exists.",
			),
		).toBeVisible();
		expect(paper.querySelector(PLOT)).toBeNull();
	});
});

describe("The settings of a section in the step Sections", () => {
	const aReportToChange = {
		...theStoredReport,
		metrics: {
			...theStoredReport.metrics,
			sections: [
				{
					id: "s1",
					chart: AGING,
					settings: { sleLine: true, percentileLines: [50, 85] },
				},
				{ id: "s2", chart: "throughput" },
			],
		},
	};

	const openTheStep = async () => {
		for (const template of changeAnswers.templates.data.unit.reportTemplates
			.templates) {
			for (const chart of template.charts) {
				Object.assign(chart, {
					settings:
						chart.key === AGING
							? ["sleLine", "percentileLines", "ageLinesFrom", "background"]
							: [],
				});
			}
		}
		theServerHolds(network, {
			report: aReportToChange,
			saves: [aReportToChange],
		});
		openTheReportToChange();
		const user = userEvent.setup();
		await user.click(
			await screen.findByRole("button", { name: "Edit report" }),
		);
		await waitFor(() => expect(theWizard()).toBeVisible());
		return user;
	};

	const theSettingsButtons = () =>
		within(theWizard()).getAllByRole("button", { name: /settings/i });
	const theTitleFields = () =>
		within(theWizard()).queryAllByRole("textbox", { name: /title/i });
	const theBox = (name: RegExp) =>
		within(theWizard()).getByRole("checkbox", { name });

	it("open one section at a time, a chart without settings offering its title only", async () => {
		const user = await openTheStep();
		expect(theTitleFields()).toHaveLength(0);

		await user.click(theSettingsButtons()[0]);
		expect(theTitleFields()).toHaveLength(1);
		expect(theBox(/SLE/)).toBeChecked();
		await user.click(theSettingsButtons()[1]);

		expect(theTitleFields()).toHaveLength(1);
		expect(
			within(theWizard()).queryByRole("checkbox", { name: /SLE/ }),
		).toBeNull();
	});

	it("save what was set, the chart still named beside its title", async () => {
		const user = await openTheStep();
		await user.click(theSettingsButtons()[0]);
		expect(theBox(/^50/)).toBeChecked();
		expect(theBox(/^70/)).not.toBeChecked();

		await user.type(theTitleFields()[0], "Ageing");
		await user.click(theBox(/SLE/));
		await user.click(theBox(/^70/));

		expect(within(theWizard()).getByText("Work Item Aging")).toBeVisible();
		await press(user, "Save");
		await waitFor(() => expect(theSavesSent(network)).toHaveLength(1));
		const [aging, throughput] = theSavesSent(network)[0].edit.metrics.sections;
		expect(aging).toMatchObject({ id: "s1", chart: AGING, title: "Ageing" });
		expect(aging.settings.sleLine ?? false).toBe(false);
		expect(
			[...aging.settings.percentileLines].sort((a: number, b: number) => a - b),
		).toEqual([50, 70, 85]);
		expect(throughput).toEqual({ id: "s2", chart: "throughput" });
	});

	it("save a new section nobody touched without any settings", async () => {
		const user = await openTheStep();
		await openThePicker(user);
		await press(user, "Add Cycle Time Scatterplot");
		await closeThePicker(user);

		await press(user, "Save");

		await waitFor(() => expect(theSavesSent(network)).toHaveLength(1));
		const added = theSavesSent(network)[0].edit.metrics.sections.at(-1);
		expect(added).toEqual({ chart: SCATTERPLOT });
	});
});
