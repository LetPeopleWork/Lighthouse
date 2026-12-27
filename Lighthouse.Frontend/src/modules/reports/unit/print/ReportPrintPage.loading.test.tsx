import { screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { deferred } from "../../../../tests/HeldMetricsService";
import {
	aMomentLater,
	aPrintDialog,
	aTeamServiceAnswering,
	aTerminologyServiceAnswering,
	forgetTheBrowser,
	lightspeed,
	openingThePrintPageDirectly,
	PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
	theFontsAreStillLoading,
	theFontsCannotLoad,
	theFontsHaveLoaded,
	thePrintPage,
	thePrintPageIsReady,
	theTermsAnswer,
} from "../../../../tests/ReportPrintTestKit";
import {
	aReportsApi,
	defaultTerms,
	ENGAGEMENT_START,
	theEngagementStartReport,
} from "../../../../tests/ReportsTestKit";

const theReportsHeading = () =>
	screen.queryByRole("heading", { name: ENGAGEMENT_START, hidden: true });

describe("What the print page draws while it is still loading", () => {
	afterEach(() => {
		forgetTheBrowser();
		document.title = "";
	});

	it("draws no report before the name of its unit is in, and shows it only once its typeface is in", async () => {
		aPrintDialog();
		document.title = "Lighthouse";
		const fonts = theFontsAreStillLoading();
		const theName = deferred<ReturnType<typeof lightspeed>>();
		const getReport = vi.fn().mockResolvedValue(theEngagementStartReport());
		openingThePrintPageDirectly({
			reportsApi: aReportsApi({ getReport }),
			teamService: aTeamServiceAnswering(theName.promise),
		});

		await waitFor(() => thePrintPage());
		await waitFor(() => expect(getReport).toHaveBeenCalled());
		await aMomentLater();
		expect(theReportsHeading()).toBeNull();
		expect(document.title).toBe("Lighthouse");

		await actAndSettle(() => {
			theName.resolve(lightspeed());
		});
		await waitFor(() => expect(theReportsHeading()).not.toBeNull());
		expect(theReportsHeading()).not.toBeVisible();

		await fonts.arrive();
		await thePrintPageIsReady();
		expect(theReportsHeading()).toBeVisible();
	});

	it("asks again on Retry for the typeface that could not be loaded, and for nothing that is already in", async () => {
		aPrintDialog();
		theFontsCannotLoad("fail outright");
		const teamService = aTeamServiceAnswering(Promise.resolve(lightspeed()));
		const terminologyService = aTerminologyServiceAnswering(
			Promise.resolve(theTermsAnswer(defaultTerms)),
		);
		const { user } = openingThePrintPageDirectly({
			teamService,
			terminologyService,
		});
		await screen.findByText(PART_OF_THE_PAGE_COULD_NOT_BE_LOADED);
		const { getTeam } = vi.mocked(teamService);
		const { getAllTerminology } = vi.mocked(terminologyService);
		getTeam.mockClear();
		getAllTerminology.mockClear();

		theFontsHaveLoaded();
		await user.click(screen.getByRole("button", { name: "Retry" }));

		await thePrintPageIsReady();
		expect(getTeam).not.toHaveBeenCalled();
		expect(getAllTerminology).not.toHaveBeenCalled();
	});
});
