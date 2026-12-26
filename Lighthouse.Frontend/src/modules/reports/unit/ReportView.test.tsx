import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { deferred } from "../../../tests/HeldMetricsService";
import { inSequence } from "../../../tests/inSequence";
import {
	A_LATER_METRIC,
	aDash,
	aRefusal,
	aReportService,
	CANNOT_BE_REBUILT,
	COULD_NOT_LOAD,
	defaultTerms,
	ENGAGEMENT_START,
	ENGAGEMENT_START_ID,
	LIGHTSPEED,
	LOADING,
	MADE_BY_A_NEWER_VERSION,
	METRIC_FROM_A_NEWER_VERSION,
	NO_LONGER_EXISTS,
	NOT_CAPTURED,
	readingOf,
	renderWithReports,
	shown,
	theEngagementStartReport,
	thePanel,
	thePanelTitles,
} from "../../../tests/ReportsTestKit";
import type {
	IReport,
	IReportMetric,
	ReportMetricSide,
} from "../models/Report";
import ReportView from "./ReportView";

/**
 * One report as a reader opens it: one line "Reports / <name>", a summary naming each side's window, its
 * length and how many Work Items closed in it, and one panel per shown metric in the catalog's order. A panel
 * is three segments, Then | Now | Change, headed by the side alone; every percentile carries the certainty icon the
 * Metrics tab shows for it, and a value that cannot be shown is a dash with its reason. A change is told by
 * its sign, its words and a drawn mark as well as its colour.
 *
 * The report waits for its read before drawing anything that could pass for numbers, says so when the read
 * fails or the report is gone, and never lets a late answer for another report land.
 */

const { reportUsage, terms, mockNavigate } = vi.hoisted(() => ({
	reportUsage: vi.fn(),
	terms: { current: {} as Record<string, string> },
	mockNavigate: vi.fn(),
}));

vi.mock(
	"../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => reportUsage,
	}),
);

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => terms.current[key] ?? key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => mockNavigate,
}));

const CYCLE_TIME_PANEL = "Cycle Time";
const THROUGHPUT_PANEL = "Throughput";
const WIP_PANEL = "WIP";
const AGE_PANEL = "Total Work Item Age";
const READY = "ready";

const openTheReport = (
	report: IReport = theEngagementStartReport(),
	viewer: "admin" | "reader" = "reader",
) => {
	const reportService = aReportService({
		getReport: vi.fn().mockResolvedValue(report),
	});
	renderWithReports(
		<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
		{ reportService, viewer },
	);
	return reportService;
};

const theReportIsReady = async () =>
	waitFor(() =>
		expect(
			document.querySelector(`[data-report-status="${READY}"]`),
		).not.toBeNull(),
	);

const changesIn = (panel: HTMLElement) =>
	Array.from(panel.querySelectorAll<HTMLElement>("[data-change]"));

type Segment = "then" | "now" | "change";

const theSegment = (panel: HTMLElement, segment: Segment): HTMLElement => {
	const found = panel.querySelector<HTMLElement>(`[data-segment="${segment}"]`);
	expect(found, `the panel has no ${segment} segment`).not.toBeNull();
	return found as HTMLElement;
};

const readingOfSegment = (panel: HTMLElement, segment: Segment) =>
	readingOf(theSegment(panel, segment));

const withCycleTime = (
	metric: NonNullable<IReport["thenAndNow"]["metrics"]["cycle-time"]>,
): IReport => {
	const report = theEngagementStartReport();
	report.thenAndNow.metrics["cycle-time"] = metric;
	return report;
};

type Side = "then" | "now";

const SIDES: Side[] = ["then", "now"];

type SummarySide = Side | "change";

const theSummary = (): HTMLElement | null =>
	document.querySelector<HTMLElement>("[data-report-summary]");

const readingOfTheSummary = (): string => {
	const found = theSummary();
	expect(found, "the report has no summary").not.toBeNull();
	return readingOf(found as HTMLElement);
};

/** One side of the summary as read aloud; its lines end in a space, as a panel's do, so they read apart. */
const readingOfSummary = (side: SummarySide): string => {
	const found = theSummary()?.querySelector<HTMLElement>(
		`[data-summary-side="${side}"]`,
	);
	expect(found, `the summary has no ${side} side`).toBeTruthy();
	return readingOf(found as HTMLElement);
};

