import { waitFor, within } from "@testing-library/react";
import { afterEach, beforeAll, beforeEach, expect, it, vi } from "vitest";
import {
	aPrintFrameBrowser,
	forgetTheBrowser,
	renderTheExportScene,
	reportPathFor,
	theCodeOfThePrintPagesIsLoaded,
	theErrorSnackbar,
	theExportButtonOnceItCanBePressed,
	theFontsAreStillLoading,
	theFontsHaveLoaded,
	theFramesHavePrinted,
	theFramesPage,
	theSnackbarsRetry,
} from "../../../../tests/ReportPrintTestKit";
import {
	aRefusal,
	aReportsApi,
	ENGAGEMENT_START,
	ENGAGEMENT_START_ID,
	LIGHTSPEED,
	theEngagementStartReport,
} from "../../../../tests/ReportsTestKit";
import { NO_LONGER_EXISTS } from "../wizard/reportRefusalCopy";

let frames: ReturnType<typeof aPrintFrameBrowser>;

const exportingWith = async (getReport = vi.fn()) => {
	getReport.mockResolvedValueOnce(theEngagementStartReport());
	const { user } = renderTheExportScene({
		reportsApi: aReportsApi({ getReport }),
		startAt: reportPathFor(LIGHTSPEED, ENGAGEMENT_START_ID),
	});
	await user.click(await theExportButtonOnceItCanBePressed());
};

beforeAll(theCodeOfThePrintPagesIsLoaded);

beforeEach(() => {
	theFontsHaveLoaded();
	frames = aPrintFrameBrowser();
});

afterEach(forgetTheBrowser);

it("The frame lays the report out while its typeface is on its way, because a chart that takes no room has no size to draw itself in", async () => {
	const fonts = theFontsAreStillLoading();

	await exportingWith(vi.fn().mockResolvedValue(theEngagementStartReport()));

	const title = await waitFor(() =>
		within(theFramesPage()).getByText(ENGAGEMENT_START, { selector: "h1" }),
	);
	expect(title).toBeVisible();
	expect(frames.timesAFramePrinted()).toBe(0);
	await fonts.arrive();
	await theFramesHavePrinted(frames);
});

it("An export offers no Retry for a report that no longer exists", async () => {
	await exportingWith(vi.fn().mockRejectedValue(aRefusal(404, "not-found")));

	const message = await theErrorSnackbar();

	expect(message).toHaveTextContent(NO_LONGER_EXISTS);
	expect(theSnackbarsRetry(message)).toBeNull();
});
