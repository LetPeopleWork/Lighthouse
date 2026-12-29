import { act, screen, waitFor, within } from "@testing-library/react";
import {
	afterEach,
	beforeAll,
	beforeEach,
	describe,
	expect,
	it,
	vi,
} from "vitest";
import {
	aServerWith,
	everythingElseHasArrived,
	ITS_PRINT_PAGE,
	isInDarkInk,
	openTheAppAt,
	pickTheRowOf,
	THE_METRICS_REPORT,
	THE_REPORT_ITSELF,
	THE_REPORTS_LIST,
	THE_REPORTS_PAGE,
	THE_THEN_AND_NOW_REPORT,
	theBarsDrawn,
	theBoxOf,
	thePaperAskedFor,
	theReaderLikesThingsToMove,
	theSectionsOf,
	theSheetsOf,
	theUsageNoted,
} from "../../../../tests/PrintedMetricsReportKit";
import {
	aPrintFrameBrowser,
	everyPrintFrameIsGone,
	exportAsPdfLabelOf,
	forgetTheBrowser,
	renderReadiness,
	theCodeOfThePrintPagesIsLoaded,
	theErrorSnackbar,
	theErrorSnackbarIsShown,
	theExportButtonOnceItCanBePressed,
	theFontsHaveLoaded,
	theFramesHavePrinted,
	theFramesPage,
	thePrintFrames,
	thePrintPage,
	thePrintPageIsReady,
	theSnackbarsRetry,
} from "../../../../tests/ReportPrintTestKit";

/**
 * A metrics report exported as PDF, from the button to the print dialog. Its charts ask the server anew, and the dialog opens
 * once, after the last answer; or no PDF is made, and the reader is told which charts could not be loaded. Where a browser
 * breaks a sheet that runs over is seen on real paper only.
 */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const COMPLETED = "Work Items Completed";
const DISTRIBUTION = "Work Distribution";

const THIS_MORNING = new Date(2026, 9, 2, 9, 5);
const NOW = new Date(2026, 9, 2, 9, 15);

const THE_REPORTS_LINE =
	"Team Checkout Are we predictable? Last 10 days, 21 Sep to 30 Sep 2026 Produced 2 Oct 2026, 09:15";

const THE_NOTES =
	"Notes The backlog is empty. 2026-10-01 · Ada Lovelace Two people were away. 2026-10-01 · Ada Lovelace";

const AN_EXPORT_OF_A_METRICS_REPORT = {
	name: "ReportPdfExportStarted",
	reportTemplate: "Metrics",
};

const A_BARE_ID = /PAY-\d/;

const pressExportInTheList = async (
	reader: Awaited<ReturnType<typeof openTheAppAt>>,
) =>
	reader.click(
		await screen.findByRole("button", {
			name: exportAsPdfLabelOf(THE_METRICS_REPORT),
		}),
	);