/**
 * A report made before Throughput was captured. Its summary counts the closed Work Items from its Cycle Time;
 * one that captured Throughput counts them from Throughput's total, which takes in every finished Work Item.
 */
const madeBeforeThroughput = (
	report: IReport = theEngagementStartReport(),
): IReport => {
	report.thenAndNow.metrics.throughput = undefined;
	return report;
};

const beforeEachReportTest = () => {
	reportUsage.mockClear();
	mockNavigate.mockClear();
	terms.current = { ...defaultTerms };
};

describe("The report header", () => {
	beforeEach(beforeEachReportTest);

	it("names the report on one line after Reports, which leads back to the list, with no large heading", async () => {
		openTheReport();

		await theReportIsReady();

		expect(
			readingOf(screen.getByRole("navigation", { name: "breadcrumb" })),
		).toMatch(new RegExp(`^Reports ?/ ?${ENGAGEMENT_START}$`));
		expect(screen.getByRole("link", { name: "Reports" })).toHaveAttribute(
			"href",
			`/levels/1/units/${LIGHTSPEED.id}/reports`,
		);
		expect(screen.queryByRole("heading", { level: 1 })).toBeNull();
	});
});

// Two windows of different lengths can end on the same day; without their lengths, 203 against 27 closed
// Work Items reads as a collapse rather than a shorter window.
describe("The report's summary header", () => {
	beforeEach(beforeEachReportTest);

	// A report made before Throughput was captured counts from its Cycle Time; the count from Throughput is tested where Throughput is shown.
	it("opens with a summary of each side's window and how many Work Items closed in it", async () => {
		openTheReport(madeBeforeThroughput());

		await theReportIsReady();

		expect(readingOfSummary("then")).toMatch(
			/^THEN 3 May – 31 Jul 2026 · 90 days 38 Work Items closed$/i,
		);
		expect(readingOfSummary("now")).toMatch(
			/^NOW 5 Jul – 2 Oct 2026 · 90 days 41 Work Items closed$/i,
		);
		expect(readingOfTheSummary()).not.toMatch(/frozen|always|last \d+ days/i);
	});

	// Which panels a report shows does not decide what is counted.
	it.each<[string, IReport, string, string]>([
		[
			"Throughput, its panel not shown",
			theEngagementStartReport({ shownMetricKeys: ["cycle-time"] }),
			"52",
			"65",
		],
		[
			"Cycle Time, its panel not shown",
			madeBeforeThroughput(
				theEngagementStartReport({ shownMetricKeys: ["throughput"] }),
			),
			"38",
			"41",
		],
	])(
		"counts as closed the Work Items of %s",
		async (_, report, thenCount, nowCount) => {
			openTheReport(report);

			await theReportIsReady();

			expect(readingOfSummary("then")).toMatch(
				new RegExp(` ${thenCount} Work Items closed$`),
			);
			expect(readingOfSummary("now")).toMatch(
				new RegExp(` ${nowCount} Work Items closed$`),
			);
		},
	);

	it("sits between the line naming the report and the first panel, inside the report's loading look", async () => {
		openTheReport();

		const firstPanel = await thePanel(CYCLE_TIME_PANEL);
		const breadcrumb = screen.getByRole("navigation", { name: "breadcrumb" });
		const summary = theSummary();

		expect(summary).not.toBeNull();
		expect(
			breadcrumb.compareDocumentPosition(summary as HTMLElement) &
				Node.DOCUMENT_POSITION_FOLLOWING,
		).toBeTruthy();
		expect(
			(summary as HTMLElement).compareDocumentPosition(firstPanel) &
				Node.DOCUMENT_POSITION_FOLLOWING,
		).toBeTruthy();
		expect(screen.getByTestId("widget-shell-body-report")).toContainElement(
			summary,
		);
	});

	it("shows no summary while the report is on its way, and shows it once the report is here", async () => {
		const held = deferred<IReport>();
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi.fn().mockReturnValue(held.promise),
				}),
			},
		);

		await screen.findByText(LOADING);

		expect(theSummary()).toBeNull();
		expect(readingOf(document.body)).not.toMatch(/closed|\d+ days/);

		await act(async () => held.resolve(theEngagementStartReport()));
		await theReportIsReady();

		for (const side of SIDES) {
			expect(readingOfSummary(side)).toMatch(
				/ · 90 days \d+ Work Items closed$/,
			);
		}
	});

	it.each([
		["could not be loaded", new Error("the network dropped"), COULD_NOT_LOAD],
		[
			"was made by a newer version",
			aRefusal(422, "template-not-supported"),
			MADE_BY_A_NEWER_VERSION,
		],
	])("shows no summary when the report %s", async (_, failure, message) => {
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi.fn().mockRejectedValue(failure),
				}),
			},
		);

		expect(await screen.findByText(message)).toBeVisible();
		expect(theSummary()).toBeNull();
		expect(readingOf(document.body)).not.toMatch(/closed|\d+ days/);
	});
});

