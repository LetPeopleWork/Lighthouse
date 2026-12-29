import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { takeWhatWasNoticed } from "../../../../../services/UsageData/usageDataBuffer";
import {
	CHECKOUT,
	openTheReportsPage,
	openTheReportsTab,
	PAYMENTS,
	type ServerOfAReport,
	theNewReportIsOpenOn,
	theReportsAskedFor,
	theServerAnswers,
} from "../../../../../tests/MetricsReportKit";
import { readingOf } from "../../../../../tests/ReportsTestKit";
import {
	closeThePicker,
	INCLUDE_NOTES,
	NO_SECTIONS_YET,
	openThePicker,
	press,
	searchFor,
	theAddableSections,
	thePicker,
	theSectionsInTheReport,
	timesThePickerSays,
} from "../../../../../tests/SectionsOfAMadeUpType";
import type { IReportOwner } from "../../../models/Report";

/**
 * Creating a metrics report: the type, then how many days back, then the charts and the name. The wizard is opened from
 * the Reports tab of a unit; what it sends is read off the request that leaves the browser.
 */
const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const METRICS = "Metrics";
const THEN_AND_NOW = "Then & Now";
const WRONG_DAYS = "Choose 1 to 3650 days";

const theWizard = () => screen.getByRole("dialog");

/** A type on the first step, by the title its text starts with. */
const theType = (title: string) =>
	within(theWizard()).getByRole("radio", {
		name: (name) => name.startsWith(title),
	});

const openTheWizard = async (
	server: ServerOfAReport = {},
	owner: IReportOwner = CHECKOUT,
) => {
	const user = userEvent.setup();
	theServerAnswers(network, server);
	openTheReportsTab(owner);
	const create = await screen.findByRole("button", { name: "Create Report" });
	await waitFor(() => expect(create).toBeEnabled());
	await user.click(create);
	await within(theWizard()).findAllByRole("radio");
	return user;
};

const choose = async (user: UserEvent, title: string) => {
	await user.click(theType(title));
	expect(theType(title)).toBeChecked();
};

const goOn = (user: UserEvent) => press(user, "Next");
const goBack = (user: UserEvent) => press(user, "Back");

/** The one field of the step for the time range. */
const theDaysBack = (): HTMLElement => {
	const fields = [
		...within(theWizard()).queryAllByRole("spinbutton"),
		...within(theWizard()).queryAllByRole("textbox"),
	];
	expect(fields).toHaveLength(1);
	expect(fields[0]).toHaveAccessibleName(
		expect.stringMatching(/time range|days back/i),
	);
	return fields[0];
};

const enterDaysBack = (days: string) =>
	fireEvent.change(theDaysBack(), { target: { value: days } });

const theName = () =>
	within(theWizard()).getByRole<HTMLInputElement>("textbox", { name: "Name" });

const enterName = (name: string) =>
	fireEvent.change(theName(), { target: { value: name } });

const theNotesChoice = () =>
	screen.getByRole("checkbox", { name: INCLUDE_NOTES });

const openTheSectionsStep = async (
	server?: ServerOfAReport,
	owner?: IReportOwner,
) => {
	const user = await openTheWizard(server, owner);
	await choose(user, METRICS);
	await goOn(user);
	await goOn(user);
	return user;
};

/** Presses Create and answers the one report asked for, once it is open. */
const create = async (user: UserEvent) => {
	await press(user, "Create");
	expect(await screen.findByText(theNewReportIsOpenOn(CHECKOUT))).toBeVisible();
	const asked = theReportsAskedFor(network);
	expect(asked).toHaveLength(1);
	return asked[0];
};

const theCreationsReported = () =>
	takeWhatWasNoticed()
		.filter(({ name }) => name === "ReportCreated")
		.map(({ noticedAt: _, ...event }) => event);

/** The headings of the open picker and what can be added under each, from top to bottom. */
const theGroupsOfThePicker = (): string[] =>
	[...thePicker().querySelectorAll<HTMLElement>("*")].flatMap((element) => {
		const text = readingOf(element);
		if (element.childElementCount === 0 && / \(\d+\)$/.test(text)) {
			return [text];
		}
		const label = element.getAttribute("aria-label") ?? "";
		return label.startsWith("Add ") ? [label.replace("Add ", "- ")] : [];
	});

beforeEach(() => {
	network.mockReset();
	takeWhatWasNoticed();
});

