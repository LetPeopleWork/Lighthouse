import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { theEngagementStartReport } from "../../../tests/ReportsTestKit";
import type { OpenedReport } from "../models/Report";
import { useReportOpenedReporter } from "./useReportOpenedReporter";

const { reportUsage } = vi.hoisted(() => ({
	reportUsage: vi.fn().mockReturnValue(true),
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

const stayingForTenSeconds = () => act(() => vi.advanceTimersByTime(10_000));

describe("counting a report as opened", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		vi.useFakeTimers();
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	it("counts one stay once, however often the report is read again, as every export and edit does", () => {
		const app = new QueryClient();
		const { rerender } = renderHook(
			(report: OpenedReport | undefined) => useReportOpenedReporter(report),
			{
				initialProps: theEngagementStartReport() as OpenedReport | undefined,
				wrapper: ({ children }: { children: ReactNode }) =>
					createElement(
						QueryClientProvider,
						{ client: app },
						createElement(MemoryRouter, null, children),
					),
			},
		);
		stayingForTenSeconds();

		rerender(theEngagementStartReport({ name: "As read for the PDF" }));
		stayingForTenSeconds();
		rerender(undefined);
		rerender(theEngagementStartReport());
		stayingForTenSeconds();

		expect(reportUsage).toHaveBeenCalledTimes(1);
	});
});
