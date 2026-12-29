import { act, screen, waitFor, within } from "@testing-library/react";
import { type ComponentProps, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	aPrintDialog,
	aPrintFrameBrowser,
	aTerminologyServiceThatCannotReadTheTerms,
	EXPORT_PDF,
	everyPrintFrameIsGone,
	forgetTheBrowser,
	PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
	PDF_EXPORT_STARTED,
	renderTheExportScene,
	reportPathFor,
	theErrorSnackbar,
	theErrorSnackbarIsShown,
	theExportButtonOnceItCanBePressed,
	theFontsHaveLoaded,
	theFramesHavePrinted,
	thePrintFrames,
	theSnackbarsRetry,
} from "../../../tests/ReportPrintTestKit";
import {
	aReportsApi,
	ENGAGEMENT_START,
	ENGAGEMENT_START_ID,
	LIGHTSPEED,
} from "../../../tests/ReportsTestKit";

/**
 * When Export PDF cannot make the PDF. Nothing is printed and the frame goes; the app's error snackbar says so
 * where the reader clicked. A failure that asking again may mend says which part could not be loaded and offers
 * Retry, which prints from a fresh frame without counting a second export. A PDF still not ready after 30 seconds is
 * a failure too, so the spinner never turns forever. What each failure says, whether it offers Retry and when its
 * message goes is shown on the functions that decide it: printPageStateOf, failureLookOf, usePrintOnce and
 * useReportPdfExport, each in its own test.
 */