const theChangeGroups = (): HTMLElement[] =>
	Array.from(
		theSummary()?.querySelectorAll<HTMLElement>(
			'[data-summary-side="change"] [data-change-kind]',
		) ?? [],
	);

/** The kind of each group on the CHANGE side and how it reads, in the order they are shown. */
const kindsAndReadingsOfTheChange = () =>
	theChangeGroups().map((group) => [
		group.dataset.changeKind,
		readingOf(group),
	]);

/** The one mark a group or a line change draws. */
const theOneMarkOf = (holder: HTMLElement): SVGSVGElement => {
	const drawn = holder.querySelectorAll("svg");
	expect(drawn, `"${readingOf(holder)}" draws no single mark`).toHaveLength(1);
	return drawn[0];
};

/** The one mark a group draws, hidden from a screen reader because its words say the same. */
const theDrawnMarkOf = (holder: HTMLElement): SVGSVGElement => {
	const drawn = theOneMarkOf(holder);
	expect(drawn).toHaveAttribute("aria-hidden", "true");
	return drawn;
};

/** The colour the mark of a group is drawn in. */
const colourOfTheMark = (group: HTMLElement): string =>
	getComputedStyle(theDrawnMarkOf(group)).color;

/** Then's and Now's 95th, 85th, 70th and 50th, in days, over the same number of finished Work Items. */
const percentiles = (
	[p95, p85, p70, p50]: readonly [number, number, number, number],
	sampleSize: number,
): ReportMetricSide => ({
	p95: shown(p95, sampleSize),
	p85: shown(p85, sampleSize),
	p70: shown(p70, sampleSize),
	p50: shown(p50, sampleSize),
});

const nothingFinishedOnAnyPercentile: ReportMetricSide = {
	p95: aDash("no-finished-items"),
	p85: aDash("no-finished-items"),
	p70: aDash("no-finished-items"),
	p50: aDash("no-finished-items"),
};

const showing = (
	report: IReport,
	shownMetricKeys: IReport["shownMetricKeys"],
): IReport => ({ ...report, shownMetricKeys });

/** Every WIP line in Now as it was in Then. */
const withWipUnmoved = (report: IReport): IReport => {
	const wip = report.thenAndNow.metrics.wip as IReportMetric;
	report.thenAndNow.metrics.wip = { atThen: wip.atThen, atNow: wip.atThen };
	return report;
};

const SUCCESS_COLOUR = "rgb(46, 125, 50)";
const ERROR_COLOUR = "rgb(211, 47, 47)";
const SECONDARY_TEXT_COLOUR = "rgba(0, 0, 0, 0.6)";

