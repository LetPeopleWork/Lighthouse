import type { Locator, Page } from "@playwright/test";

const PRINTS_SEEN = "__lighthousePrints";

/** How often the print dialog was asked for, on the tab's own page and on a frame inside it. */
interface PrintsSeen {
	page: number;
	frame: number;
}

/** A label under a chart, with where it begins and ends across the page. */
interface LabelOnPaper {
	readonly text: string;
	readonly left: number;
	readonly right: number;
}

const TYPEFACE_AT_READY = "__lighthouseTypefaceAtReady";

/** A4's width less the page's 12 mm margin on each side, in the browser's pixels of 96 to the inch: 186 mm. */
const A4_PRINTABLE_WIDTH = 703;

/**
 * A report's print page, opened by its address, as a pasted link and a later server renderer open it; Export PDF
 * prints from a hidden frame on the reader's own page instead and never comes here. It is ready once the page says
 * everything it prints is in; waiting for mere visibility would accept the "Preparing the PDF…" look. The
 * browser's print dialog is stood in for before a page loads, on the tab's page and on every frame in it, so a test
 * can count which of them asked for it.
 */
export class ReportPrintPage {
	constructor(private readonly page: Page) {}

	/**
	 * Replaces the print dialog in the page already open, in every page this tab loads from now on and in every frame
	 * those pages make; call before Export PDF. Moving between pages of the app loads nothing, so the open page needs
	 * it too. Each stand-in counts on the tab's own page whether the page itself or a frame inside it asked.
	 */
	static async standInForThePrintDialog(page: Page): Promise<void> {
		const standIn = (seen: string) => {
			const theTabsPage = (globalThis.top ?? globalThis) as unknown as Record<
				string,
				{ page: number; frame: number }
			>;
			theTabsPage[seen] ??= { page: 0, frame: 0 };
			const asker = globalThis.self === globalThis.top ? "page" : "frame";
			globalThis.print = () => {
				theTabsPage[seen][asker] += 1;
			};
		};
		await page.addInitScript(standIn, PRINTS_SEEN);
		await page.evaluate(standIn, PRINTS_SEEN);
	}

	/** How often the tab's page, and a frame inside it, asked for the print dialog since it was stood in for. */
	static async printsSeen(page: Page): Promise<PrintsSeen> {
		return page.evaluate(
			(seen) =>
				(globalThis as unknown as Record<string, PrintsSeen>)[seen] ?? {
					page: 0,
					frame: 0,
				},
			PRINTS_SEEN,
		);
	}

	/**
	 * Opens the print page by its address, in a page of its own, so nothing the report view already fetched is in it.
	 * A print page opened by its address never prints.
	 */
	static async openByItsAddress(
		page: Page,
		reportAddress: string,
	): Promise<ReportPrintPage> {
		const report = new URL(reportAddress);
		await page.goto(`${report.origin}/print${report.pathname}`);
		return new ReportPrintPage(page).waitUntilReady();
	}

	/**
	 * Keeps back the part of the Lighthouse typeface that draws Central European letters (Ł, ő, ş) for a few
	 * seconds each time a page asks for it, as a slow connection would.
	 */
	static async holdBackTheTypefacesCentralEuropeanLetters(
		page: Page,
	): Promise<void> {
		await page.route("**/quicksand-latin-ext-*.woff2", async (route) => {
			await new Promise((held) => setTimeout(held, 3000));
			await route.continue();
		});
	}

	/**
	 * Notes, the moment a page this tab loads from now on says it is ready, whether the Lighthouse typeface could
	 * already draw every letter on it. Call before the page loads.
	 */
	static async watchTheTypefaceWhenThePageSaysReady(page: Page): Promise<void> {
		await page.addInitScript((seen: string) => {
			const record = globalThis as unknown as Record<string, unknown>;
			const observer = new MutationObserver(() => {
				if (document.querySelector('[data-render-ready="true"]') === null) {
					return;
				}
				record[seen] = document.fonts.check(
					'400 1em "Quicksand Variable"',
					document.body.innerText,
				);
				observer.disconnect();
			});
			observer.observe(document, {
				subtree: true,
				childList: true,
				attributes: true,
				attributeFilter: ["data-render-ready"],
			});
		}, TYPEFACE_AT_READY);
	}

	get ready(): Locator {
		return this.page.locator('[data-render-ready="true"]');
	}

	async waitUntilReady(): Promise<ReportPrintPage> {
		await this.ready.waitFor();
		return this;
	}

	/** The report's name, the page's one top-level heading. */
	get title(): Locator {
		return this.page.getByRole("heading", { level: 1 });
	}

	/**
	 * The header line naming who the report is about: the owner's kind, in the instance's own word for it,
	 * then the owner's name. A demo Team called "Team Lightspeed" therefore reads "Team Team Lightspeed".
	 */
	owner(ownerName: string): Locator {
		const escaped = ownerName.replaceAll(
			/[.*+?^${}()|[\]\\]/g,
			String.raw`\$&`,
		);
		return this.page
			.getByRole("banner")
			.getByText(new RegExp(String.raw`^\S.* ${escaped}$`));
	}

