import { focusManager } from "@tanstack/react-query";
import { act, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type {
	INewReport,
	IReportOwner,
	ReportMetricKey,
} from "../../../models/Reports/Report";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IReportService } from "../../../services/Api/ReportService";
import { actAndSettle } from "../../../tests/actAndSettle";
import { deferred } from "../../../tests/HeldMetricsService";
import { inSequence } from "../../../tests/inSequence";
import {
	A_LATER_METRIC,
	APOLLO,
	APOLLO_NAME,
	aRefusal,
	aReportList,
	aReportService,
	aTemplateList,
	CAP_SENTENCE,
	CUTOFF_REFUSAL,
	chooseThenEnd,
	defaultTerms,
	ENGAGEMENT_START_ID,
	enterNumber,
	LIGHTSPEED,
	LIGHTSPEED_NAME,
	NO_METRIC,
	next,
	renderWithReports,
	THEN_TOO_LONG,
	THEN_TOO_SHORT,
	TYPES_COULD_NOT_LOAD,
	theMetricBox,
	theNameField,
	thenNeedsAtLeast,
	theThenEndField,
	theThenLengthField,
	theWizard,
	tooLittleHistory,
} from "../../../tests/ReportsTestKit";
import { useAllReports } from "../../Reports/useAllReports";
import ReportsTab from "./ReportsTab";
import { reportsQueryKeyOf } from "./reportOwner";

/**
 * Creating a report is a wizard: the Type, then Then, then the metrics and the name. Nobody is asked about
 * Now: it is always as long as Then and ends today, and the Then step shows both windows by date. Each step
 * says in words what the numbers entered will mean, refuses what the server would refuse before anything
 * is sent, and the last step creates the report and opens it. Most examples are set on 2 Oct 2026, with
 * finished Work Items kept back to 2 Oct 2025; the ones about Now beside Then are set on 15 Nov 2026.
 *
 * The date field is driven as a plain date input; if the wizard uses a date picker instead, only the step
 * in the test kit that picks the date changes.
 */

const { reportUsage, terms, mockNavigate } = vi.hoisted(() => ({
	reportUsage: vi.fn(),
	terms: { current: {} as Record<string, string> },
	mockNavigate: vi.fn(),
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

vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => mockNavigate,
}));

const THEN_AND_NOW_CARD = /Then & Now/;
const CARD_LINE = "Set today's flow against a window that stays as it was.";
const CREATE = "Create";

const openTheWizard = async (
	reportService = aReportService({
		getReports: vi.fn().mockResolvedValue(aReportList([])),
	}),
	owner: IReportOwner = LIGHTSPEED,
) => {
	renderWithReports(
		<ReportsTab
			owner={owner}
			ownerName={owner === APOLLO ? APOLLO_NAME : LIGHTSPEED_NAME}
		/>,
		{ reportService, owner },
	);
	await userEvent.click(
		await screen.findByRole("button", { name: "Create Report" }),
	);
	await theWizard();
	return reportService;
};

const onToTheLastStep = async () => {
	await next();
	await next();
};

/** An instance whose day is 15 Nov 2026, keeping finished Work Items from the given day. */
const onMidNovember = (keptFrom = "2025-11-15") =>
	aReportService({
		getReports: vi.fn().mockResolvedValue(aReportList([])),
		getTemplates: vi
			.fn()
			.mockResolvedValue(
				aTemplateList({ today: "2026-11-15", earliestStart: keptFrom }),
			),
	});

const SAME_DAYS =
	"Now and Then are the same days today. Now moves forward from tomorrow; the comparison becomes meaningful as days pass.";

const pickPreset = async (days: string) =>
	userEvent.click(
		within(await theWizard()).getByRole("button", { name: days }),
	);

const theNextButton = async () =>
	within(await theWizard()).getByRole("button", { name: "Next" });

/** The one report the wizard asked the server to create. */
const theCreatedReport = (reportService: IReportService): INewReport =>
	vi.mocked(reportService.createReport).mock.calls[0][1];

const theCreateButton = async () =>
	within(await theWizard()).findByRole("button", { name: CREATE });