// The header names, per shown metric, which way it moved by the marks its own panel shows, so a reader knows what
// changed before reaching the first panel, and a metric whose slow end worsened while its fast end improved is not
// passed off as an improvement.
describe("The summary's CHANGE side", () => {
	beforeEach(beforeEachReportTest);

	// "—" is the report's sign for "cannot be compared"; an empty side would read like "nothing changed".
	it("reads a dash when no shown metric can be compared at all", async () => {
		openTheReport(
			showing(
				withCycleTime({
					atThen: percentiles([20, 14, 9, 5], 3),
					atNow: nothingFinishedOnAnyPercentile,
				}),
				["cycle-time"],
			),
		);

		await theReportIsReady();

		expect(readingOfSummary("change")).toMatch(/^CHANGE —$/i);
		expect(theChangeGroups()).toHaveLength(0);
	});

	// Colour backs the marks; the mark and the word carry the meaning for anyone who cannot see it.
	it("reads Then, Now and Change side by side, every kind in its order, each led by its mark and word, improved in green and got worse in red", async () => {
		openTheReport(
			withWipUnmoved(
				withCycleTime({
					atThen: percentiles([25, 14, 9, 5], 30),
					atNow: percentiles([31, 17, 9, 4], 33),
				}),
			),
		);

		await theReportIsReady();

		const sides = Array.from(
			theSummary()?.querySelectorAll<HTMLElement>("[data-summary-side]") ?? [],
		).map((side) => side.dataset.summarySide);
		expect(sides).toEqual(["then", "now", "change"]);
		expect(readingOfSummary("change")).toMatch(/^CHANGE /i);
		expect(kindsAndReadingsOfTheChange()).toEqual([
			["improved", "Improved: Throughput"],
			["worse", "Got worse: Total Work Item Age"],
			["mixed", "Mixed: Cycle Time"],
			["unchanged", "Unchanged: WIP"],
		]);
		const [improved, worse, mixed, unchanged] = theChangeGroups();
		expect(colourOfTheMark(improved)).toBe(SUCCESS_COLOUR);
		expect(colourOfTheMark(worse)).toBe(ERROR_COLOUR);
		expect(colourOfTheMark(mixed)).toBe(SECONDARY_TEXT_COLOUR);
		expect(colourOfTheMark(unchanged)).toBe(SECONDARY_TEXT_COLOUR);
		const drawings = new Set(
			[improved, worse, mixed, unchanged].map(
				(group) => theDrawnMarkOf(group).innerHTML,
			),
		);
		expect(drawings.size).toBe(4);
	});

	// The CHANGE side lives inside the summary, so it shares its loading and failure looks; after Retry it is fresh.
	it("shows the CHANGE of the report read after Retry, never one from before", async () => {
		const getReport = vi
			.fn()
			.mockRejectedValueOnce(new Error("the network dropped"))
			.mockResolvedValue(theEngagementStartReport());
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{ reportService: aReportService({ getReport }) },
		);

		expect(await screen.findByText(COULD_NOT_LOAD)).toBeVisible();
		expect(theSummary()).toBeNull();

		await userEvent.click(screen.getByRole("button", { name: "Retry" }));
		await theReportIsReady();

		expect(readingOfSummary("change")).toMatch(
			/^CHANGE Improved: Cycle Time, Throughput, WIP Got worse: Total Work Item Age$/i,
		);
	});
});

