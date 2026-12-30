import { hexToRgb } from "@mui/material/styles";
import { screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { deferred } from "../../../../tests/HeldMetricsService";
import {
	aMomentLater,
	aPrintDialog,
	aTerminologyServiceAnswering,
	aTerminologyServiceThatCannotReadTheTerms,
	aUnitServiceThatCannotReadTheName,
	BACK_TO_REPORT,
	BACK_TO_REPORTS,
	BRANDING,
	EXPORTED_AT,
	forgetTheBrowser,
	lightspeed,
	openingThePrintPageDirectly,
	PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
	PREPARING,
	renderReadiness,
	reportsPathFor,
	THE_REPORT_COULD_NOT_BE_LOADED,
	theBackControl,
	theFontsHaveLoaded,
	thePrintPage,
	thePrintPageIsReady,
	theStylesOfThePage,
	theTermsAnswer,
	whatThisEntryCarries,
	whereTheReaderIs,
} from "../../../../tests/ReportPrintTestKit";
import {
	aReportsApi,
	defaultTerms,
	ENGAGEMENT_START,
	LIGHTSPEED,
	readingOf,
	theEngagementStartReport,
} from "../../../../tests/ReportsTestKit";
import { lightTheme } from "../../../../utils/theme/appThemes";

/**
 * The print page of a report, opened from its address: the report drawn for paper and nothing else, as a pasted
 * link, the end-to-end PDF check and a later server renderer open it. It reads the report afresh, says it is
 * preparing until everything it prints is in - the report, the owner's name, the instance's terms, the fonts and
 * the Lighthouse mark - and says when it is ready, but it never asks for the print dialog itself: Export PDF
 * prints from a hidden frame on the reader's own page. A report that cannot be read makes no PDF and says so, and
 * the page's one way on is "‹ Back to Reports". What the page waits for, what a failure says and which answer is fresh
 * enough to print is shown on the functions that decide it: printPageStateOf, failureLookOf, useLoadedOnceDrawn,
 * useOwnerName and freshAnswerOf, each in its own test.
 */

const { reportUsage } = vi.hoisted(() => ({
	reportUsage: vi.fn().mockReturnValue(true),
}));

vi.mock(
	"../../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => reportUsage,
	}),
);

const atTheList = reportsPathFor(LIGHTSPEED);

const LIGHT_INK = hexToRgb(lightTheme.palette.text.primary);
const WHITE = "rgb(255, 255, 255)";

/** The page's own words, read in the order a reader meets them. */
const thePrintedLines = (): string[] =>
	Array.from(
		thePrintPage().querySelectorAll<HTMLElement>(
			"h1, h2, h3, p, [data-print-line]",
		),
	)
		.map(readingOf)
		.filter((line) => line.length > 0);

describe("The print page gets ready", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		theFontsHaveLoaded();
	});

	afterEach(forgetTheBrowser);

	it("says it is preparing the PDF, under a spinner, and is not ready, while the report is on its way", async () => {
		aPrintDialog();
		openingThePrintPageDirectly({
			reportsApi: aReportsApi({
				getReport: vi.fn().mockReturnValue(deferred<never>().promise),
			}),
		});

		expect(await screen.findByText(PREPARING)).toBeVisible();
		expect(screen.getByRole("progressbar")).toBeVisible();
		expect(renderReadiness()).toBe("false");
	});

	it("is still preparing, and not ready, while the instance's terms have not arrived", async () => {
		aPrintDialog();
		openingThePrintPageDirectly({
			terminologyService: aTerminologyServiceAnswering(
				deferred<never>().promise,
			),
		});

		// The print route loads lazily, so the page may not be drawn yet when the render returns.
		await waitFor(() => thePrintPage());
		await aMomentLater();

		// Once the report is drawn in its own faces it waits dimmed under the spinner, without the words.
		expect(screen.getByRole("progressbar")).toBeVisible();
		expect(renderReadiness()).toBe("false");
	});

	// Asked before the document is drawn, the browser would only fetch the faces it already needs for the spinner.
	it("asks for the Lighthouse typeface, its headings' weight included, only once the report is drawn", async () => {
		aPrintDialog();
		const fonts = theFontsHaveLoaded();

		openingThePrintPageDirectly();
		await thePrintPageIsReady();

		expect(fonts.fonts().length).toBeGreaterThan(0);
		for (const font of fonts.fonts()) {
			expect(font).toMatch(/Quicksand/);
		}
		expect(fonts.fonts().some((font) => /\b700\b/.test(font))).toBe(true);
		expect(fonts.askedBeforeTheReportWasDrawn()).toBe(false);
	});
});