/** The Reports page's list of every report, mounted beside the tab so a refresh of it can be seen. */
const TheReportsPageList = () => {
	useAllReports();
	return null;
};

describe("Step one: the Type of report", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	it("offers Then & Now as the one Type, already chosen, saying what it is for", async () => {
		await openTheWizard();

		const card = within(await theWizard()).getByRole("radio", {
			name: THEN_AND_NOW_CARD,
		});

		expect(card).toBeChecked();
		expect(await theWizard()).toHaveTextContent(CARD_LINE);
		expect(await theWizard()).not.toHaveTextContent(/template/i);
	});
});

describe("Step two: Then", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	it('starts as the 90 days ending the day before Now starts, reading "Then 6 Apr – 4 Jul 2026 (90 days)"', async () => {
		await openTheWizard();
		await next();

		expect(await theThenEndField()).toHaveValue("2026-07-04");
		expect(await theThenLengthField()).toHaveValue(90);
		expect(await theWizard()).toHaveTextContent(
			"Then 6 Apr – 4 Jul 2026 (90 days)",
		);
		expect(await theWizard()).not.toHaveTextContent(/frozen/);
	});

	it('says the days of a Then that ended in the past, "Then 3 May – 31 Jul 2026 (90 days)"', async () => {
		await openTheWizard();
		await next();

		await chooseThenEnd("2026-07-31");

		expect(await theWizard()).toHaveTextContent(
			"Then 3 May – 31 Jul 2026 (90 days)",
		);
	});

	it('says the days of a Then of a custom length, "Then 31 Jul – 13 Sep 2026 (45 days)"', async () => {
		await openTheWizard();
		await next();

		await chooseThenEnd("2026-09-13");
		await enterNumber(await theThenLengthField(), 45);

		expect(await theWizard()).toHaveTextContent(
			"Then 31 Jul – 13 Sep 2026 (45 days)",
		);
	});

	it("cannot end in the future", async () => {
		await openTheWizard();
		await next();

		expect(await theThenEndField()).toHaveAttribute("max", "2026-10-02");
		await chooseThenEnd("2026-10-03");

		expect(await theWizard()).toHaveTextContent("Then cannot end after today.");
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeDisabled();
	});

	it("offers a Team's Then as 30 or 90 days with one click", async () => {
		await openTheWizard();
		await next();

		await userEvent.click(
			within(await theWizard()).getByRole("button", { name: "30 days" }),
		);

		expect(await theThenLengthField()).toHaveValue(30);
		expect(
			within(await theWizard()).getByRole("button", { name: "90 days" }),
		).toBeVisible();
		expect(
			within(await theWizard()).queryByRole("button", { name: "180 days" }),
		).toBeNull();
	});

	it("labels its custom length Custom: and has no Custom button", async () => {
		await openTheWizard();
		await next();

		const wizard = within(await theWizard());
		expect(await theThenLengthField()).toBeVisible();
		expect(wizard.getByText("Custom:", { exact: true })).toBeVisible();
		expect(wizard.queryByRole("button", { name: "Custom" })).toBeNull();
	});

	it("offers a Portfolio's Then as 90 or 180 days with one click", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
			}),
			APOLLO,
		);
		await next();

		await userEvent.click(
			within(await theWizard()).getByRole("button", { name: "180 days" }),
		);

		expect(await theThenLengthField()).toHaveValue(180);
		expect(
			within(await theWizard()).getByRole("button", { name: "90 days" }),
		).toBeVisible();
		expect(
			within(await theWizard()).queryByRole("button", { name: "30 days" }),
		).toBeNull();
	});

	it('refuses a Then starting before the oldest kept day with "Lightspeed keeps history from 2 Oct 2025: too little for a 90-day Then and Now." and goes no further', async () => {
		await openTheWizard();
		await next();

		await chooseThenEnd("2025-11-15");

		expect(await theWizard()).toHaveTextContent(CUTOFF_REFUSAL);
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeDisabled();
	});

	it("refuses a Then shorter than 14 days and goes no further", async () => {
		await openTheWizard();
		await next();

		await enterNumber(await theThenLengthField(), 10);

		expect(await theWizard()).toHaveTextContent(THEN_TOO_SHORT);
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeDisabled();
	});

	it.each([0, -30])(
		"refuses a Then of %i days as too short and goes no further",
		async (days) => {
			await openTheWizard();
			await next();

			await enterNumber(await theThenLengthField(), days);

			expect(await theWizard()).toHaveTextContent(THEN_TOO_SHORT);
			expect(
				within(await theWizard()).getByRole("button", { name: "Next" }),
			).toBeDisabled();
		},
	);

	it("refuses a Then reaching back further than the calendar goes, without naming its days", async () => {
		await openTheWizard();
		await next();

		await enterNumber(await theThenLengthField(), 1_000_000_000);

		expect(await theWizard()).toHaveTextContent(THEN_TOO_LONG);
		expect(within(await theWizard()).queryByText(/^(Then|Now) \d/)).toBeNull();
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeDisabled();
	});

	it("accepts a Then of exactly 14 days", async () => {
		await openTheWizard();
		await next();

		await enterNumber(await theThenLengthField(), 14);

		expect(await theWizard()).not.toHaveTextContent(THEN_TOO_SHORT);
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeEnabled();
	});

	// The shortest window is the server's to say; the wizard holds no number of its own.
	it("takes the shortest Then it allows from the server", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockResolvedValue(aTemplateList({ minimumLengthDays: 21 })),
			}),
		);
		await next();

		await enterNumber(await theThenLengthField(), 20);
		expect(await theWizard()).toHaveTextContent(thenNeedsAtLeast(21));

		await enterNumber(await theThenLengthField(), 21);
		expect(await theWizard()).not.toHaveTextContent(thenNeedsAtLeast(21));
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeEnabled();
	});

	// A Team keeping 180 days has a later oldest kept day; the refusal names the day the server answered.
	it('names the owner and the oldest kept day the server answers, "Lightspeed keeps history from 5 Apr 2026", when Then starts before it', async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockResolvedValue(aTemplateList({ earliestStart: "2026-04-05" })),
			}),
		);
		await next();

		await chooseThenEnd("2026-05-31");

		expect(await theWizard()).toHaveTextContent(
			tooLittleHistory(LIGHTSPEED_NAME, "5 Apr 2026", 90),
		);
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeDisabled();
	});

	it("lets Then start on any day when the Team keeps every finished Work Item", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockResolvedValue(aTemplateList({ earliestStart: null })),
			}),
		);
		await next();

		await chooseThenEnd("2025-01-31");

		expect(await theWizard()).toHaveTextContent(
			"Then 3 Nov 2024 – 31 Jan 2025 (90 days)",
		);
		expect(await theWizard()).not.toHaveTextContent(/keeps history from/);
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeEnabled();
	});
});