describe("The panels of a report", () => {
	beforeEach(beforeEachReportTest);

	// No change has a mark of its own where a rise or a fall has one, so the column lines up. Its words already say
	// it did not change, so that mark is not read out; a rise's and a fall's words do not say which way they went.
	it(`leads No change, a fall and a rise each with a mark of its own; a screen reader hears the fall and the rise, and skips the No change mark`, async () => {
		openTheReport(
			withCycleTime({
				atThen: { p85: shown(15, 181), p70: shown(9, 181), p50: shown(5, 181) },
				atNow: { p85: shown(12, 203), p70: shown(9, 203), p50: shown(6, 203) },
			}),
		);

		const panel = await thePanel(CYCLE_TIME_PANEL);
		const [fell, unchanged, rose] = changesIn(theSegment(panel, "change"));

		expect(readingOf(unchanged)).toBe("No change");
		expect(unchanged.dataset.change).toBe("neutral");
		const drawings = new Set(
			[fell, unchanged, rose].map((change) => theOneMarkOf(change).innerHTML),
		);
		expect(drawings.size).toBe(3);
		expect(within(fell).getByRole("img", { name: "fell" })).toBe(
			theOneMarkOf(fell),
		);
		expect(within(rose).getByRole("img", { name: "rose" })).toBe(
			theOneMarkOf(rose),
		);
		expect(theOneMarkOf(unchanged)).toHaveAttribute("aria-hidden", "true");
	});

	it("stacks only the shown metrics, in the catalog's order whatever order they were ticked in", async () => {
		openTheReport(
			theEngagementStartReport({
				shownMetricKeys: ["throughput", "cycle-time"],
			}),
		);

		await theReportIsReady();

		expect(thePanelTitles()).toEqual([CYCLE_TIME_PANEL, THROUGHPUT_PANEL]);
	});

	it("names every metric and the Work Items in the instance's words", async () => {
		terms.current = {
			...defaultTerms,
			[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
			[TERMINOLOGY_KEYS.WORK_ITEM]: "Ticket",
			[TERMINOLOGY_KEYS.WORK_ITEMS]: "Tickets",
		};
		openTheReport();

		await thePanel("Lead Time");

		for (const side of SIDES) {
			expect(readingOfSummary(side)).toMatch(/ \d+ Tickets closed$/);
		}
		expect(readingOf(document.body)).not.toContain("Cycle Time");
		expect(readingOf(document.body)).not.toContain("Work Items");
	});
});

describe("Values a report cannot show", () => {
	beforeEach(beforeEachReportTest);

	// A report made before WIP and Work Item Age were captured has nothing frozen for them.
	it("says WIP and Total Work Item Age were not captured for a report made before they existed", async () => {
		const report = theEngagementStartReport();
		report.thenAndNow.metrics.wip = undefined;
		report.thenAndNow.metrics["work-item-age"] = undefined;
		openTheReport(report);

		await inSequence([WIP_PANEL, AGE_PANEL], async (title) => {
			const panel = await thePanel(title);
			expect(readingOf(panel)).toContain(NOT_CAPTURED);
			expect(readingOf(panel)).not.toMatch(/Average \d/);
		});
		expect(readingOfSegment(await thePanel(CYCLE_TIME_PANEL), "then")).toMatch(
			/ 85th 21 days /,
		);
	});

	// A later version may add a metric this one has no panel for. The note stands where the panel would, under the
	// metric's key since there is no word for it here, and the rest of the report still reads.
	it("puts a plain note in place of a metric this version cannot show, and shows the others", async () => {
		openTheReport(
			theEngagementStartReport({
				shownMetricKeys: ["cycle-time", A_LATER_METRIC],
			}),
		);
		await theReportIsReady();

		expect(thePanelTitles()).toEqual([CYCLE_TIME_PANEL, A_LATER_METRIC]);
		expect(await thePanel(CYCLE_TIME_PANEL)).toBeVisible();
		expect(
			within(await thePanel(A_LATER_METRIC)).getByText(
				METRIC_FROM_A_NEWER_VERSION,
			),
		).toBeVisible();
		expect(screen.queryByText(COULD_NOT_LOAD)).toBeNull();
	});
});

/** The retry delay of a failed read runs on a fake clock that still ticks, so a wait is advanced, not slept. */
const onAFakeClock = async (body: () => Promise<void>) => {
	vi.useFakeTimers({ shouldAdvanceTime: true });
	try {
		await body();
	} finally {
		vi.useRealTimers();
	}
};

describe("A report on a slow or failing connection", () => {
	beforeEach(beforeEachReportTest);

	it("shows only the way back and a spinner while the report is on its way", async () => {
		const held = deferred<IReport>();
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi.fn().mockReturnValue(held.promise),
				}),
			},
		);

		expect(await screen.findByText(LOADING)).toBeVisible();
		expect(screen.getByRole("progressbar")).toBeVisible();
		expect(screen.getByRole("link", { name: "Reports" })).toBeVisible();
		expect(screen.queryByRole("region")).toBeNull();
		expect(document.querySelector('[data-report-status="ready"]')).toBeNull();
	});

	it("says the report could not be loaded and offers Retry, showing no numbers", async () => {
		const getReport = vi
			.fn()
			.mockRejectedValueOnce(new Error("the network dropped"))
			.mockResolvedValue(theEngagementStartReport());
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{ reportService: aReportService({ getReport }) },
		);

		expect(await screen.findByText(COULD_NOT_LOAD)).toBeVisible();
		expect(screen.queryByRole("region")).toBeNull();

		await userEvent.click(screen.getByRole("button", { name: "Retry" }));

		expect(await thePanel(CYCLE_TIME_PANEL)).toBeVisible();
	});

	// Deleted, or another owner's: either way there is nothing here to show.
	it("says a report that is gone no longer exists and leads back to the list", async () => {
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi.fn().mockRejectedValue(aRefusal(404, "not-found")),
				}),
			},
		);

		expect(await screen.findByText(NO_LONGER_EXISTS)).toBeVisible();
		expect(
			screen.getByRole("link", { name: "Back to Reports" }),
		).toHaveAttribute("href", `/levels/1/units/${LIGHTSPEED.id}/reports`);
		expect(screen.queryByText(COULD_NOT_LOAD)).toBeNull();
	});

	// An instance rolled back from a later version still holds that version's reports.
	it("says a report made by a newer version cannot be shown here and leads back to the list", async () => {
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi
						.fn()
						.mockRejectedValue(aRefusal(422, "template-not-supported")),
				}),
			},
		);

		expect(await screen.findByText(MADE_BY_A_NEWER_VERSION)).toBeVisible();
		expect(
			screen.getByRole("link", { name: "Back to Reports" }),
		).toHaveAttribute("href", `/levels/1/units/${LIGHTSPEED.id}/reports`);
		expect(screen.queryByText(COULD_NOT_LOAD)).toBeNull();
		expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
	});

	it("never lets a late answer for the report opened before land on the one opened now", async () => {
		const first = deferred<IReport>();
		const getReport = vi
			.fn()
			.mockImplementation((_owner, reportId: number) =>
				reportId === ENGAGEMENT_START_ID
					? first.promise
					: Promise.resolve(
							theEngagementStartReport({ id: reportId, name: "Since August" }),
						),
			);
		const { rerenderWith } = renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{ reportService: aReportService({ getReport }) },
		);

		rerenderWith(<ReportView owner={LIGHTSPEED} reportId={43} />);
		await theReportIsReady();
		await act(async () => first.resolve(theEngagementStartReport()));

		expect(screen.getByText("Since August")).toBeVisible();
		expect(screen.queryByText(ENGAGEMENT_START)).toBeNull();
	});

	it("answers a report that is gone at once, asking only once", async () => {
		const getReport = vi.fn().mockRejectedValue(aRefusal(404, "not-found"));
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{ reportService: aReportService({ getReport }), retry: 2 },
		);

		expect(await screen.findByText(NO_LONGER_EXISTS)).toBeVisible();
		expect(getReport).toHaveBeenCalledTimes(1);
	});

	it("asks no more often than the instance's usual retries before saying the report could not be loaded", async () => {
		await onAFakeClock(async () => {
			const getReport = vi
				.fn()
				.mockRejectedValue(new Error("the network dropped"));
			renderWithReports(
				<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
				{ reportService: aReportService({ getReport }), retry: 1 },
			);

			await act(() => vi.advanceTimersByTimeAsync(1000));
			expect(
				await screen.findByText(COULD_NOT_LOAD, undefined, { timeout: 3000 }),
			).toBeVisible();
			expect(getReport).toHaveBeenCalledTimes(2);
		});
	});

	it("says it is busy while the report is on its way, and no longer once it is shown", async () => {
		const held = deferred<IReport>();
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi.fn().mockReturnValue(held.promise),
				}),
			},
		);

		await screen.findByText(LOADING);
		expect(document.querySelector('[aria-busy="true"]')).not.toBeNull();
		expect(
			within(
				screen.getByRole("navigation", { name: "breadcrumb" }),
			).getAllByRole("listitem"),
		).toHaveLength(1);

		await act(async () => held.resolve(theEngagementStartReport()));
		await theReportIsReady();

		expect(document.querySelector("[aria-busy]")).toBeNull();
	});
});

