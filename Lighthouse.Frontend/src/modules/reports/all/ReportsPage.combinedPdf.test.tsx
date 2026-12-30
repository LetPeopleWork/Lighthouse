import { screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	aReportOn,
	couldNotLoadTheReportOf,
	everyReport,
	exportButton,
	GRAVITY,
	LEAVE_IT_OUT,
	MONTH,
	NO_PDF_WAS_MADE,
	QUARTER,
	renderTheReportsPage,
	rowOf,
	selectTheRowOf,
	theReportNamesListed,
	theReportsTable,
	VOYAGER,
	ZENITH,
} from "../../../tests/BulkReportsTestKit";
import {
	aPrintFrameBrowser,
	everyPrintFrameIsGone,
	forgetTheBrowser,
	theFontsHaveLoaded,
	theFramesHavePrinted,
	theFramesPage,
} from "../../../tests/ReportPrintTestKit";
import {
	aReportsApi,
	theEngagementStartReport,
} from "../../../tests/ReportsTestKit";
import type { IReport, IReportOwner } from "../models/Report";
import type { IReportAcrossOwners } from "../models/ReportsAcrossOwners";

/**
 * One PDF of several reports, from the Reports page: the reader picks rows, presses Export PDF, and one print
 * dialog opens for all of them, in the table's order. What the page itself decides is shown here, on real reports in a
 * real frame. When the PDF waits, fails, is asked for again or refuses a second one is shown on the functions that
 * decide it: printPageState, bundleState, usePrintOnce and useReportsPdfExport, each in its own test.
 */

const zenithsQuarter = aReportOn(ZENITH, QUARTER, { id: 901 });
const gravitysQuarter = aReportOn(GRAVITY, QUARTER, { id: 902 });
const zenithsMonth = aReportOn(ZENITH, MONTH, { id: 904 });
const voyagersQuarter = aReportOn(VOYAGER, QUARTER, { id: 903 });

/** The report as it is read, with one panel only: what the panels show is no question of this page. */
const theReadingOf = ({ id, name }: IReportAcrossOwners): IReport =>
	theEngagementStartReport({ id, name, shownMetricKeys: ["wip"] });

const listing = (
	reports: readonly IReportAcrossOwners[],
	read: (report: IReportAcrossOwners) => Promise<IReport>,
) =>
	aReportsApi({
		getAllReports: vi.fn().mockResolvedValue(everyReport(...reports)),
		getReport: vi.fn((_owner: IReportOwner, reportId: number) =>
			read(reports.find(({ id }) => id === reportId) as IReportAcrossOwners),
		),
	});

const theReportTitlesPrinted = () =>
	within(theFramesPage())
		.getAllByRole("heading", { level: 1 })
		.map((heading) => heading.textContent);

describe("One PDF of several reports", () => {
	beforeEach(() => {
		theFontsHaveLoaded();
	});

	afterEach(() => {
		forgetTheBrowser();
	});

	it("a reader who is Admin of none of them prints them in the table's order as it was when Export PDF was pressed, and every other export is held back meanwhile", async () => {
		const frames = aPrintFrameBrowser();
		let release: () => void = () => undefined;
		const released = new Promise<void>((resolve) => {
			release = resolve;
		});
		const { user } = renderTheReportsPage({
			reportsApi: listing([gravitysQuarter, zenithsMonth], async (report) => {
				await released;
				return theReadingOf(report);
			}),
			permissions: { adminOf: [] },
		});
		await theReportsTable();
		await selectTheRowOf(user, QUARTER, GRAVITY);
		await selectTheRowOf(user, MONTH, ZENITH);

		// Gravity's report is listed first and shown first by owner, so only sorting by name puts Zenith's first.
		const byName = screen.getByRole("columnheader", { name: /^Name/ });
		await user.click(byName);
		await waitFor(() =>
			expect(theReportNamesListed()).toEqual([MONTH, QUARTER]),
		);
		await user.click(screen.getByRole("button", { name: exportButton(2) }));

		const exportSeveral = screen.getByRole("button", { name: exportButton(2) });
		expect(exportSeveral).toHaveAttribute("aria-busy", "true");
		expect(within(exportSeveral).getByRole("progressbar")).toBeVisible();
		expect(
			within(rowOf(MONTH, ZENITH)).getByRole("button", {
				name: `Export ${MONTH} as PDF`,
			}),
		).toHaveAttribute("aria-disabled", "true");
		await selectTheRowOf(user, MONTH, ZENITH);
		await user.click(byName);
		expect(frames.timesAFramePrinted()).toBe(0);

		release();

		await theFramesHavePrinted(frames, 1);
		expect(theReportTitlesPrinted()).toEqual([MONTH, QUARTER]);
		// The dialog opens before the page has drawn that the export is over.
		await waitFor(() =>
			expect(
				screen.getByRole("button", { name: exportButton(1) }),
			).not.toHaveAttribute("aria-busy"),
		);
	});

	it("a report that cannot be loaded stops the PDF and is named, and Leave it out unpicks it and prints the rest", async () => {
		const frames = aPrintFrameBrowser();
		const { user } = renderTheReportsPage({
			reportsApi: listing([zenithsQuarter, voyagersQuarter], (report) =>
				report === voyagersQuarter
					? Promise.reject(new Error("the network dropped"))
					: Promise.resolve(theReadingOf(report)),
			),
		});
		await theReportsTable();
		await selectTheRowOf(user, QUARTER, ZENITH);
		await selectTheRowOf(user, QUARTER, VOYAGER);
		await user.click(screen.getByRole("button", { name: exportButton(2) }));

		await everyPrintFrameIsGone();
		const failure = screen.getByRole("dialog", { name: NO_PDF_WAS_MADE });
		expect(
			within(failure)
				.getAllByRole("listitem")
				.map((line) => line.textContent),
		).toEqual([couldNotLoadTheReportOf(VOYAGER, QUARTER)]);
		expect(frames.timesAFramePrinted()).toBe(0);

		await user.click(
			within(failure).getByRole("button", { name: LEAVE_IT_OUT }),
		);

		await theFramesHavePrinted(frames, 1);
		expect(theReportTitlesPrinted()).toEqual([QUARTER]);
		expect(
			await screen.findByRole("button", { name: exportButton(1) }),
		).toBeInTheDocument();
	});
});