describe("The wizard on a slow or failing connection", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	// Today is the instance's day; until it arrives the wizard has no day to start Then from.
	it("draws no dates and goes no further while the report types are on their way", async () => {
		const held = deferred<ReturnType<typeof aTemplateList>>();
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi.fn().mockReturnValue(held.promise),
			}),
		);

		const wizard = await theWizard();
		expect(within(wizard).getByRole("progressbar")).toBeVisible();
		expect(within(wizard).getByRole("button", { name: "Next" })).toBeDisabled();
		expect(wizard).not.toHaveTextContent(/\d{4}/);

		await act(async () => held.resolve(aTemplateList()));
		await next();

		expect(await theThenEndField()).toHaveValue("2026-07-04");
	});

	it("says the report types could not be loaded and offers Retry, going no further", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockRejectedValueOnce(new Error("the network dropped"))
					.mockResolvedValue(aTemplateList()),
			}),
		);

		const alert = await within(await theWizard()).findByRole("alert");
		expect(alert).toHaveTextContent(TYPES_COULD_NOT_LOAD);
		expect(
			within(await theWizard()).getByRole("button", { name: "Next" }),
		).toBeDisabled();

		await userEvent.click(within(alert).getByRole("button", { name: "Retry" }));

		await waitFor(async () =>
			expect(
				within(await theWizard()).getByRole("button", { name: "Next" }),
			).toBeEnabled(),
		);
		expect(
			within(await theWizard()).queryByText(TYPES_COULD_NOT_LOAD),
		).toBeNull();
	});
});