describe("Who may change a report from its page", () => {
	beforeEach(beforeEachReportTest);

	it("offers an admin Edit report and Delete", async () => {
		openTheReport(theEngagementStartReport(), "admin");

		await theReportIsReady();

		expect(screen.getByRole("button", { name: "Edit report" })).toBeEnabled();
		expect(screen.getByRole("button", { name: "Delete" })).toBeEnabled();
	});

	it("offers a reader neither", async () => {
		openTheReport(theEngagementStartReport(), "reader");

		await theReportIsReady();

		expect(screen.queryByRole("button", { name: "Edit report" })).toBeNull();
		expect(screen.queryByRole("button", { name: "Delete" })).toBeNull();
	});

	it("offers an admin neither on a report that is gone", async () => {
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi.fn().mockRejectedValue(aRefusal(404, "not-found")),
				}),
				viewer: "admin",
			},
		);

		expect(await screen.findByText(NO_LONGER_EXISTS)).toBeVisible();
		await act(async () => undefined);

		expect(screen.queryByRole("button", { name: "Edit report" })).toBeNull();
		expect(screen.queryByRole("button", { name: "Delete" })).toBeNull();
	});

	it("offers an admin Delete", async () => {
		openTheReport(theEngagementStartReport(), "admin");

		await theReportIsReady();

		expect(screen.getByRole("button", { name: "Delete" })).toBeEnabled();
	});

	it("offers a reader no Delete", async () => {
		openTheReport(theEngagementStartReport(), "reader");

		await theReportIsReady();

		expect(screen.queryByRole("button", { name: "Delete" })).toBeNull();
	});

	it("deletes the report after asking, warns when its Then cannot be rebuilt, and goes back to the list", async () => {
		const reportService = openTheReport(
			theEngagementStartReport({
				thenAndNow: {
					...theEngagementStartReport().thenAndNow,
					thenRebuildable: false,
				},
			}),
			"admin",
		);
		await theReportIsReady();

		await userEvent.click(screen.getByRole("button", { name: "Delete" }));
		const dialog = await screen.findByRole("dialog");
		expect(dialog).toHaveTextContent(CANNOT_BE_REBUILT);
		await userEvent.click(
			within(dialog).getByRole("button", { name: "Delete" }),
		);

		await waitFor(() =>
			expect(mockNavigate).toHaveBeenCalledWith(
				`/levels/1/units/${LIGHTSPEED.id}/reports`,
			),
		);
		expect(reportService.deleteReport).toHaveBeenCalledWith(
			LIGHTSPEED,
			ENGAGEMENT_START_ID,
		);
		expect(reportUsage).toHaveBeenCalledWith({ name: "ReportDeleted" });
		expect(reportUsage).toHaveBeenCalledTimes(1);
	});

	// Going Back after a delete must not bring the deleted report up as if it were still there.
	it("never shows a deleted report again when it is opened once more", async () => {
		const reportService = aReportService({
			getReport: vi
				.fn()
				.mockResolvedValueOnce(theEngagementStartReport())
				.mockReturnValue(deferred<IReport>().promise),
		});
		const { rerenderWith } = renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{ reportService, viewer: "admin" },
		);
		await theReportIsReady();
		await userEvent.click(screen.getByRole("button", { name: "Delete" }));
		await userEvent.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: "Delete",
			}),
		);
		await waitFor(() => expect(mockNavigate).toHaveBeenCalled());

		rerenderWith(<div />);
		rerenderWith(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
		);

		expect(await screen.findByText(LOADING)).toBeVisible();
		expect(screen.queryByText(ENGAGEMENT_START)).toBeNull();
	});

	// Somebody else got there first: the report is gone either way, but nobody here deleted it.
	it("goes back to the list without reporting a deletion when the report was already deleted", async () => {
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					deleteReport: vi.fn().mockRejectedValue(aRefusal(404, "not-found")),
				}),
				viewer: "admin",
			},
		);
		await theReportIsReady();

		await userEvent.click(screen.getByRole("button", { name: "Delete" }));
		await userEvent.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: "Delete",
			}),
		);

		await waitFor(() =>
			expect(mockNavigate).toHaveBeenCalledWith(
				`/levels/1/units/${LIGHTSPEED.id}/reports`,
			),
		);
		expect(screen.queryByRole("dialog")).toBeNull();
		expect(reportUsage).not.toHaveBeenCalledWith({ name: "ReportDeleted" });
	});
});

