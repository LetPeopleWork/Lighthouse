import { act, fireEvent, render, screen } from "@testing-library/react";
import { type ComponentProps, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type PrintFrameHost from "./print/PrintFrameHost";
import type { PrintOutcome } from "./print/usePrintOnce";
import { type ReportPdfExport, useReportPdfExport } from "./useReportPdfExport";

/**
 * Exporting one report, with the hidden frame stood in for by what it is handed: when a frame comes and goes, what is
 * counted, and what the reader is told when no PDF could be made.
 */

const { reportUsage, theFrame } = vi.hoisted(() => ({
	reportUsage: vi.fn(),
	theFrame: vi.fn(),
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

vi.mock("./print/PrintFrameHost", () => ({
	default: (props: object) => {
		theFrame(props);
		return createElement("p", { "data-stand-in": "frame" });
	},
}));

const OWNER = { level: 1, id: 7 };
const FIRST = { id: 42, templateKey: "then-and-now" };
const SECOND = { id: 43, templateKey: "then-and-now" };
const ONE_EXPORT = [
	{ name: "ReportPdfExportStarted", reportTemplate: "ThenAndNow" },
];

const COULD_NOT_BE_LOADED = "This report couldn't be loaded.";
const mayBeMended: PrintOutcome = {
	kind: "failed",
	message: COULD_NOT_BE_LOADED,
	retry: true,
};

const framesShown = () =>
	document.querySelectorAll("[data-stand-in='frame']").length;

const theFrameNow = () =>
	theFrame.mock.lastCall?.[0] as ComponentProps<typeof PrintFrameHost>;

const printedNow = () => theFrameNow().reports.map(({ reportId }) => reportId);

const theFrameTells = (outcome: PrintOutcome) =>
	act(() => theFrameNow().tell(outcome));

/** Long enough for a frame or a message to go, and too short for a message to go by itself. */
const aTurnLater = () => act(() => vi.advanceTimersByTime(1_000));

const theMessage = () => screen.queryByRole("alert")?.textContent;
const theRetry = () => screen.queryByRole("button", { name: "Retry" });

const exporting = () => {
	let current: ReportPdfExport | undefined;
	const Surface = () => {
		current = useReportPdfExport(OWNER);
		return createElement(
			"div",
			null,
			createElement("button", { type: "button" }, "Export PDF"),
			current.frame,
		);
	};
	const appShowing = (surface: boolean) =>
		createElement(
			SnackbarErrorHandler,
			null,
			surface ? createElement(Surface) : null,
		);
	const { rerender } = render(appShowing(true));
	return {
		preparing: () => current?.preparingId,
		choose: (report: typeof FIRST) => act(() => current?.exportPdf(report)),
		leaveThePage: () => rerender(appShowing(false)),
	};
};

describe("Exporting one report", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		vi.useFakeTimers();
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	it("counts and prints it once, and starts no second one until the dialog has been asked for", () => {
		const pdf = exporting();

		pdf.choose(FIRST);
		pdf.choose(SECOND);

		expect(framesShown()).toBe(1);
		expect(theFrameNow().reports).toEqual([{ owner: OWNER, reportId: 42 }]);
		expect(pdf.preparing()).toBe(42);
		expect(reportUsage.mock.calls).toEqual([ONE_EXPORT]);

		theFrameTells({ kind: "printing" });
		expect(pdf.preparing()).toBeUndefined();
		pdf.choose(SECOND);
		expect(printedNow()).toEqual([43]);
		expect(reportUsage.mock.calls).toEqual([ONE_EXPORT, ONE_EXPORT]);
	});

	// Some browsers say the dialog closed before print() has returned; the frame must not go from under it.
	it("keeps the frame while its dialog says it closed, and takes it away a turn later", () => {
		const pdf = exporting();
		pdf.choose(FIRST);
		theFrameTells({ kind: "printing" });

		theFrameTells({ kind: "closed" });
		expect(framesShown()).toBe(1);

		aTurnLater();
		expect(framesShown()).toBe(0);
		expect(theMessage()).toBeUndefined();
	});

	it("puts the next export in the place of a frame that is still there, and keeps it when the older one was about to go", () => {
		const pdf = exporting();
		pdf.choose(FIRST);
		theFrameTells({ kind: "printing" });
		theFrameTells({ kind: "closed" });

		pdf.choose(SECOND);
		expect(framesShown()).toBe(1);
		aTurnLater();

		expect(framesShown()).toBe(1);
		expect(printedNow()).toEqual([43]);
		expect(pdf.preparing()).toBe(43);
	});

	it.each([
		["with Retry when asking again may help", true],
		["without Retry when it would not", false],
	])(
		"says why no PDF was made, %s, and takes the frame away",
		(_how, retry) => {
			const pdf = exporting();
			pdf.choose(FIRST);

			theFrameTells({ ...mayBeMended, retry });
			aTurnLater();

			expect(theMessage()).toContain(COULD_NOT_BE_LOADED);
			expect(theRetry() !== null).toBe(retry);
			expect(framesShown()).toBe(0);
			expect(pdf.preparing()).toBeUndefined();
		},
	);

	// The message goes when Retry is chosen, and a keyboard reader would otherwise be left at the top of the page.
	it("prints the same report again on Retry, counts nothing more and gives the focus back", () => {
		const pdf = exporting();
		const exportPdf = screen.getByRole("button", { name: "Export PDF" });
		exportPdf.focus();
		pdf.choose(FIRST);
		theFrameTells(mayBeMended);
		aTurnLater();
		exportPdf.blur();

		fireEvent.click(theRetry() as HTMLElement);
		aTurnLater();

		expect(framesShown()).toBe(1);
		expect(printedNow()).toEqual([42]);
		expect(pdf.preparing()).toBe(42);
		expect(reportUsage).toHaveBeenCalledTimes(1);
		expect(exportPdf).toHaveFocus();
		expect(theMessage()).toBeUndefined();
	});

	it.each<[string, (pdf: ReturnType<typeof exporting>) => void]>([
		["an export is chosen again", (pdf) => pdf.choose(FIRST)],
		["the reader leaves the page", (pdf) => pdf.leaveThePage()],
	])("takes its message away when %s", (_when, happens) => {
		const pdf = exporting();
		pdf.choose(FIRST);
		theFrameTells(mayBeMended);
		aTurnLater();
		expect(theMessage()).toContain(COULD_NOT_BE_LOADED);

		happens(pdf);
		aTurnLater();

		expect(theMessage()).toBeUndefined();
	});
});