describe("Then and Now side by side on the Then step", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	it('starts a 30-day report back to back, "Then 17 Sep – 16 Oct 2026 (30 days)" and "Now 17 Oct – 15 Nov 2026 (30 days, ends today)", and creates it with no Now length', async () => {
		const reportService = await openTheWizard(onMidNovember());
		await next();

		await pickPreset("30 days");

		expect(await theWizard()).toHaveTextContent(
			"Then 17 Sep – 16 Oct 2026 (30 days)",
		);
		expect(await theWizard()).toHaveTextContent(
			"Now 17 Oct – 15 Nov 2026 (30 days, ends today)",
		);
		expect(await theWizard()).not.toHaveTextContent(/overlaps/);
		expect(await theWizard()).not.toHaveTextContent(SAME_DAYS);
		await next();
		expect(await theNameField()).toBeVisible();
		await userEvent.click(await theCreateButton());

		await waitFor(() => expect(reportService.createReport).toHaveBeenCalled());
		const created = theCreatedReport(reportService);
		expect(created).toEqual(
			expect.objectContaining({
				thenAndNow: { thenEndDate: "2026-10-16", thenLengthDays: 30 },
			}),
		);
		expect(
			created.thenAndNow,
			"a new report never sends a Now length: Now is always as long as Then, so the request carries none",
		).not.toHaveProperty("nowLengthDays");
	});

	it('says "Now and Then are the same days today. Now moves forward from tomorrow; the comparison becomes meaningful as days pass." for a Then ending today, and still creates the report', async () => {
		const reportService = await openTheWizard(onMidNovember());
		await next();

		await chooseThenEnd("2026-11-15");
		await enterNumber(await theThenLengthField(), 14);

		expect(await theWizard()).toHaveTextContent(
			"Then 2 Nov – 15 Nov 2026 (14 days)",
		);
		expect(await theWizard()).toHaveTextContent(
			"Now 2 Nov – 15 Nov 2026 (14 days, ends today)",
		);
		expect(await theWizard()).toHaveTextContent(SAME_DAYS);
		expect(await theWizard()).not.toHaveTextContent(/overlaps/);
		await next();
		await userEvent.click(await theCreateButton());

		await waitFor(() =>
			expect(theCreatedReport(reportService)).toEqual(
				expect.objectContaining({
					thenAndNow: { thenEndDate: "2026-11-15", thenLengthDays: 14 },
				}),
			),
		);
	});

	it('names the last shared day, "Now overlaps Then until 31 Oct 2026", for a Then ending inside Now', async () => {
		await openTheWizard(onMidNovember());
		await next();

		await chooseThenEnd("2026-10-31");
		await pickPreset("30 days");

		expect(await theWizard()).toHaveTextContent(
			"Then 2 Oct – 31 Oct 2026 (30 days)",
		);
		expect(await theWizard()).toHaveTextContent(
			"Now 17 Oct – 15 Nov 2026 (30 days, ends today)",
		);
		expect(await theWizard()).toHaveTextContent(
			"Now overlaps Then until 31 Oct 2026",
		);
		expect(await theWizard()).not.toHaveTextContent(SAME_DAYS);
		expect(await theNextButton()).toBeEnabled();
	});

	it('refuses a length the kept history cannot hold with "Lightspeed keeps history from 18 Sep 2026: too little for a 30-day Then and Now. Pick a shorter length or a later end date.", shifting nothing', async () => {
		await openTheWizard(onMidNovember("2026-09-18"));
		await next();

		await pickPreset("30 days");

		expect(await theWizard()).toHaveTextContent(
			tooLittleHistory(LIGHTSPEED_NAME, "18 Sep 2026", 30),
		);
		expect(await theNextButton()).toBeDisabled();
		expect(await theThenLengthField()).toHaveValue(30);
		expect(await theThenEndField()).toHaveValue("2026-10-16");

		await enterNumber(await theThenLengthField(), 29);

		expect(await theWizard()).not.toHaveTextContent(/keeps history from/);
		expect(await theNextButton()).toBeEnabled();
	});

	it('names the Portfolio in the too-little-history line, "Apollo keeps history from 18 Sep 2026"', async () => {
		await openTheWizard(onMidNovember("2026-09-18"), APOLLO);
		await next();

		await enterNumber(await theThenLengthField(), 30);

		expect(await theWizard()).toHaveTextContent(
			tooLittleHistory(APOLLO_NAME, "18 Sep 2026", 30),
		);
	});

	it("names the Then presets for a screen reader", async () => {
		await openTheWizard();
		await next();

		expect(
			within(await theWizard()).getByRole("group", {
				name: "Then length presets",
			}),
		).toBeVisible();
	});

	it("allows no fewer days in the length field than the server's shortest window", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockResolvedValue(aTemplateList({ minimumLengthDays: 21 })),
			}),
		);
		await next();

		expect(await theThenLengthField()).toHaveAttribute("min", "21");
	});
});

