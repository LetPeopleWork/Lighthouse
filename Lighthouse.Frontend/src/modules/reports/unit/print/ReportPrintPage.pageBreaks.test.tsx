import { screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	aPrintDialog,
	forgetTheBrowser,
	printPathFor,
	renderTheExportScene,
	theFontsHaveLoaded,
	thePrintOnlyDeclarations,
	thePrintPage,
	thePrintPageIsReady,
	theStylesOfThePage,
	whatPrintAsksOf,
} from "../../../../tests/ReportPrintTestKit";
import {
	aReportsApi,
	ENGAGEMENT_START_ID,
	LIGHTSPEED,
	theEngagementStartReport,
} from "../../../../tests/ReportsTestKit";
import { appColors } from "../../../../utils/theme/colors";

/**
 * On paper nothing is cut in two and nothing is wasted. The report is laid out for A4 portrait and still fits US
 * Letter: the summary and each panel stay whole on one page, every panel keeps Then, Now and Change side by side
 * however narrow the paper, the page keeps a margin every printer can reach, and no empty page follows the last
 * one. Where the pages actually break is the browser's to decide and jsdom cannot paginate, so what is pinned here
 * is what the page asks of the browser when it prints.
 */

/** The values that ask for no height of the element's own, so a short report ends where its content ends. */
const NO_HEIGHT_OF_ITS_OWN = ["auto", "0", "0px", "none", "initial", "unset"];

const thePrintedReport = async (reportsApi = aReportsApi()) => {
	renderTheExportScene({
		reportsApi,
		startAt: printPathFor(LIGHTSPEED, ENGAGEMENT_START_ID),
	});
	await thePrintPageIsReady();
};

/** The grid that sets a panel's Then, Now and Change beside each other. */
const theSegmentsOf = (panel: HTMLElement): HTMLElement => {
	const then = panel.querySelector<HTMLElement>('[data-segment="then"]');
	expect(then, "the panel has no Then").not.toBeNull();
	return (then as HTMLElement).parentElement as HTMLElement;
};

/** A colour as the browser writes it back, so a colour asked for as #rrggbb compares with one read off a rule. */
const asTheBrowserReadsIt = (colour: string): string => {
	const sample = document.createElement("span");
	sample.style.color = colour;
	return sample.style.color;
};

/**
 * What a wide screen asks of one property of the element: the last rule for the element under a minimum width that
 * names the property, or else what the element asks on any screen. jsdom applies no such rule when it computes a style.
 */
const whatAWideScreenAsksOf = (element: Element, property: string): string => {
	const asked = Array.from(document.styleSheets)
		.flatMap((sheet) => Array.from(sheet.cssRules))
		.flatMap((rule) =>
			rule instanceof CSSMediaRule && /min-width/.test(rule.media.mediaText)
				? Array.from(rule.cssRules).filter(
						(inner): inner is CSSStyleRule => inner instanceof CSSStyleRule,
					)
				: [],
		)
		.filter((rule) => element.matches(rule.selectorText))
		.map((rule) => rule.style.getPropertyValue(property).trim())
		.filter((value) => value !== "");
	return (
		asked.at(-1) ?? getComputedStyle(element).getPropertyValue(property).trim()
	);
};

const thePageRule = (): string => {
	const rule = /@page\s*\{([^}]*)\}/.exec(theStylesOfThePage());
	expect(rule, "the page asks nothing of the printed page").not.toBeNull();
	return (rule as RegExpExecArray)[1];
};

describe("The printed report is never cut in two", () => {
	beforeEach(() => {
		theFontsHaveLoaded();
		aPrintDialog();
	});

	afterEach(forgetTheBrowser);

	it(`keeps the summary and every panel whole on one page`, async () => {
		await thePrintedReport();

		const summary = document.querySelector("[data-report-summary]");
		expect(summary).not.toBeNull();
		expect(whatPrintAsksOf(summary as Element, "break-inside")).toBe("avoid");
		const panels = screen.getAllByRole("region");
		expect(panels).toHaveLength(4);
		for (const panel of panels) {
			expect(whatPrintAsksOf(panel, "break-inside")).toBe("avoid");
		}
	});

	it("keeps the heading of the notes on the page of the first note, and breaks an address too long for the paper", async () => {
		const address = `https://example.com/${"a".repeat(200)}`;
		await thePrintedReport(
			aReportsApi({
				getReport: vi
					.fn()
					.mockResolvedValue(
						theEngagementStartReport({ notesInPdf: "WITHOUT_NAMES" }),
					),
				getNotes: vi.fn().mockResolvedValue([
					{
						id: 1,
						text: address,
						createdOn: "2026-10-02",
						lastEditedOn: null,
						authorDisplayName: null,
						canModify: false,
					},
				]),
			}),
		);

		const heading = screen.getByRole("heading", { name: "Notes" })
			.parentElement as HTMLElement;
		expect(whatPrintAsksOf(heading, "break-inside")).toBe("avoid");
		expect(whatPrintAsksOf(heading, "break-after")).toBe("avoid");
		expect(whatPrintAsksOf(screen.getByText(address), "overflow-wrap")).toBe(
			"anywhere",
		);
	});

	// The screen stacks the three columns below its breakpoint, and A4 portrait is narrower than that breakpoint.
	it(`keeps Then, Now and Change side by side in every panel, however narrow the paper`, async () => {
		await thePrintedReport();

		const panels = screen.getAllByRole("region");
		expect(panels).toHaveLength(4);
		for (const panel of panels) {
			const segments = theSegmentsOf(panel);
			expect(
				Array.from(segments.children).map(
					(segment) => (segment as HTMLElement).dataset.segment,
				),
			).toEqual(["then", "now", "change"]);
			expect(
				whatPrintAsksOf(segments, "grid-template-columns"),
				"a panel stacks its columns on paper",
			).toMatch(/^repeat\(3,/);
		}
	});

	// A line in the text's own colour reads as a heavy black rule between the columns rather than a quiet divider.
	it(`sets Now and Change off from the column before by a line in the theme's divider colour, on a wide screen and on paper`, async () => {
		await thePrintedReport();

		const divider = asTheBrowserReadsIt(appColors.light.divider);
		const setOff = Array.from(
			document.querySelectorAll<HTMLElement>(
				'[data-segment="now"], [data-segment="change"]',
			),
		);
		expect(setOff.length).toBeGreaterThan(0);
		for (const column of setOff) {
			expect(whatPrintAsksOf(column, "border-left-color")).toBe(divider);
			expect(whatAWideScreenAsksOf(column, "border-left-color")).toBe(divider);
		}
	});

	// A paper size of the page's own would override the reader's A4 or Letter choice in the print dialog.
	it(`asks for a 12 mm margin on every printed page and leaves the paper size to the reader`, async () => {
		await thePrintedReport();

		const pageRule = thePageRule();
		expect(pageRule).toMatch(/margin:\s*12mm/);
		expect(pageRule).not.toMatch(/size:/);
	});

	// On screen the page fills the window; on paper that height spills over onto a last page holding nothing.
	it(`prints no empty page after the report`, async () => {
		await thePrintedReport();

		expect(NO_HEIGHT_OF_ITS_OWN).toContain(
			whatPrintAsksOf(thePrintPage(), "min-height"),
		);
		expect(thePrintOnlyDeclarations()).not.toMatch(/\d+(\.\d+)?[dls]?vh\b/);
	});
});