describe("The print page never prints by itself", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		theFontsHaveLoaded();
	});

	afterEach(forgetTheBrowser);

	// Nothing sends a reader here any more, so the page knows no report view to return to; the list is its one way on.
	// A history entry an older Lighthouse left behind, reached by a reload or Forward, still asks for nothing.
	it(`shows the report but never opens the print dialog, and offers only "‹ Back to Reports", a plain link that carries nothing, whatever its history entry says`, async () => {
		const dialog = aPrintDialog();
		const { user } = openingThePrintPageDirectly({
			startState: { printWhenReady: true, from: "report" },
		});
		await thePrintPageIsReady();
		await aMomentLater();
		expect(dialog.timesOpened()).toBe(0);
		expect(
			screen.getByRole("heading", { name: ENGAGEMENT_START }),
		).toBeVisible();

		expect(screen.queryByText(BACK_TO_REPORT)).toBeNull();
		const back = theBackControl() as HTMLElement;
		expect(readingOf(back)).toBe(BACK_TO_REPORTS);
		expect(back.tagName).toBe("A");
		await user.click(back);

		await waitFor(() => expect(whereTheReaderIs().path).toBe(atTheList));
		expect(whatThisEntryCarries()).toBeNull();
	});
});

describe("A report the print page cannot read", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		theFontsHaveLoaded();
	});

	afterEach(forgetTheBrowser);

	// The page must not go on saying it failed, nor offer Retry a second time, while the answer to Retry is on its way.
	it(`shows that it is preparing the PDF, with no Retry, while Retry reads the report again`, async () => {
		const dialog = aPrintDialog();
		const theRetriedRead =
			deferred<ReturnType<typeof theEngagementStartReport>>();
		const getReport = vi
			.fn()
			.mockRejectedValueOnce(new Error("the network dropped"))
			.mockReturnValueOnce(theRetriedRead.promise);
		const reportsApi = aReportsApi({ getReport });
		const { user } = openingThePrintPageDirectly({ reportsApi });
		expect(
			await screen.findByText(THE_REPORT_COULD_NOT_BE_LOADED),
		).toBeVisible();
		expect(theBackControl()).toHaveAttribute("href", atTheList);
		expect(renderReadiness()).toBe("false");
		await user.click(screen.getByRole("button", { name: "Retry" }));

		expect(await screen.findByText(PREPARING)).toBeVisible();
		expect(screen.getByRole("progressbar")).toBeVisible();
		expect(screen.queryByText(THE_REPORT_COULD_NOT_BE_LOADED)).toBeNull();
		expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
		expect(renderReadiness()).toBe("false");

		await actAndSettle(() => {
			theRetriedRead.resolve(theEngagementStartReport());
		});
		await thePrintPageIsReady();
		await aMomentLater();
		expect(getReport).toHaveBeenCalledTimes(2);
		expect(reportsApi.getNotes).not.toHaveBeenCalled();
		expect(dialog.timesOpened()).toBe(0);
	});

	it("says part of the page could not be loaded when the owner's name and the instance's terms cannot be read, and Retry reads both again and gets the page ready", async () => {
		aPrintDialog();
		const unitService = aUnitServiceThatCannotReadTheName();
		const terminologyService = aTerminologyServiceThatCannotReadTheTerms({
			untilTheRead: 2,
		});
		const { user } = openingThePrintPageDirectly({
			unitService,
			terminologyService,
		});
		expect(
			await screen.findByText(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED),
		).toBeVisible();
		expect(renderReadiness()).toBe("false");
		// The message is there from the first failure on, and Retry asks again only for what has failed by then.
		await waitFor(() =>
			expect(
				[unitService.getUnit, terminologyService.getAllTerminology].map(
					(read) => vi.mocked(read).mock.settledResults.at(0)?.type,
				),
			).toEqual(["rejected", "rejected"]),
		);

		vi.mocked(unitService.getUnit).mockResolvedValue(lightspeed());
		await user.click(screen.getByRole("button", { name: "Retry" }));

		await thePrintPageIsReady();
		expect(screen.queryByText(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED)).toBeNull();
	});
});