describe("Step three: metrics and name", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	it("ticks all four metrics, named in the instance's words", async () => {
		terms.current = {
			...defaultTerms,
			[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
		};
		await openTheWizard();
		await onToTheLastStep();

		await inSequence(
			["Lead Time", "Throughput", "WIP", "Work Item Age"],
			async (name) => {
				expect(await theMetricBox(name)).toBeChecked();
			},
		);
		expect(await theWizard()).not.toHaveTextContent("Cycle Time");
	});

	it("cannot create a report showing no metric", async () => {
		await openTheWizard();
		await onToTheLastStep();

		await inSequence(
			["Cycle Time", "Throughput", "WIP", "Work Item Age"],
			async (name) => {
				await userEvent.click(await theMetricBox(name));
			},
		);

		expect(await theCreateButton()).toBeDisabled();
		expect(await theWizard()).toHaveTextContent(NO_METRIC);
	});

	// The server names every metric it can capture; a metric this version has no panel for would be created unseeable.
	it("offers only the metrics this version can show, whatever else the server offers", async () => {
		const offeredByTheServer: ReportMetricKey[] = [
			"cycle-time",
			"throughput",
			"wip",
			"work-item-age",
			A_LATER_METRIC,
		];
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi.fn().mockResolvedValue({
					...aTemplateList(),
					templates: [
						{
							templateKey: "then-and-now",
							metrics: offeredByTheServer.map((key) => ({ key })),
						},
					],
				}),
			}),
		);
		await onToTheLastStep();

		await inSequence(
			["Cycle Time", "Throughput", "WIP", "Work Item Age"],
			async (name) => {
				expect(await theMetricBox(name)).toBeChecked();
			},
		);
		expect(within(await theWizard()).getAllByRole("checkbox")).toHaveLength(4);
		expect(
			within(await theWizard()).queryByRole("checkbox", {
				name: A_LATER_METRIC,
			}),
		).toBeNull();
	});

	it("names the report after its Then until the name is edited", async () => {
		await openTheWizard();
		await next();
		await chooseThenEnd("2026-07-31");
		await next();

		expect(await theNameField()).toHaveValue(
			"Then & Now — 90 days to 31 Jul 2026",
		);
	});

	it("keeps an edited name when Then changes afterwards", async () => {
		await openTheWizard();
		await onToTheLastStep();
		await userEvent.clear(await theNameField());
		await userEvent.type(await theNameField(), "Engagement start");

		await userEvent.click(
			within(await theWizard()).getByRole("button", { name: "Back" }),
		);
		await chooseThenEnd("2026-07-31");
		await next();

		expect(await theNameField()).toHaveValue("Engagement start");
	});

	it("cannot create a report without a name", async () => {
		await openTheWizard();
		await onToTheLastStep();

		await userEvent.clear(await theNameField());

		expect(await theCreateButton()).toBeDisabled();
	});
});