describe("Creating a metrics report", () => {
	it("goes from Type to Start to Sections, starts with 90 days and no chart, and sends the days and the charts as they are listed", async () => {
		const user = await openTheWizard();

		await choose(user, METRICS);
		expect(readingOf(theWizard())).toContain(
			"The charts you pick, always up to date.",
		);
		expect(readingOf(theWizard())).toMatch(
			/^Create Report1?Type2?Start3?Sections(?!4)/,
		);
		await goOn(user);
		expect(theDaysBack()).toHaveDisplayValue("90");
		expect(readingOf(theWizard())).toMatch(
			/Time range.*days back, ending today/,
		);
		enterDaysBack("30");
		await goOn(user);

		expect(screen.getByText(NO_SECTIONS_YET)).toBeVisible();
		expect(screen.getByRole("button", { name: "Create" })).toBeDisabled();
		await openThePicker(user);
		expect(timesThePickerSays("in report")).toBe(0);
		await press(user, "Add Cycle Time Scatterplot");
		await press(user, "Add Work Item Aging");
		await press(user, "Add Cycle Time Scatterplot");
		await press(user, "Add Work Items Completed");
		expect(timesThePickerSays("in report")).toBe(3);
		expect(theAddableSections()).toHaveLength(22);
		await closeThePicker(user);
		expect(theSectionsInTheReport()).toEqual([
			"Cycle Time Scatterplot",
			"Work Item Aging",
			"Cycle Time Scatterplot 2",
			"Work Items Completed",
		]);
		await press(user, "Remove Cycle Time Scatterplot");
		await press(user, "Move Work Items Completed up");
		expect(theSectionsInTheReport()).toEqual([
			"Work Item Aging",
			"Work Items Completed",
			"Cycle Time Scatterplot",
		]);

		expect(await create(user)).toEqual({
			unit: { level: 1, number: 7 },
			report: {
				templateKey: "metrics",
				name: "Metrics, last 30 days",
				shownMetricKeys: [],
				metrics: {
					daysBack: 30,
					sections: [
						{ chart: "work-item-aging" },
						{ chart: "throughput" },
						{ chart: "cycle-time-scatterplot" },
					],
				},
			},
		});
		expect(theCreationsReported()).toEqual([
			{ name: "ReportCreated", reportTemplate: "Metrics" },
		]);
	});

	it("goes on only with a whole number of days from 1 to 3650, and says so at the field for any other", async () => {
		const user = await openTheWizard();
		await choose(user, METRICS);
		await goOn(user);

		const next = () => screen.getByRole("button", { name: "Next" });
		for (const refused of ["0", "3651", "-5", "1.5", ""]) {
			enterDaysBack(refused);
			expect(next(), `"${refused}" days back`).toBeDisabled();
			expect(theDaysBack()).toHaveAccessibleDescription(WRONG_DAYS);
		}
		for (const accepted of ["1", "3650"]) {
			enterDaysBack(accepted);
			expect(next(), `"${accepted}" days back`).toBeEnabled();
			expect(readingOf(theWizard())).not.toContain(WRONG_DAYS);
		}
	});

	it("names the report after its days until the user names it", async () => {
		const user = await openTheSectionsStep();

		expect(theName()).toHaveValue("Metrics, last 90 days");
		await goBack(user);
		enterDaysBack("1");
		await goOn(user);
		expect(theName()).toHaveValue("Metrics, last day");
		enterName("How we are doing");
		await goBack(user);
		enterDaysBack("60");
		await goOn(user);

		expect(theName()).toHaveValue("How we are doing");
	});

	it.each<{
		unit: string;
		owner: IReportOwner;
		renamed?: Record<string, string>;
		offered: string[];
	}>([
		{
			unit: "of the lowest level, in the organisation's own words",
			owner: CHECKOUT,
			renamed: {
				[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
				[TERMINOLOGY_KEYS.THROUGHPUT]: "Delivery Rate",
				[TERMINOLOGY_KEYS.WORK_IN_PROGRESS]: "Open Work",
				[TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Days Open",
				[TERMINOLOGY_KEYS.BLOCKED]: "Stuck",
				[TERMINOLOGY_KEYS.SLE]: "Promise",
			},
			offered: [
				"Flow Metrics (10)",
				"- Lead Time Scatterplot",
				"- Work Item Aging",
				"- Work Items Completed",
				"- Work Items In Progress Over Time",
				"- Work Items Total Days Open Over Time",
				"- Work Items Started",
				"- Simplified Cumulative Flow Diagram",
				"- Load Balance Matrix",
				"- Cumulative Time per State",
				"- Stuck Over Time",
				"Predictability (9)",
				"- Predictability Score",
				"- Percentiles Over Time",
				"- Within Promise Over Time",
				"- PBC Over Time",
				"- Delivery Rate Process Behaviour Chart",
				"- Arrivals Process Behaviour Chart",
				"- Open Work Process Behaviour Chart",
				"- Total Days Open Process Behaviour Chart",
				"- Lead Time Process Behaviour Chart",
				"Features (3)",
				"- Work Distribution",
				"- Features Size",
				"- Estimation vs. Lead Time",
			],
		},
		{
			unit: "of an upper level, in the words of that level",
			owner: PAYMENTS,
			offered: [
				"Flow Metrics (10)",
				"- Cycle Time Scatterplot",
				"- Work Item Aging",
				"- Initiatives Completed",
				"- Initiatives In Progress Over Time",
				"- Initiatives Total Work Item Age Over Time",
				"- Initiatives Started",
				"- Simplified Cumulative Flow Diagram",
				"- Load Balance Matrix",
				"- Cumulative Time per State",
				"- Blocked Over Time",
				"Predictability (10)",
				"- Predictability Score",
				"- Percentiles Over Time",
				"- Within SLE Over Time",
				"- PBC Over Time",
				"- Throughput Process Behaviour Chart",
				"- Arrivals Process Behaviour Chart",
				"- Work In Progress Process Behaviour Chart",
				"- Total Work Item Age Process Behaviour Chart",
				"- Cycle Time Process Behaviour Chart",
				"- Initiatives Size Process Behaviour Chart",
				"Initiatives (3)",
				"- Work Distribution",
				"- Initiatives Size",
				"- Estimation vs. Cycle Time",
			],
		},
	])(
		"offers the charts on the Metrics tab of a unit $unit, in the same groups",
		async ({ owner, renamed, offered }) => {
			const user = await openTheSectionsStep({ renamed }, owner);
			await openThePicker(user);

			await waitFor(() => expect(theGroupsOfThePicker()).toEqual(offered));
		},
	);

	it("finds every chart about the age of the Work Items by the word the organisation has for it", async () => {
		const user = await openTheSectionsStep({
			renamed: { [TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Waiting Age" },
		});
		await openThePicker(user);

		await searchFor(user, "waiting age");

		await waitFor(() =>
			expect(theAddableSections()).toEqual([
				"Work Items Total Waiting Age Over Time",
				"Total Waiting Age Process Behaviour Chart",
			]),
		);
	});

	it("starts anew when the type changes, and keeps only the choice about notes, which it sends", async () => {
		const user = await openTheSectionsStep();
		await openThePicker(user);
		await press(user, "Add Load Balance Matrix");
		await closeThePicker(user);
		enterName("Our charts");
		await user.click(theNotesChoice());

		await goBack(user);
		await goBack(user);
		await choose(user, THEN_AND_NOW);
		await goOn(user);
		await goOn(user);
		expect(theSectionsInTheReport()).toHaveLength(5);
		expect(theSectionsInTheReport()).not.toContain("Load Balance Matrix");
		expect(theName().value).toMatch(/^Then & Now — 90 days/);
		expect(theNotesChoice()).toBeChecked();

		await goBack(user);
		await goBack(user);
		await choose(user, METRICS);
		await goOn(user);
		await goOn(user);
		expect(screen.getByText(NO_SECTIONS_YET)).toBeVisible();
		expect(theName()).toHaveValue("Metrics, last 90 days");
		await openThePicker(user);
		await press(user, "Add Work Distribution");
		await closeThePicker(user);
		enterName("Flow review");

		expect((await create(user)).report).toEqual({
			templateKey: "metrics",
			name: "Flow review",
			shownMetricKeys: [],
			notesInPdf: "WITH_NAMES",
			metrics: { daysBack: 90, sections: [{ chart: "work-distribution" }] },
		});
	});
});

describe("Two types of report side by side", () => {
	it("starts on Then & Now while it is free, and sends such a report as it always did", async () => {
		const user = await openTheWizard();

		expect(theType(METRICS)).toBeEnabled();
		expect(theType(THEN_AND_NOW)).toBeChecked();
		await goOn(user);
		await goOn(user);

		expect(await create(user)).toEqual({
			unit: { level: 1, number: 7 },
			report: {
				templateKey: "then-and-now",
				name: "Then & Now — 90 days to 4 Jul 2026",
				shownMetricKeys: [
					"cycle-time",
					"throughput",
					"wip",
					"work-item-age",
					"arrivals",
				],
				thenAndNow: { thenEndDate: "2026-07-04", thenLengthDays: 90 },
			},
		});
		expect(theCreationsReported()).toEqual([
			{
				name: "ReportCreated",
				reportTemplate: "ThenAndNow",
				reportSections: [
					"CycleTime",
					"Throughput",
					"Wip",
					"WorkItemAge",
					"Arrivals",
				],
			},
		]);
	});

	it.each([
		{ full: "metrics", taken: METRICS, free: THEN_AND_NOW },
		{ full: "then-and-now", taken: THEN_AND_NOW, free: METRICS },
	] as const)(
		"says that the free version allows no second $taken report, and starts on $free",
		async ({ full, taken, free }) => {
			await openTheWizard({ full: [full] });

			expect(theType(taken)).toBeDisabled();
			expect(theType(free)).toBeEnabled();
			expect(theType(free)).toBeChecked();
			expect(screen.getByRole("button", { name: "Next" })).toBeEnabled();
			const step = readingOf(theWizard());
			expect(step).toContain(
				`Community includes 1 ${taken} report per Team. Delete it, or use Premium for unlimited reports.`,
			);
			expect(step).not.toContain(`Community includes 1 ${free} report`);
		},
	);

	it("offers Then & Now alone when a report is created for several units", async () => {
		const user = userEvent.setup();
		theServerAnswers(network, {});
		openTheReportsPage();
		const createSeveral = await screen.findByRole("button", {
			name: "Create reports",
		});
		await waitFor(() => expect(createSeveral).toBeEnabled());

		await user.click(createSeveral);
		await screen.findByRole("dialog", { name: "Create reports" });

		expect(within(theWizard()).getAllByRole("radio")).toEqual([
			theType(THEN_AND_NOW),
		]);
	});
});
