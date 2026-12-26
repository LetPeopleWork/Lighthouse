import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { deferred } from "../../../tests/HeldMetricsService";
import {
	aRefusal,
	aReportService,
	defaultTerms,
	ENGAGEMENT_START,
	ENGAGEMENT_START_ID,
	FROZEN,
	LIGHTSPEED,
	renderWithReports,
	STALE_SAVE,
	theEngagementStartReport,
	theMetricBox,
	theNameField,
	thePanelTitles,
	theThenEndField,
	theThenLengthField,
	theWizard,
} from "../../../tests/ReportsTestKit";
import { useAllReports } from "../all/useAllReports";
import type { IReport } from "../models/Report";
import ReportView from "./ReportView";
import { reportQueryKeyOf } from "./reportOwner";
import { useOwnerReports } from "./useOwnerReports";

/**
 * Edit report reopens the create wizard on the report as it is. The Type and Then are shown but locked -
 * Then stays exactly as it was frozen - while which metrics are shown and the name can be changed. Now is
 * always as long as Then, so there is nothing to ask about it. A metric the report never captured cannot be ticked. An edit saved over somebody else's is
 * refused in words, never silently lost or silently winning.
 */

const { reportUsage, terms } = vi.hoisted(() => ({
	reportUsage: vi.fn(),
	terms: { current: {} as Record<string, string> },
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

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => terms.current[key] ?? key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

const SINCE_AUGUST = "Since August";

const renamed = (): IReport =>
	theEngagementStartReport({ name: SINCE_AUGUST, concurrencyToken: "token-2" });

const openTheEditWizard = async (
	reportService = aReportService({
		getReport: vi
			.fn()
			.mockResolvedValueOnce(theEngagementStartReport())
			.mockResolvedValue(renamed()),
		editReport: vi.fn().mockResolvedValue(renamed()),
	}),
) => {
	renderWithReports(
		<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />,
		{ reportService, viewer: "admin" },
	);
	await userEvent.click(
		await screen.findByRole("button", { name: "Edit report" }),
	);
	await theWizard();
	return reportService;
};

const back = async () =>
	userEvent.click(
		within(await theWizard()).getByRole("button", { name: "Back" }),
	);

/** The Reports tab's list, mounted beside the report so a refresh of it can be seen. */
const TheReportList = () => {
	useOwnerReports(LIGHTSPEED);
	return null;
};

/** The Reports page's list of every report, mounted beside the report so a refresh of it can be seen. */
const TheReportsPageList = () => {
	useAllReports();
	return null;
};

const theSaveButton = async () =>
	within(await theWizard()).findByRole("button", { name: "Save" });

const renameTo = async (name: string) => {
	await userEvent.clear(await theNameField());
	await userEvent.type(await theNameField(), name);
};

describe("Editing a report", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		terms.current = { ...defaultTerms };
	});

	it("opens on Metrics & name and asks nothing about Now, with Then as it was frozen and the Type both locked", async () => {
		await openTheEditWizard();

		expect(await theNameField()).toBeEnabled();
		expect(
			within(await theWizard()).queryByRole("spinbutton", {
				name: "Now length in days",
			}),
		).toBeNull();
		expect(
			within(await theWizard()).queryByLabelText("Then ends on"),
		).toBeNull();
		expect(
			within(await theWizard()).queryByRole("radio", { name: /Then & Now/ }),
		).toBeNull();

		await back();

		expect(await theThenEndField()).toHaveValue("2026-07-31");
		expect(await theThenEndField()).toBeDisabled();
		expect(await theThenLengthField()).toBeDisabled();
		expect(await theWizard()).toHaveTextContent(FROZEN);

		await back();
		const wizard = await theWizard();

		expect(wizard).toHaveTextContent(FROZEN);
		expect(wizard).not.toHaveTextContent(/template/i);
		expect(
			within(wizard).getByRole("radio", { name: /Then & Now/ }),
		).toBeDisabled();
	});

	it("saves a new name and the shown metrics over the report as it was read, reading again only that report and the lists naming it", async () => {
		const reportService = aReportService({
			getReport: vi
				.fn()
				.mockResolvedValueOnce(theEngagementStartReport())
				.mockResolvedValue(renamed()),
			editReport: vi.fn().mockResolvedValue(renamed()),
		});
		const { queryClient } = renderWithReports(
			<>
				<ReportView owner={LIGHTSPEED} reportId={ENGAGEMENT_START_ID} />
				<TheReportList />
				<TheReportsPageList />
			</>,
			{ reportService, viewer: "admin" },
		);
		const anotherReport = reportQueryKeyOf(LIGHTSPEED, 7);
		queryClient.setQueryData(
			anotherReport,
			theEngagementStartReport({ id: 7 }),
		);
		await waitFor(() => {
			expect(reportService.getReports).toHaveBeenCalledTimes(1);
			expect(reportService.getAllReports).toHaveBeenCalledTimes(1);
		});
		await userEvent.click(
			await screen.findByRole("button", { name: "Edit report" }),
		);
		await userEvent.click(await theMetricBox("Work Item Age"));
		await renameTo(SINCE_AUGUST);

		await userEvent.click(await theSaveButton());

		await waitFor(() =>
			expect(reportService.editReport).toHaveBeenCalledWith(
				LIGHTSPEED,
				ENGAGEMENT_START_ID,
				{
					name: SINCE_AUGUST,
					shownMetricKeys: ["cycle-time", "throughput", "wip"],
					concurrencyToken: "token-1",
				},
			),
		);
		expect(await screen.findByText(SINCE_AUGUST)).toBeVisible();
		await waitFor(() => {
			expect(reportService.getReports).toHaveBeenCalledTimes(2);
			expect(reportService.getAllReports).toHaveBeenCalledTimes(2);
		});
		expect(queryClient.getQueryState(anotherReport)?.isInvalidated).toBe(false);
	});

	// The steps before this one are locked and always complete; this one is not.
	it("cannot save a report showing no metric", async () => {
		await openTheEditWizard(
			aReportService({
				getReport: vi
					.fn()
					.mockResolvedValue(
						theEngagementStartReport({ shownMetricKeys: ["cycle-time"] }),
					),
			}),
		);

		await userEvent.click(await theMetricBox("Cycle Time"));

		expect(await theSaveButton()).toBeDisabled();
	});

	// Another Team Admin saved a change after this wizard was opened.
	it("says the report was changed by someone else when the save comes too late, keeping the edit", async () => {
		await openTheEditWizard(
			aReportService({
				editReport: vi.fn().mockRejectedValue(aRefusal(409, "conflict")),
			}),
		);
		await theNameField();
		await renameTo(SINCE_AUGUST);

		await userEvent.click(await theSaveButton());

		expect(
			await within(await theWizard()).findByRole("alert"),
		).toHaveTextContent(STALE_SAVE);
		expect(await theNameField()).toHaveValue(SINCE_AUGUST);
	});

	// The page shows the report the save answered with, dimmed until it has been read again.
	it("dims the saved report while it is read again, and edits that one, not the one before, when Edit is chosen again", async () => {
		const reread = deferred<IReport>();
		const reportService = await openTheEditWizard(
			aReportService({
				getReport: vi
					.fn()
					.mockResolvedValueOnce(theEngagementStartReport())
					.mockReturnValue(reread.promise),
				editReport: vi.fn().mockResolvedValue(renamed()),
			}),
		);
		await theNameField();
		await renameTo(SINCE_AUGUST);

		await userEvent.click(await theSaveButton());

		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(screen.getByRole("progressbar")).toBeVisible();
		expect(document.querySelector('[data-report-status="ready"]')).toBeNull();
		expect(screen.getByText(SINCE_AUGUST)).toBeInTheDocument();
		expect(thePanelTitles()).not.toHaveLength(0);
		expect(screen.queryByText(ENGAGEMENT_START)).toBeNull();

		// A second edit made before the re-read lands must not be refused as somebody else's change.
		await userEvent.click(screen.getByRole("button", { name: "Edit report" }));
		expect(await theNameField()).toHaveValue(SINCE_AUGUST);
		await userEvent.click(await theSaveButton());
		await waitFor(() =>
			expect(reportService.editReport).toHaveBeenLastCalledWith(
				LIGHTSPEED,
				ENGAGEMENT_START_ID,
				expect.objectContaining({ concurrencyToken: "token-2" }),
			),
		);
	});

	it("holds the wizard open, with Cancel and Back disabled, while the save is on its way", async () => {
		await openTheEditWizard(
			aReportService({
				getReport: vi.fn().mockResolvedValue(theEngagementStartReport()),
				editReport: vi.fn().mockReturnValue(deferred<IReport>().promise),
			}),
		);
		await theNameField();

		await userEvent.click(await theSaveButton());
		const wizard = await theWizard();

		expect(
			within(wizard).getByRole("button", { name: "Cancel" }),
		).toBeDisabled();
		expect(within(wizard).getByRole("button", { name: "Back" })).toBeDisabled();
	});
});

describe("Editing does not count as opening the report again", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		terms.current = { ...defaultTerms };
		vi.useFakeTimers({ shouldAdvanceTime: true });
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	it("reports the report opened once, however often it is read again after edits", async () => {
		await openTheEditWizard();
		await act(() => vi.advanceTimersByTimeAsync(5_100));
		await theNameField();
		await renameTo(SINCE_AUGUST);

		await userEvent.click(await theSaveButton());
		await screen.findByText(SINCE_AUGUST);
		await act(() => vi.advanceTimersByTimeAsync(10_000));

		expect(
			reportUsage.mock.calls.filter(([use]) => use.name === "ReportOpened"),
		).toHaveLength(1);
	});
});