const { reportUsage, theDocument } = vi.hoisted(() => ({
	reportUsage: vi.fn().mockReturnValue(true),
	theDocument: { breaks: false },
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

// A report that breaks while it is drawn for paper, such as a value no panel expected.
vi.mock("./print/ReportPrintDocument", async (importOriginal) => {
	const actual =
		await importOriginal<typeof import("./print/ReportPrintDocument")>();
	const Drawn = (props: ComponentProps<typeof actual.default>) => {
		if (theDocument.breaks) {
			throw new Error("the report could not be drawn for paper");
		}
		return createElement(actual.default, props);
	};
	return { ...actual, default: Drawn };
});

const THIRTY_SECONDS = 30_000;

/** A style sheet the built app carries in its page's head, which the frame copies. */
const theAppCarriesAStyleSheet = () => {
	const sheet = document.createElement("link");
	sheet.rel = "stylesheet";
	sheet.href = "/assets/index-3f9a1c.css";
	sheet.dataset.carriedByTheApp = "true";
	document.head.append(sheet);
};

const forgetTheAppsStyleSheets = () => {
	for (const sheet of document.head.querySelectorAll(
		"[data-carried-by-the-app]",
	)) {
		sheet.remove();
	}
};

const atTheReport = reportPathFor(LIGHTSPEED, ENGAGEMENT_START_ID);

type Scene = Parameters<typeof renderTheExportScene>[0];

const exportingFromTheReport = async (scene: Partial<Scene> = {}) => {
	const rendered = renderTheExportScene({
		reportsApi: aReportsApi(),
		startAt: atTheReport,
		...scene,
	});
	await rendered.user.click(await theExportButtonOnceItCanBePressed());
	return rendered;
};

const exportsReported = () =>
	reportUsage.mock.calls.filter(([use]) => use.name === PDF_EXPORT_STARTED);

/** Export PDF is back to being a plain button: no spinner, nothing held back. */
const exportPdfIsIdle = async () => {
	const exportPdf = await screen.findByRole("button", { name: EXPORT_PDF });
	await waitFor(() =>
		expect(within(exportPdf).queryByRole("progressbar")).toBeNull(),
	);
	expect(exportPdf).not.toHaveAttribute("aria-busy", "true");
	expect(exportPdf).not.toHaveAttribute("aria-disabled", "true");
};

describe("When Export PDF cannot make the PDF", () => {
	let frames: ReturnType<typeof aPrintFrameBrowser>;

	beforeEach(() => {
		reportUsage.mockClear();
		theFontsHaveLoaded();
		aPrintDialog();
		frames = aPrintFrameBrowser();
	});

	afterEach(() => {
		theDocument.breaks = false;
		forgetTheAppsStyleSheets();
		vi.useRealTimers();
		forgetTheBrowser();
	});

	it(`says part of the page couldn't be loaded, with Retry, when one of the app's style sheets cannot be loaded, prints nothing and gives Export PDF back`, async () => {
		forgetTheBrowser();
		theFontsHaveLoaded();
		frames = aPrintFrameBrowser({ styleSheets: "fail" });
		theAppCarriesAStyleSheet();
		await exportingFromTheReport();

		const snackbar = await theErrorSnackbar();
		expect(snackbar).toHaveTextContent(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED);
		expect(theSnackbarsRetry(snackbar)).not.toBeNull();
		await everyPrintFrameIsGone();
		expect(frames.timesAFramePrinted()).toBe(0);
		await exportPdfIsIdle();
	});

	// The app reads its terms once and never again on its own, so only the export can ask for them a second time.
	// The snackbar goes when Retry is chosen, and a keyboard reader would otherwise be left at the top of the page.
	it(`prints from a fresh frame when Retry asks again for the instance's terms, and gives the keyboard focus back to Export PDF`, async () => {
		const { user } = await exportingFromTheReport({
			terminologyService: aTerminologyServiceThatCannotReadTheTerms({
				untilTheRead: 3,
			}),
		});
		const snackbar = await theErrorSnackbar();
		expect(snackbar).toHaveTextContent(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED);
		await everyPrintFrameIsGone();

		await user.click(theSnackbarsRetry(snackbar) as HTMLElement);

		expect(screen.getByRole("button", { name: EXPORT_PDF })).toHaveFocus();
		await theFramesHavePrinted(frames);
		expect(exportsReported()).toHaveLength(1);
	});

	// The frame cannot be seen, so a style sheet that never arrives would otherwise leave the spinner turning with no word.
	it(`gives up after 30 seconds when one of the app's style sheets never loads into the frame, says so with Retry, prints nothing and gives Export PDF back`, async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		forgetTheBrowser();
		theFontsHaveLoaded();
		frames = aPrintFrameBrowser({ styleSheets: "never settle" });
		theAppCarriesAStyleSheet();
		await exportingFromTheReport({ onFakeTimers: true });
		await waitFor(() => expect(thePrintFrames()).toHaveLength(1));

		await act(async () => {
			await vi.advanceTimersByTimeAsync(THIRTY_SECONDS - 1_000);
		});
		expect(theErrorSnackbarIsShown()).toBe(false);
		await act(async () => {
			await vi.advanceTimersByTimeAsync(1_000);
		});

		const snackbar = await theErrorSnackbar();
		expect(snackbar).toHaveTextContent(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED);
		expect(theSnackbarsRetry(snackbar)).not.toBeNull();
		await everyPrintFrameIsGone();
		expect(frames.timesAFramePrinted()).toBe(0);
		await exportPdfIsIdle();
	});

	// A failure inside the printed copy is the export's alone; the report the reader is looking at stays as it was.
	it(`says part of the page couldn't be loaded, with Retry, when the report breaks while it is drawn for paper, and leaves the report view as it was`, async () => {
		theDocument.breaks = true;
		await exportingFromTheReport();

		const snackbar = await theErrorSnackbar();
		expect(snackbar).toHaveTextContent(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED);
		expect(theSnackbarsRetry(snackbar)).not.toBeNull();
		await everyPrintFrameIsGone();
		expect(frames.timesAFramePrinted()).toBe(0);
		expect(
			screen.queryByText(/this section could not be displayed/i),
		).toBeNull();
		expect(screen.getByText(ENGAGEMENT_START)).toBeVisible();
	});
});
