import { screen, waitFor, within } from "@testing-library/react";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../../../services/Api/ApiServiceContext";
import {
	anOwnerToCreateOn,
	createCount,
	created,
	creationOptionsFor,
	pickOwner,
	ZENITH,
} from "../../../../../tests/BulkReportsTestKit";
import {
	createMockApiServiceContext,
	createMockLevelService,
} from "../../../../../tests/MockApiServiceProvider";
import {
	A_LATER_METRIC,
	ALL_FOUR_METRICS,
	anOfferedMetric,
	aReportsApi,
	aTemplateList,
	ENGAGEMENT_START_ID,
	enterName,
	everySection,
	LIGHTSPEED,
	NOT_CAPTURED,
	renderWithReports,
	theEngagementStartReport,
} from "../../../../../tests/ReportsTestKit";
import {
	closeThePicker,
	INCLUDE_NOTES,
	NO_SECTIONS_YET,
	openThePicker,
	press,
	theAddableSections,
	theBoxes,
	theLinesOfThePicker,
	theRenamedTerms,
	theSectionsInTheReport,
	theSpokenLine,
	timesThePickerSays,
	WITH_NAMES,
} from "../../../../../tests/SectionsOfAMadeUpType";
import BulkReportWizard from "../../../all/BulkReportWizard";
import type {
	IReport,
	IReportSection,
	IReportTemplates,
} from "../../../models/Report";
import type { IReportsApi } from "../../../ReportsApi";
import ReportWizard from "../ReportWizard";

/**
 * The sections of a Then & Now report, through the wizard for one unit, for editing and for several units: what the
 * step lists, and what is sent. A removed metric is only hidden, so its numbers and values are there when it is added
 * again.
 */

vi.mock(
	"../../../../../services/TerminologyContext",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../../../services/TerminologyContext")
		>()),
		useTerminology: () => theRenamedTerms(),
	}),
);

vi.mock(
	"../../../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => vi.fn(),
	}),
);

const THE_FIVE = [
	"Lead Time",
	"Delivery Rate",
	"Open Work",
	"Work Item Age",
	"Arrivals",
];

const offeringTheFive = (
	...more: IReportTemplates["templates"][number]["metrics"]
): IReportTemplates => ({
	...aTemplateList(),
	templates: [
		{
			templateKey: "then-and-now",
			metrics: [
				...[...ALL_FOUR_METRICS, "arrivals" as const].map(anOfferedMetric),
				...more,
			],
		},
	],
});

const pressNext = async (user: UserEvent) => {
	const next = await screen.findByRole("button", { name: "Next" });
	await waitFor(() => expect(next).toBeEnabled());
	await user.click(next);
};

const createANewReport = async () => {
	const user = userEvent.setup();
	const createReport = vi
		.fn<IReportsApi["createReport"]>()
		.mockResolvedValue(ENGAGEMENT_START_ID);
	renderWithReports(<ReportWizard owner={LIGHTSPEED} onClose={vi.fn()} />, {
		reportsApi: aReportsApi({
			getTemplates: vi.fn().mockResolvedValue(offeringTheFive()),
			createReport,
		}),
	});
	await pressNext(user);
	await pressNext(user);
	await screen.findByRole("textbox", { name: "Name" });
	const send = async () => {
		await press(user, "Create");
		await waitFor(() => expect(createReport).toHaveBeenCalledTimes(1));
		return createReport.mock.calls[0][1];
	};
	return { user, send };
};

const edit = async (report: IReport, templates = offeringTheFive()) => {
	const user = userEvent.setup();
	const editReport = vi
		.fn<IReportsApi["editReport"]>()
		.mockResolvedValue(report);
	renderWithReports(
		<ReportWizard owner={LIGHTSPEED} onClose={vi.fn()} editing={report} />,
		{
			reportsApi: aReportsApi({
				getTemplates: vi.fn().mockResolvedValue(templates),
				editReport,
			}),
		},
	);
	await screen.findByRole("textbox", { name: "Name" });
	const send = async () => {
		await press(user, "Save");
		await waitFor(() => expect(editReport).toHaveBeenCalledTimes(1));
		return editReport.mock.calls[0][2];
	};
	return { user, send };
};

const createForSeveralUnits = async () => {
	const user = userEvent.setup();
	const createReportsInBulk = vi
		.fn<IReportsApi["createReportsInBulk"]>()
		.mockResolvedValue([created(ZENITH, 501)]);
	const reportsApi = aReportsApi({ createReportsInBulk });
	renderWithReports(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				reportsApi,
				levelService: createMockLevelService(),
			})}
		>
			<BulkReportWizard
				options={creationOptionsFor(anOwnerToCreateOn(ZENITH))}
				isLeafUnitAdmin={() => true}
				isUpperUnitAdmin={() => true}
				ownersStatus="ready"
				onRetryOwners={vi.fn()}
				retrying={false}
				onRetry={vi.fn()}
				onClose={vi.fn()}
			/>
		</ApiServiceContext.Provider>,
		{ reportsApi },
	);
	await pressNext(user);
	await pressNext(user);
	await screen.findByRole("textbox", { name: "Name" });
	const send = async () => {
		await pressNext(user);
		await screen.findByRole("checkbox", { name: ZENITH.name });
		await pickOwner(user, ZENITH);
		await press(user, createCount(1));
		await waitFor(() => expect(createReportsInBulk).toHaveBeenCalledTimes(1));
		return createReportsInBulk.mock.calls[0][0];
	};
	return { user, send };
};