describe("Creating the report", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	it("creates the report as chosen, opens it, and reports one report created with its Type", async () => {
		const reportService = await openTheWizard();
		await next();
		await chooseThenEnd("2026-07-31");
		await next();

		await userEvent.click(await theCreateButton());

		await waitFor(() =>
			expect(mockNavigate).toHaveBeenCalledWith(
				`/levels/1/units/${LIGHTSPEED.id}/reports/${ENGAGEMENT_START_ID}`,
			),
		);
		expect(reportService.createReport).toHaveBeenCalledWith(LIGHTSPEED, {
			templateKey: "then-and-now",
			name: "Then & Now — 90 days to 31 Jul 2026",
			shownMetricKeys: ["cycle-time", "throughput", "wip", "work-item-age"],
			thenAndNow: {
				thenEndDate: "2026-07-31",
				thenLengthDays: 90,
			},
		});
		expect(theCreatedReport(reportService).thenAndNow).not.toHaveProperty(
			"nowLengthDays",
		);
		expect(reportUsage).toHaveBeenCalledWith({
			name: "ReportCreated",
			reportTemplate: "ThenAndNow",
		});
	});

	it("shows that the report is being created and holds every input still meanwhile", async () => {
		const held = deferred<number>();
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi.fn().mockReturnValue(held.promise),
			}),
		);
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());

		expect(within(await theWizard()).getByRole("progressbar")).toBeVisible();
		expect(await theNameField()).toBeDisabled();
		expect(await theCreateButton()).toBeDisabled();
	});

	it("keeps every input and reports nothing when creating fails", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi
					.fn()
					.mockRejectedValue(new Error("the network dropped")),
			}),
		);
		await onToTheLastStep();
		await userEvent.clear(await theNameField());
		await userEvent.type(await theNameField(), "Engagement start");

		await userEvent.click(await theCreateButton());

		expect(await within(await theWizard()).findByRole("alert")).toBeVisible();
		expect(await theNameField()).toHaveValue("Engagement start");
		expect(await theNameField()).toBeEnabled();
		expect(mockNavigate).not.toHaveBeenCalled();
		expect(reportUsage).not.toHaveBeenCalled();
	});

	// Somebody else may have created the one report Community allows while this wizard was open.
	it("says the cap was reached when the server refuses for it", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi
					.fn()
					.mockRejectedValue(aRefusal(403, "report-cap-reached")),
			}),
		);
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());

		expect(
			await within(await theWizard()).findByRole("alert"),
		).toHaveTextContent(CAP_SENTENCE);
		expect(reportUsage).not.toHaveBeenCalled();
	});

	// The oldest kept day moves on at midnight; a wizard left open overnight can still be refused.
	it('names the owner and the oldest kept day the server refuses Then with, "Lightspeed keeps history from 3 Oct 2025", not the one the wizard was opened with', async () => {
		const reportService = await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi
					.fn()
					.mockRejectedValue(aRefusal(400, "then-before-cutoff", "2025-10-03")),
			}),
		);
		await onToTheLastStep();
		const templatesAskedFor = vi.mocked(reportService.getTemplates).mock.calls
			.length;

		await userEvent.click(await theCreateButton());

		expect(
			await within(await theWizard()).findByRole("alert"),
		).toHaveTextContent(tooLittleHistory(LIGHTSPEED_NAME, "3 Oct 2025", 90));
		await waitFor(() =>
			expect(reportService.getTemplates).toHaveBeenCalledTimes(
				templatesAskedFor + 1,
			),
		);
	});

	it("creates nothing and reports nothing when the wizard is closed", async () => {
		const reportService = await openTheWizard();
		await onToTheLastStep();

		await userEvent.click(
			within(await theWizard()).getByRole("button", { name: "Cancel" }),
		);

		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(reportService.createReport).not.toHaveBeenCalled();
		expect(reportUsage).not.toHaveBeenCalled();
	});

	it("holds the wizard open, with Cancel and Back disabled, while the report is being created", async () => {
		const held = deferred<number>();
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi.fn().mockReturnValue(held.promise),
			}),
		);
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());
		const wizard = await theWizard();
		await userEvent.keyboard("{Escape}");

		expect(
			within(wizard).getByRole("button", { name: "Cancel" }),
		).toBeDisabled();
		expect(within(wizard).getByRole("button", { name: "Back" })).toBeDisabled();
		expect(screen.getByRole("dialog")).toBeVisible();
	});

	it("says a name can be at most 200 characters when the server refuses it for its length", async () => {
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi.fn().mockRejectedValue(aRefusal(400, "name-too-long")),
			}),
		);
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());

		expect(
			await within(await theWizard()).findByRole("alert"),
		).toHaveTextContent("A report name can be at most 200 characters.");
	});

	it("takes no more than 200 characters for the name", async () => {
		await openTheWizard();
		await onToTheLastStep();

		expect(await theNameField()).toHaveAttribute("maxlength", "200");
	});

	it("closes and asks for the list again once the report is created", async () => {
		const reportService = await openTheWizard();
		await onToTheLastStep();
		const listsAskedFor = vi.mocked(reportService.getReports).mock.calls.length;

		await userEvent.click(await theCreateButton());

		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(reportService.getReports).toHaveBeenCalledTimes(listsAskedFor + 1);
	});

	it("has the Reports page's list of every report read again once the report is created", async () => {
		const reportService = aReportService({
			getReports: vi.fn().mockResolvedValue(aReportList([])),
		});
		renderWithReports(
			<>
				<ReportsTab owner={LIGHTSPEED} />
				<TheReportsPageList />
			</>,
			{ reportService, owner: LIGHTSPEED },
		);
		await waitFor(() =>
			expect(reportService.getAllReports).toHaveBeenCalledTimes(1),
		);
		await userEvent.click(
			await screen.findByRole("button", { name: "Create Report" }),
		);
		await theWizard();
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());

		await waitFor(() =>
			expect(reportService.getAllReports).toHaveBeenCalledTimes(2),
		);
	});

	it.each([
		["a refusal for another reason", aRefusal(400, "name-too-long")],
		["a failure that is no refusal", new Error("the network dropped")],
	])(
		"asks for the bounds again only when Then is refused for the oldest kept day, not after %s",
		async (_, failure) => {
			const reportService = await openTheWizard(
				aReportService({
					getReports: vi.fn().mockResolvedValue(aReportList([])),
					createReport: vi.fn().mockRejectedValue(failure),
				}),
			);
			await onToTheLastStep();
			const templatesAskedFor = vi.mocked(reportService.getTemplates).mock.calls
				.length;

			await userEvent.click(await theCreateButton());

			expect(await within(await theWizard()).findByRole("alert")).toBeVisible();
			expect(reportService.getTemplates).toHaveBeenCalledTimes(
				templatesAskedFor,
			);
		},
	);

	it("takes back what the last refusal said while creating again", async () => {
		const held = deferred<number>();
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				createReport: vi
					.fn()
					.mockRejectedValueOnce(aRefusal(400, "name-too-long"))
					.mockReturnValue(held.promise),
			}),
		);
		await onToTheLastStep();
		await userEvent.click(await theCreateButton());
		expect(await within(await theWizard()).findByRole("alert")).toBeVisible();
		const create = await theCreateButton();
		await waitFor(() => expect(create).toBeEnabled());

		await userEvent.click(create);

		await waitFor(() =>
			expect(
				within(screen.getByRole("dialog")).queryByRole("alert"),
			).toBeNull(),
		);
	});
});