describe("What the print page prints", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		theFontsHaveLoaded();
		aPrintDialog();
		vi.useFakeTimers({ toFake: ["Date"] });
		vi.setSystemTime(EXPORTED_AT);
	});

	afterEach(() => {
		vi.useRealTimers();
		forgetTheBrowser();
		document.title = "";
	});

	// The browser offers the page's title as the PDF's file name.
	it('is named after the report and its owner, shows nothing of the app around the report, and ends with the Lighthouse mark and "Made with Lighthouse by LetPeopleWork", after the last panel', async () => {
		openingThePrintPageDirectly();
		await thePrintPageIsReady();

		expect(document.title).toBe(`${ENGAGEMENT_START} — Team Lightspeed`);
		expect(screen.queryByRole("button")).toBeNull();
		expect(screen.queryByRole("tablist")).toBeNull();
		expect(screen.queryByRole("navigation")).toBeNull();

		const branding = screen.getByText(BRANDING);
		const panels = screen.getAllByRole("region");
		const lastPanel = panels.at(-1) ?? branding;
		expect(
			lastPanel.compareDocumentPosition(branding) &
				Node.DOCUMENT_POSITION_FOLLOWING,
		).toBeTruthy();
		const footer = branding.parentElement as HTMLElement;
		expect(
			within(footer).getByRole("img", { name: /Lighthouse/ }),
		).toBeVisible();
	});

	// A panel's title is the instance's term alone, as on screen.
	it("prints the instance's own words for the owner and the metrics", async () => {
		openingThePrintPageDirectly({
			terminologyService: aTerminologyServiceAnswering(
				Promise.resolve(
					theTermsAnswer({
						...defaultTerms,
						[TERMINOLOGY_KEYS.TEAM]: "Squad",
						[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
					}),
				),
			),
		});
		await thePrintPageIsReady();

		const lines = thePrintedLines();
		expect(lines).toContain("Squad Lightspeed");
		expect(lines).not.toContain("Team Lightspeed");
		expect(screen.getByRole("region", { name: "Lead Time" })).toBeVisible();
		expect(screen.queryByRole("region", { name: "Cycle Time" })).toBeNull();
		expect(document.title).toBe(`${ENGAGEMENT_START} — Squad Lightspeed`);
	});

	// Paper is white whatever the reader's screen is, so the page paints its own light ground and ink.
	it("prints dark ink on its own white ground, the whole page high, even when the reader's screen is dark", async () => {
		openingThePrintPageDirectly({ readersTheme: "dark" });
		await thePrintPageIsReady();

		const page = thePrintPage();
		expect(getComputedStyle(page).backgroundColor).toBe(WHITE);
		expect(getComputedStyle(page).color).toBe(LIGHT_INK);
		expect(
			getComputedStyle(screen.getByRole("heading", { level: 1 })).color,
		).toBe(LIGHT_INK);
		// jsdom resolves a viewport height to pixels, so the whole window's height is what a full-height page reads.
		expect(getComputedStyle(page).minHeight).toBe(
			`${globalThis.innerHeight}px`,
		);
		expect(theStylesOfThePage()).toMatch(/color-scheme:\s*light/);
	});
});