/** The ticked numbers beside a section's name, or that it shows none to choose. */
const theNumbersOf = (section: string): string[] | string => {
	const group = screen.queryByRole("group", { name: section });
	return group === null
		? "nothing to choose"
		: within(group)
				.getAllByRole<HTMLInputElement>("checkbox")
				.filter((box) => box.checked)
				.map((box) => box.labels?.[0]?.textContent ?? "");
};

const readingOfSent = (sections: IReportSection[] | undefined): string[] =>
	(sections ?? []).map(
		({ id, metricSettings }) =>
			`${id}: ${metricSettings?.numbers.join(" ") ?? "every number"}`,
	);

const theBoxesInFrontOfASection = () =>
	theBoxes().filter((box) => THE_FIVE.includes(box));

const tick = async (user: UserEvent, box: string) =>
	user.click(screen.getByRole("checkbox", { name: box }));

describe("the sections of a new Then & Now report", () => {
	it("are its five metrics with their numbers, and are not sent while nobody touched them", async () => {
		const { send } = await createANewReport();

		expect(theSectionsInTheReport()).toEqual(THE_FIVE);
		expect(theBoxesInFrontOfASection()).toEqual([]);
		expect(THE_FIVE.map(theNumbersOf)).toEqual([
			["85th", "50th"],
			["Total", "Per day"],
			["Median", "Max"],
			["Median", "Max"],
			["Total", "Per day"],
		]);

		const sent = await send();
		expect(new Set(sent.shownMetricKeys)).toEqual(
			new Set([...ALL_FOUR_METRICS, "arrivals"]),
		);
		expect(sent).not.toHaveProperty("sections");
	});

	it("come back at the end with the numbers they had, when removed and added again from a plain list", async () => {
		const { user, send } = await createANewReport();
		await user.click(
			within(screen.getByRole("group", { name: "Lead Time" })).getByRole(
				"checkbox",
				{ name: "50th" },
			),
		);

		await press(user, "Remove Lead Time");
		expect(theSectionsInTheReport()).toEqual(THE_FIVE.slice(1));
		expect(theNumbersOf("Lead Time")).toBe("nothing to choose");

		await openThePicker(user);
		expect(theAddableSections()).toEqual(["Lead Time"]);
		expect(timesThePickerSays("in report")).toBe(4);
		expect(
			theLinesOfThePicker("Lead Time", "Arrivals", "Other", "(5)"),
		).toEqual(["Lead Time", "Arrivals"]);
		await press(user, "Add Lead Time");
		await closeThePicker(user);

		expect(theSectionsInTheReport()).toEqual([
			...THE_FIVE.slice(1),
			"Lead Time",
		]);
		expect(theNumbersOf("Lead Time")).toEqual(["85th"]);
		const sent = await send();
		expect(readingOfSent(sent.sections)).toEqual([
			"throughput: total perDay",
			"wip: median max",
			"work-item-age: median max",
			"arrivals: total perDay",
			"cycle-time: p85",
		]);
		expect(sent.shownMetricKeys).toContain("cycle-time");
	});

	it("move past those in the report only; a removed one is still sent in its place, but not as shown", async () => {
		const { user, send } = await createANewReport();

		await press(user, "Remove Delivery Rate");
		await press(user, "Move Open Work up");

		expect(theSpokenLine()).toContain("Open Work is now 1 of 4");
		expect(theSectionsInTheReport()).toEqual([
			"Open Work",
			"Lead Time",
			"Work Item Age",
			"Arrivals",
		]);
		const sent = await send();
		expect(readingOfSent(sent.sections)).toEqual([
			"wip: median max",
			"throughput: total perDay",
			"cycle-time: p85 p50",
			"work-item-age: median max",
			"arrivals: total perDay",
		]);
		expect(new Set(sent.shownMetricKeys)).toEqual(
			new Set(["wip", "cycle-time", "work-item-age", "arrivals"]),
		);
	});
});