describe("The wizard's steps", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	it("names its steps Type, Then and Metrics & name, with no Now step", async () => {
		await openTheWizard();

		await inSequence(["Type", "Then", "Metrics & name"], async (step) => {
			expect(within(await theWizard()).getByText(step)).toBeVisible();
		});
		expect(
			within(await theWizard()).queryByText("Now", { exact: true }),
		).toBeNull();
	});

	it("offers no way back from the first step", async () => {
		await openTheWizard();

		expect(
			within(await theWizard()).queryByRole("button", { name: "Back" }),
		).toBeNull();
	});

	it("is named Create Report and offers Create only on its last step", async () => {
		await openTheWizard();

		expect(screen.getByRole("dialog", { name: "Create Report" })).toBeVisible();
		expect(
			within(await theWizard()).queryByRole("button", { name: CREATE }),
		).toBeNull();
	});

	it("asks the server for today's bounds every time it opens", async () => {
		const reportService = await openTheWizard();
		await userEvent.click(
			within(await theWizard()).getByRole("button", { name: "Cancel" }),
		);
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

		await userEvent.click(
			await screen.findByRole("button", { name: "Create Report" }),
		);
		await theWizard();

		await waitFor(() =>
			expect(reportService.getTemplates).toHaveBeenCalledTimes(2),
		);
	});

	it("starts Then on the 90-day preset, and keeps it when that preset is clicked again", async () => {
		await openTheWizard();
		await next();
		const ninetyDays = within(await theWizard()).getByRole("button", {
			name: "90 days",
		});

		expect(ninetyDays).toHaveAttribute("aria-pressed", "true");

		await userEvent.click(ninetyDays);

		expect(await theThenLengthField()).toHaveValue(90);
	});
});