	/** How often this page itself asked for the print dialog; opened by its address, it never should. */
	async timesThePrintDialogOpened(): Promise<number> {
		return (await ReportPrintPage.printsSeen(this.page)).page;
	}

	/**
	 * Whether anything on the page, laid out for paper, reaches past the page's right edge. The browser then shrinks
	 * the whole report to fit, so its text prints small and the sheet comes out part empty. Measured as wide as
	 * A4 leaves room for: on the test's wide window, a page far too wide for paper still fits.
	 */
	async reachesPastThePageEdgeInPrint(): Promise<boolean> {
		return this.laidOutForPaper(() =>
			this.page.evaluate(
				() =>
					document.documentElement.scrollWidth >
					document.documentElement.clientWidth,
			),
		);
	}

	/**
	 * What a reader of the paper misses: the start of the text of every box that hides or would scroll part of what it
	 * holds, and of every part kept whole on a page that holds more than fits it.
	 */
	async cutOffInPrint(): Promise<string[]> {
		return this.laidOutForPaper(() =>
			this.page.evaluate(() => {
				const holdsMoreThanItShows = (box: HTMLElement) =>
					box.scrollHeight > box.clientHeight + 1 ||
					box.scrollWidth > box.clientWidth + 1;
				// Text for screen readers alone stands in a box of one pixel.
				const isDrawn = (box: HTMLElement) =>
					box.clientHeight > 1 && box.clientWidth > 1;
				// Over each chart lies an empty layer for screen readers that hides what it holds on purpose.
				const holdsSomethingToSee = (box: HTMLElement) =>
					box.innerText.trim() !== "" ||
					box.querySelector("svg, img, canvas") !== null;
				const mustShowAll = (box: HTMLElement) => {
					const { overflowX, overflowY, breakInside, display } =
						getComputedStyle(box);
					const isKeptWhole =
						breakInside === "avoid" && !display.startsWith("table");
					return (
						isKeptWhole || overflowX !== "visible" || overflowY !== "visible"
					);
				};
				const boxes = document.querySelectorAll<HTMLElement>(
					'[data-render-ready="true"] *',
				);
				return Array.from(boxes)
					.filter(
						(box) =>
							box instanceof HTMLElement &&
							isDrawn(box) &&
							holdsSomethingToSee(box) &&
							mustShowAll(box) &&
							holdsMoreThanItShows(box),
					)
					.map((box) => box.innerText.slice(0, 40));
			}),
		);
	}

	/** The labels under the charts, one list for each chart that has any, each with where it begins and ends. */
	async labelsUnderTheChartsInPrint(): Promise<LabelOnPaper[][]> {
		return this.laidOutForPaper(() =>
			this.page.evaluate(() =>
				Array.from(document.querySelectorAll(".MuiChartsAxis-directionX"))
					.map((axis) =>
						Array.from(axis.querySelectorAll(".MuiChartsAxis-tickLabel"))
							.map((label) => {
								const { left, right } = label.getBoundingClientRect();
								return { text: label.textContent ?? "", left, right };
							})
							.filter(({ left, right }) => right > left),
					)
					.filter((labels) => labels.length > 0),
			),
		);
	}

	private async laidOutForPaper<T>(measure: () => Promise<T>): Promise<T> {
		const theTestsWindow = this.page.viewportSize();
		await this.page.setViewportSize({
			width: A4_PRINTABLE_WIDTH,
			height: theTestsWindow?.height ?? 1080,
		});
		await this.page.emulateMedia({ media: "print" });
		try {
			return await measure();
		} finally {
			await this.page.emulateMedia({ media: null });
			if (theTestsWindow !== null) {
				await this.page.setViewportSize(theTestsWindow);
			}
		}
	}

	/** The colour of the line that sets the first panel's Now off from its Then, as the page prints it. */
	async colourOfTheLineBeforeNowInPrint(): Promise<string> {
		await this.page.emulateMedia({ media: "print" });
		try {
			return await this.page
				.locator('[data-segment="now"]')
				.first()
				.evaluate((now) => getComputedStyle(now).borderLeftColor);
		} finally {
			await this.page.emulateMedia({ media: null });
		}
	}

	/** Whether the Lighthouse typeface could draw every letter on the page the moment it said it was ready. */
	async couldTheTypefaceDrawEveryLetterWhenReady(): Promise<boolean> {
		return this.page.evaluate(
			(seen) =>
				(globalThis as unknown as Record<string, unknown>)[seen] === true,
			TYPEFACE_AT_READY,
		);
	}

	/**
	 * The fonts the browser embeds when it turns this page into a PDF, read off the PDF itself. Chromium draws a
	 * variable font as a Type3 font, which has no BaseFont and is named only in its font descriptor, so both
	 * names are read.
	 */
	async fontsEmbeddedInThePdf(): Promise<string[]> {
		const pdf = (await this.page.pdf({ format: "A4" })).toString("latin1");
		const named = Array.from(
			pdf.matchAll(/\/(?:BaseFont|FontName)\s*\/([^\s/<>[\]()]+)/g),
		).map(([, font]) => font.replace(/^[A-Z]{6}\+/, ""));
		return [...new Set(named)];
	}
}