describe("the sections of a Then & Now report being edited", () => {
	it("are the shown ones alone, and renaming the report changes none of them", async () => {
		const { send } = await edit(
			theEngagementStartReport({ shownMetricKeys: ["wip", "cycle-time"] }),
		);
		expect(theSectionsInTheReport()).toEqual(["Lead Time", "Open Work"]);
		expect(theBoxesInFrontOfASection()).toEqual([]);

		await enterName("Since August");

		expect(await send()).toEqual({
			name: "Since August",
			shownMetricKeys: ["wip", "cycle-time"],
			concurrencyToken: "token-1",
		});
	});

	it("can be removed but not added when the report never captured them, and the picker says so", async () => {
		const report = theEngagementStartReport();
		const { throughput: _, ...captured } = report.thenAndNow.metrics;
		const { user } = await edit({
			...report,
			thenAndNow: { ...report.thenAndNow, metrics: captured },
		});

		await press(user, "Remove Delivery Rate");
		await press(user, "Remove Open Work");
		await openThePicker(user);

		expect(theAddableSections()).toEqual(["Open Work"]);
		expect(timesThePickerSays(NOT_CAPTURED)).toBe(2);
		expect(timesThePickerSays("in report")).toBe(2);
	});

	const LATER_SECTION: IReportSection = {
		id: A_LATER_METRIC,
		metricSettings: { numbers: ["mode"] },
	};
	const [first, ...rest] = everySection();
	const withALaterMetric = (...shownToo: IReport["shownMetricKeys"]): IReport =>
		theEngagementStartReport({
			sections: [first, LATER_SECTION, ...rest],
			shownMetricKeys: [...shownToo, A_LATER_METRIC],
		});
	const offeringALaterMetric = offeringTheFive({
		key: A_LATER_METRIC,
		numbers: ["mode"],
		startingNumbers: ["mode"],
	});

	it("leave out a metric this version cannot show, which stays as stored while the others move", async () => {
		const { user, send } = await edit(
			withALaterMetric("cycle-time", "wip"),
			offeringALaterMetric,
		);
		expect(theSectionsInTheReport()).toEqual(["Lead Time", "Open Work"]);

		await press(user, "Move Open Work up");
		await press(user, "Remove Lead Time");
		await openThePicker(user);
		expect(theLinesOfThePicker(A_LATER_METRIC)).toEqual([]);
		await closeThePicker(user);

		const sent = await send();
		expect(sent.sections?.map(({ id }) => id)).toEqual([
			"wip",
			A_LATER_METRIC,
			"throughput",
			"cycle-time",
			"work-item-age",
			"arrivals",
		]);
		expect(sent.sections).toContainEqual(LATER_SECTION);
		expect(new Set(sent.shownMetricKeys)).toEqual(
			new Set(["wip", A_LATER_METRIC]),
		);
	});

	it("come last with their own numbers when a hidden one is added and nothing else was touched, and all are sent", async () => {
		const LEAD_TIME: IReportSection = {
			id: "cycle-time",
			metricSettings: { numbers: ["p70"] },
		};
		const { user, send } = await edit(
			theEngagementStartReport({
				sections: [LEAD_TIME, LATER_SECTION, ...rest],
				shownMetricKeys: ["wip", A_LATER_METRIC],
			}),
			offeringALaterMetric,
		);

		await openThePicker(user);
		await press(user, "Add Lead Time");
		await closeThePicker(user);

		expect(theSectionsInTheReport()).toEqual(["Open Work", "Lead Time"]);
		expect(theNumbersOf("Lead Time")).toEqual(["70th"]);
		const sent = await send();
		expect(sent.sections).toEqual([LATER_SECTION, ...rest, LEAD_TIME]);
		expect(new Set(sent.shownMetricKeys)).toEqual(
			new Set(["wip", A_LATER_METRIC, "cycle-time"]),
		);
	});

	it("are none yet when only such a metric is shown, and the report cannot be saved", async () => {
		await edit(withALaterMetric(), offeringALaterMetric);

		expect(screen.getByText(NO_SECTIONS_YET)).toBeVisible();
		expect(screen.getByRole("button", { name: "Save" })).toBeDisabled();
	});
});

describe("the sections of a Then & Now report for several units", () => {
	it("are removed as in the wizard for one unit, and every unit gets the rest", async () => {
		const { user, send } = await createForSeveralUnits();
		expect(theSectionsInTheReport()).toEqual(THE_FIVE.slice(0, 4));
		expect(theBoxesInFrontOfASection()).toEqual([]);

		await press(user, "Remove Open Work");

		const sent = await send();
		expect(new Set(sent.shownMetricKeys)).toEqual(
			new Set(["cycle-time", "throughput", "work-item-age"]),
		);
	});
});

describe("the choice for the notes in the PDF", () => {
	it("is sent with a new report once touched", async () => {
		const { user, send } = await createANewReport();

		await tick(user, INCLUDE_NOTES);
		await tick(user, WITH_NAMES);

		expect(await send()).toHaveProperty("notesInPdf", "WITHOUT_NAMES");
	});

	it("starts as the edited report has it, and is sent once touched", async () => {
		const { user, send } = await edit(
			theEngagementStartReport({ notesInPdf: "WITHOUT_NAMES" }),
		);
		expect(screen.getByRole("checkbox", { name: INCLUDE_NOTES })).toBeChecked();
		expect(
			screen.getByRole("checkbox", { name: WITH_NAMES }),
		).not.toBeChecked();

		await tick(user, WITH_NAMES);

		expect(await send()).toHaveProperty("notesInPdf", "WITH_NAMES");
	});

	it("is sent once for all when a report is created for several units", async () => {
		const { user, send } = await createForSeveralUnits();

		await tick(user, INCLUDE_NOTES);

		expect(await send()).toHaveProperty("notesInPdf", "WITH_NAMES");
	});
});