describe("What opening a report reports", () => {
	beforeEach(() => {
		beforeEachReportTest();
		vi.useFakeTimers({ shouldAdvanceTime: true });
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	const reportsOfOpening = () =>
		reportUsage.mock.calls.filter(([use]) => use.name === "ReportOpened");

	it("reports one report opened, with its Type, once it has been open for five seconds", async () => {
		openTheReport();
		await theReportIsReady();

		await act(() => vi.advanceTimersByTimeAsync(4_900));
		expect(reportsOfOpening()).toHaveLength(0);

		await act(() => vi.advanceTimersByTimeAsync(200));
		expect(reportsOfOpening()).toEqual([
			[{ name: "ReportOpened", reportTemplate: "ThenAndNow" }],
		]);
	});

	// A glance that leaves at once is not somebody reading the report.
	it("reports nothing for a report left within five seconds", async () => {
		const { unmount } = renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{ reportService: aReportService() },
		);
		await theReportIsReady();

		await act(() => vi.advanceTimersByTimeAsync(3_000));
		unmount();
		await act(() => vi.advanceTimersByTimeAsync(5_000));

		expect(reportsOfOpening()).toHaveLength(0);
	});

	it("reports nothing for a report that could not be loaded", async () => {
		renderWithReports(
			<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
			{
				reportService: aReportService({
					getReport: vi
						.fn()
						.mockRejectedValue(new Error("the network dropped")),
				}),
			},
		);
		await screen.findByText(COULD_NOT_LOAD);

		await act(() => vi.advanceTimersByTimeAsync(10_000));

		expect(reportsOfOpening()).toHaveLength(0);
	});
});
