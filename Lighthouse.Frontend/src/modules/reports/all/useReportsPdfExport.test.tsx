import { act, render, renderHook } from "@testing-library/react";
import type { ComponentProps } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import {
	aReportOn,
	GRAVITY,
	MONTH,
	PULSAR,
	QUARTER,
	VOYAGER,
	ZENITH,
} from "../../../tests/BulkReportsTestKit";
import type { IReportAcrossOwners } from "../models/ReportsAcrossOwners";
import type PrintFrameHost from "../unit/print/PrintFrameHost";
import type { PrintOutcome } from "../unit/print/usePrintOnce";
import type NoPdfDialog from "./NoPdfDialog";
import {
	type ReportsPdfExport,
	useReportsPdfExport,
} from "./useReportsPdfExport";

/**
 * Exporting the picked reports, with the hidden frame and the dialog stood in for by what they are handed: which
 * reports are printed, when a second export is refused, and what follows when no PDF could be made.
 */

const { reportUsage, theFrame, theDialog } = vi.hoisted(() => ({
	reportUsage: vi.fn(),
	theFrame: vi.fn(),
	theDialog: vi.fn(),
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

vi.mock("../unit/print/PrintFrameHost", () => ({
	default: (props: object) => {
		theFrame(props);
		return <p data-stand-in="frame" />;
	},
}));

vi.mock("./NoPdfDialog", () => ({
	default: (props: object) => {
		theDialog(props);
		return <p data-stand-in="dialog" />;
	},
}));

const zenithsQuarter = aReportOn(ZENITH, QUARTER, { id: 901 });
const gravitysMonth = aReportOn(GRAVITY, MONTH, { id: 902 });
const voyagersQuarter = aReportOn(VOYAGER, QUARTER, { id: 903 });
const pulsarsQuarter = aReportOn(PULSAR, QUARTER, { id: 904 });

const printedAs = ({ ownerLevel, ownerId, id }: IReportAcrossOwners) => ({
	owner: { level: ownerLevel, id: ownerId },
	reportId: id,
});

const shown = (what: "frame" | "dialog") =>
	document.querySelectorAll(`[data-stand-in="${what}"]`).length;

const theFrameNow = () =>
	theFrame.mock.lastCall?.[0] as ComponentProps<typeof PrintFrameHost>;

const theDialogNow = () =>
	theDialog.mock.lastCall?.[0] as ComponentProps<typeof NoPdfDialog>;

const theReportsPrinted = () => theFrameNow().reports;

/** What the frame tells, and the turn after which it goes. */
const theFrameTells = (outcome: PrintOutcome) =>
	act(() => {
		theFrameNow().tell(outcome);
		vi.runAllTimers();
	});

const aPartFailed: PrintOutcome = {
	kind: "failed",
	message: "Part of the page couldn't be loaded, so no PDF was made.",
	retry: true,
};

const exporting = (unpick = vi.fn()) => {
	let current: ReportsPdfExport | undefined;
	const Surface = () => {
		current = useReportsPdfExport(unpick);
		return current.frame;
	};
	render(<Surface />, { wrapper: SnackbarErrorHandler });
	return {
		unpick,
		now: () => current as ReportsPdfExport,
		exportPdf: (...reports: IReportAcrossOwners[]) =>
			act(() => current?.exportPdf(reports)),
		exportOne: (report: IReportAcrossOwners) =>
			act(() => current?.exportOne(report)),
	};
};

describe("Exporting the picked reports", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		vi.useFakeTimers();
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	it("prints them in the order given, and starts no second PDF until the dialog has been asked for", () => {
		const pdf = exporting();

		pdf.exportPdf(gravitysMonth, zenithsQuarter);
		pdf.exportPdf(zenithsQuarter, voyagersQuarter);
		pdf.exportOne(voyagersQuarter);

		expect(shown("frame")).toBe(1);
		expect(theReportsPrinted()).toEqual(
			[gravitysMonth, zenithsQuarter].map(printedAs),
		);
		expect(pdf.now().preparing).toBe(true);
		expect(reportUsage.mock.calls).toEqual([
			[{ name: UsageDataEventName.ReportCombinedPdfExportStarted }],
		]);

		theFrameTells({ kind: "printing" });
		expect(pdf.now().preparing).toBe(false);
		expect(shown("frame")).toBe(1);

		theFrameTells({ kind: "closed" });
		expect(shown("frame")).toBe(0);
		expect(shown("dialog")).toBe(0);
	});

	it("prints again from a fresh frame once the dialog of the last PDF has closed", () => {
		const pdf = exporting();
		pdf.exportPdf(gravitysMonth, zenithsQuarter);
		theFrameTells({ kind: "printing" });
		theFrameTells({ kind: "closed" });

		pdf.exportPdf(zenithsQuarter, voyagersQuarter);

		expect(shown("frame")).toBe(1);
		expect(pdf.now().preparing).toBe(true);
		expect(theReportsPrinted()).toEqual(
			[zenithsQuarter, voyagersQuarter].map(printedAs),
		);
	});

	it("starts no PDF of several while one report is prepared", () => {
		const pdf = exporting();

		pdf.exportOne(voyagersQuarter);
		pdf.exportPdf(gravitysMonth, zenithsQuarter);

		expect(shown("frame")).toBe(1);
		expect(theReportsPrinted()).toEqual([printedAs(voyagersQuarter)]);
		expect(pdf.now()).toMatchObject({
			preparing: true,
			preparingId: voyagersQuarter.id,
		});
	});

	it("names the reports that could not be read, and Leave it out unpicks them and prints the rest", () => {
		const pdf = exporting();
		pdf.exportPdf(zenithsQuarter, voyagersQuarter, pulsarsQuarter);

		theFrameTells({
			...aPartFailed,
			failedReports: [voyagersQuarter, pulsarsQuarter].map(printedAs),
		});
		expect(shown("frame")).toBe(0);
		expect(pdf.now().preparing).toBe(false);
		expect(theDialogNow().failedReports).toEqual([
			voyagersQuarter,
			pulsarsQuarter,
		]);

		act(() => theDialogNow().onLeaveItOut?.());
		expect(pdf.unpick.mock.calls).toEqual([
			[[voyagersQuarter, pulsarsQuarter]],
		]);
		expect(shown("dialog")).toBe(0);
		expect(theReportsPrinted()).toEqual([printedAs(zenithsQuarter)]);
	});

	it("names no report when a part of the page failed; Retry prints the same reports again, counted once, and Cancel ends it", () => {
		const pdf = exporting();
		pdf.exportPdf(gravitysMonth, zenithsQuarter);

		theFrameTells(aPartFailed);
		expect(theDialogNow().failedReports).toEqual([]);
		expect(theDialogNow().onLeaveItOut).toBeUndefined();

		act(() => theDialogNow().onRetry());
		expect(shown("dialog")).toBe(0);
		expect(shown("frame")).toBe(1);
		expect(pdf.now().preparing).toBe(true);
		expect(theReportsPrinted()).toEqual(
			[gravitysMonth, zenithsQuarter].map(printedAs),
		);
		expect(reportUsage).toHaveBeenCalledTimes(1);

		theFrameTells(aPartFailed);
		act(() => theDialogNow().onCancel());
		expect(shown("dialog")).toBe(0);
		expect(shown("frame")).toBe(0);
		expect(pdf.unpick).not.toHaveBeenCalled();
	});

	// One report picked makes the same PDF as the report's own Export, so it counts as that.
	it("counts exactly one picked report as the single export, never as one PDF of several", () => {
		const { result } = renderHook(() => useReportsPdfExport(() => undefined), {
			wrapper: SnackbarErrorHandler,
		});

		act(() => result.current.exportPdf([zenithsQuarter]));

		expect(reportUsage.mock.calls).toEqual([
			[
				{
					name: UsageDataEventName.ReportPdfExportStarted,
					reportTemplate: "ThenAndNow",
				},
			],
		]);
	});
});
