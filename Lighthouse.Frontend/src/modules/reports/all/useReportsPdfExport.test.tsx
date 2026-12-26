import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { aReportOn, QUARTER, ZENITH } from "../../../tests/BulkReportsTestKit";
import { useReportsPdfExport } from "./useReportsPdfExport";

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));

vi.mock(
	"../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => reportUsage,
	}),
);

describe("Exporting the picked reports", () => {
	// One report picked makes the same PDF as the report's own Export, so it counts as that.
	it("counts exactly one picked report as the single export, never as one PDF of several", () => {
		const { result } = renderHook(() => useReportsPdfExport(() => undefined), {
			wrapper: SnackbarErrorHandler,
		});

		act(() => result.current.exportPdf([aReportOn(ZENITH, QUARTER)]));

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