describe("A metrics report as PDF", () => {
	let frames: ReturnType<typeof aPrintFrameBrowser>;

	beforeAll(theCodeOfThePrintPagesIsLoaded);

	beforeEach(() => {
		vi.useFakeTimers({ toFake: ["Date"], now: THIS_MORNING });
		network.mockReset();
		theFontsHaveLoaded();
		frames = aPrintFrameBrowser();
		theUsageNoted();
	});

	afterEach(() => {
		vi.useRealTimers();
		forgetTheBrowser();
	});

	it("has its charts one after the other in the report's order and then the notes, none on a sheet of its own, all as the server answers now and not as the page still shows them", async () => {
		const server = aServerWith(network, {
			charts: ["work-distribution", "throughput"],
			notesInPdf: "WITH_NAMES",
		});
		const reader = await openTheAppAt(THE_REPORT_ITSELF);
		await screen.findByText("Payments");
		await screen.findByText("Total: 1 Work Items");
		theUsageNoted();
		vi.setSystemTime(NOW);
		server.getsNewData();
		const askedForTheScreen = {
			settings: server.timesAsked("the settings of the unit"),
			names: server.timesAsked("the names of the parents"),
		};
		const theSettingsArrive = server.holdsBack("the settings of the unit");

		await reader.click(await theExportButtonOnceItCanBePressed());

		await waitFor(() =>
			expect(server.timesAsked("the settings of the unit")).toBeGreaterThan(
				askedForTheScreen.settings,
			),
		);
		await everythingElseHasArrived();
		expect(frames.timesAFramePrinted()).toBe(0);
		const theNamesArrive = server.holdsBack("the names of the parents");
		theSettingsArrive();
		await waitFor(() =>
			expect(server.timesAsked("the names of the parents")).toBeGreaterThan(
				askedForTheScreen.names,
			),
		);
		await everythingElseHasArrived();
		expect(frames.timesAFramePrinted()).toBe(0);
		theNamesArrive();
		await theFramesHavePrinted(frames);

		const paper = theFramesPage();
		const sheets = theSheetsOf(paper);
		const sections = theSectionsOf(paper);
		expect(sections).toHaveLength(2);
		expect(sheets).toEqual([
			{
				line: THE_REPORTS_LINE,
				text: [THE_METRICS_REPORT, ...sections, THE_NOTES].join(" "),
			},
		]);
		const [first, second] = sections;
		expect(first).toMatch(/^Work Distribution /);
		expect(first).toContain("Card payments 87.5% 7");
		expect(first).not.toMatch(A_BARE_ID);
		expect(first).not.toContain(COMPLETED);
		expect(second).toMatch(/^Work Items Completed Total: 3 Work Items /);
		expect(second).not.toContain(DISTRIBUTION);
		for (const title of [DISTRIBUTION, COMPLETED]) {
			expect(theBoxOf(paper, title)).toEqual({
				holdsTheChart: true,
				height: "100mm",
			});
			expect(isInDarkInk(paper, title)).toBe(true);
		}
		expect(thePaperAskedFor(paper)).toEqual(["{margin:12mm;}"]);
		await everythingElseHasArrived();
		expect(frames.timesAFramePrinted()).toBe(1);
		expect(theUsageNoted()).toEqual([AN_EXPORT_OF_A_METRICS_REPORT]);
	});

	it("is not made when one chart fails and another never answers: both are named once the time for three charts is up, and Retry asks again", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true, now: NOW });
		const server = aServerWith(network, {
			charts: ["throughput", "work-distribution", "work-in-progress-over-time"],
		});
		server.cannotAnswer("the items completed");
		server.holdsBack("the items in progress over time");
		const reader = await openTheAppAt(THE_REPORTS_LIST);

		await pressExportInTheList(reader);

		await waitFor(() => expect(thePrintFrames()).toHaveLength(1));
		await act(() => vi.advanceTimersByTimeAsync(31_200));
		expect(theErrorSnackbarIsShown()).toBe(false);
		await act(() => vi.advanceTimersByTimeAsync(2_500));
		const message = await theErrorSnackbar();
		expect(message).toHaveTextContent(
			/^Work Items Completed\b.*\bWork Items In Progress Over Time could not be loaded, so no PDF was made\./,
		);
		expect(message).not.toHaveTextContent(DISTRIBUTION);
		await everyPrintFrameIsGone();
		expect(frames.timesAFramePrinted()).toBe(0);

		server.answersAgain();
		server.getsNewData();
		await reader.click(theSnackbarsRetry(message) as HTMLElement);

		await theFramesHavePrinted(frames);
		const sections = theSectionsOf(theFramesPage());
		expect(sections).toHaveLength(3);
		expect(sections[0]).toContain("Total: 3 Work Items");
		expect(sections[1]).toContain("Card payments 87.5% 7");
		expect(sections[2]).toMatch(/^Work Items In Progress Over Time /);
		expect(theUsageNoted()).toEqual([AN_EXPORT_OF_A_METRICS_REPORT]);
	});

	it("is not made of charts that lack what the screen can do without: their risk, their blackout days or the names of their parents", async () => {
		const server = aServerWith(network, {
			charts: [
				"work-item-aging",
				"cycle-time-scatterplot",
				"work-distribution",
			],
		});
		server.cannotAnswer(
			"the risk of the items in progress",
			"the blackout periods",
			"the names of the parents",
		);
		const reader = await openTheAppAt(THE_REPORTS_LIST);

		await pressExportInTheList(reader);

		const message = await theErrorSnackbar();
		expect(message).toHaveTextContent(
			/^Work Item Aging\b.*\bCycle Time Scatterplot\b.*\bWork Distribution could not be loaded, so no PDF was made\./,
		);
		await everyPrintFrameIsGone();
		expect(frames.timesAFramePrinted()).toBe(0);

		server.answersAgain();
		await reader.click(theSnackbarsRetry(message) as HTMLElement);

		await theFramesHavePrinted(frames);
		const sections = theSectionsOf(theFramesPage());
		expect(sections).toHaveLength(3);
		expect(sections[2]).toContain("Payments");
		expect(sections[2]).not.toMatch(A_BARE_ID);
	});

	it("goes with a Then & Now report into one PDF, fully drawn at once and without a chart only a later version knows, and leaves the sheets of the other as they are alone", async () => {
		theReaderLikesThingsToMove();
		aServerWith(network, {
			charts: ["throughput", "a-chart-of-a-later-version", "throughput"],
		});
		const reader = await openTheAppAt(THE_REPORTS_PAGE);
		await pickTheRowOf(reader, THE_THEN_AND_NOW_REPORT);
		await reader.click(screen.getByRole("button", { name: "Export PDF (1)" }));
		await theFramesHavePrinted(frames);
		const alone = theSheetsOf(theFramesPage());
		expect(alone[0].line).toContain("Then 1 Jun – 30 Jun 2026");
		await frames.closeTheDialog();
		await everyPrintFrameIsGone();
		await pickTheRowOf(reader, THE_METRICS_REPORT);

		await reader.click(screen.getByRole("button", { name: "Export PDF (2)" }));

		await theFramesHavePrinted(frames, 2);
		expect(theBarsDrawn(theFramesPage())).toEqual([1, 1]);
		const [metricsReport, ...theOther] = theSheetsOf(theFramesPage());
		expect(theOther).toEqual(alone);
		const itsCharts = theSectionsOf(theFramesPage());
		expect(itsCharts).toHaveLength(2);
		for (const chart of itsCharts) {
			expect(chart).toMatch(/^Work Items Completed (2 )?Total: /);
		}
		expect(metricsReport.text).toBe(
			[THE_METRICS_REPORT, ...itsCharts].join(" "),
		);
		expect(metricsReport.line).toMatch(
			/^Team Checkout Are we predictable\? Last 10 days,/,
		);
	});

	it("is not made of a selection when one chart fails: the dialog names that chart, and Retry asks again and prints once", async () => {
		const server = aServerWith(network, {
			charts: ["throughput", "work-distribution"],
		});
		server.cannotAnswer("the items completed");
		const reader = await openTheAppAt(THE_REPORTS_PAGE);
		await pickTheRowOf(reader, THE_THEN_AND_NOW_REPORT);
		await pickTheRowOf(reader, THE_METRICS_REPORT);

		await reader.click(screen.getByRole("button", { name: "Export PDF (2)" }));

		const dialog = await screen.findByRole("dialog", {
			name: "No PDF was made",
		});
		expect(dialog).toHaveTextContent(
			"Work Items Completed could not be loaded, so no PDF was made.",
		);
		expect(dialog).not.toHaveTextContent(DISTRIBUTION);
		expect(
			within(dialog)
				.getAllByRole("button")
				.map((button) => button.textContent),
		).toEqual(["Cancel", "Retry"]);
		await everyPrintFrameIsGone();
		expect(frames.timesAFramePrinted()).toBe(0);

		server.answersAgain();
		await reader.click(within(dialog).getByRole("button", { name: "Retry" }));

		await theFramesHavePrinted(frames);
		expect(theSheetsOf(theFramesPage())).toHaveLength(2);
		expect(theSectionsOf(theFramesPage())).toHaveLength(2);
		await everythingElseHasArrived();
		expect(frames.timesAFramePrinted()).toBe(1);
	});

	it("opened by its address names the chart that failed, and Retry asks only for that one again", async () => {
		const server = aServerWith(network, {
			charts: ["throughput", "work-distribution"],
		});
		server.cannotAnswer("the items completed");
		const reader = await openTheAppAt(ITS_PRINT_PAGE);

		expect(
			await screen.findByText(
				"Work Items Completed could not be loaded, so no PDF was made.",
			),
		).toBeVisible();
		expect(renderReadiness()).toBe("false");
		server.answersAgain();
		await reader.click(screen.getByRole("button", { name: "Retry" }));

		await thePrintPageIsReady();
		expect(server.timesAsked("the items completed")).toBe(2);
		expect(server.timesAsked("the closed items")).toBe(1);
		expect(theSectionsOf(thePrintPage())).toHaveLength(2);
	});
});