describe("The wizard while its bounds are read", () => {
	beforeEach(() => {
		reportUsage.mockClear();
		mockNavigate.mockClear();
		terms.current = { ...defaultTerms };
	});

	afterEach(() => focusManager.setFocused(undefined));

	const theNextButton = async () =>
		within(await theWizard()).getByRole("button", { name: "Next" });

	it("keeps its step when the window regains focus, asking for no bounds again", async () => {
		const reportService = await openTheWizard();
		await next();
		await theThenLengthField();

		await actAndSettle(() => {
			focusManager.setFocused(false);
			focusManager.setFocused(true);
		});

		expect(reportService.getTemplates).toHaveBeenCalledTimes(1);
		expect(await theThenLengthField()).toBeVisible();
	});

	it("holds Next on reopening until today's bounds have been read again", async () => {
		const reread = deferred<ReturnType<typeof aTemplateList>>();
		await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockResolvedValueOnce(aTemplateList())
					.mockReturnValue(reread.promise),
			}),
		);
		await waitFor(async () => expect(await theNextButton()).toBeEnabled());
		await userEvent.click(
			within(await theWizard()).getByRole("button", { name: "Cancel" }),
		);
		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

		await userEvent.click(
			await screen.findByRole("button", { name: "Create Report" }),
		);

		expect(await theNextButton()).toBeDisabled();
		expect(within(await theWizard()).getByRole("progressbar")).toBeVisible();
	});

	it("offers no Create while the bounds are read again after a refusal for the oldest kept day", async () => {
		const reread = deferred<ReturnType<typeof aTemplateList>>();
		const reportService = await openTheWizard(
			aReportService({
				getReports: vi.fn().mockResolvedValue(aReportList([])),
				getTemplates: vi
					.fn()
					.mockResolvedValueOnce(aTemplateList())
					.mockReturnValue(reread.promise),
				createReport: vi
					.fn()
					.mockRejectedValue(aRefusal(400, "then-before-cutoff", "2025-10-03")),
			}),
		);
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());
		await waitFor(() =>
			expect(reportService.getTemplates).toHaveBeenCalledTimes(2),
		);

		expect(
			within(await theWizard()).queryByRole("button", { name: CREATE }),
		).toBeNull();

		await act(async () =>
			reread.resolve(aTemplateList({ earliestStart: "2025-10-03" })),
		);

		expect(await theCreateButton()).toBeVisible();
	});

	it("reads only its own owner's list again once the report is created", async () => {
		const anotherOwnersList = reportsQueryKeyOf(APOLLO);
		const { queryClient } = renderWithReports(
			<ReportsTab owner={LIGHTSPEED} />,
			{
				reportService: aReportService({
					getReports: vi.fn().mockResolvedValue(aReportList([])),
				}),
			},
		);
		queryClient.setQueryData(anotherOwnersList, aReportList([]));
		await userEvent.click(
			await screen.findByRole("button", { name: "Create Report" }),
		);
		await onToTheLastStep();

		await userEvent.click(await theCreateButton());

		await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		expect(queryClient.getQueryState(anotherOwnersList)?.isInvalidated).toBe(
			false,
		);
	});
});
