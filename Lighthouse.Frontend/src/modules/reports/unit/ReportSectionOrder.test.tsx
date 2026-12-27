import { act, fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IReport, IReportOwner, IReportTemplates } from "../models/Report";
import { creationOptionsOf, reportOf } from "../reportAnswers";
import answers from "../samples/report-sections-answers.json";
import ReportPrintDocument from "./print/ReportPrintDocument";
import { reportTypes, templatesForOwnersOf } from "./wizard/reportTypes";
import type { ThenAndNowDraft } from "./wizard/thenAndNow/thenAndNowDraft";

/**
 * The creator of a report puts its sections in the order they want: the wizard's step moves them up and down, by
 * mouse or keyboard, and says where a moved one now is; the report and its PDF follow that order.
 */

vi.mock("../../../services/TerminologyContext", () => {
	const words: Record<string, string> = {
		[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
		[TERMINOLOGY_KEYS.THROUGHPUT]: "Throughput",
		[TERMINOLOGY_KEYS.WIP]: "WIP",
		[TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Work Item Age",
		[TERMINOLOGY_KEYS.WORK_ITEM]: "Work Item",
		[TERMINOLOGY_KEYS.WORK_ITEMS]: "Work Items",
	};
	return {
		useTerminology: () => ({ getTerm: (key: string) => words[key] ?? key }),
	};
});

const CHECKOUT: IReportOwner = { level: 1, id: 7 };

const thenAndNow = reportTypes["then-and-now"];
const sectionsStep = thenAndNow.steps[1];

const FOR_ONE_UNIT = answers.templates.data.unit
	.reportTemplates as unknown as IReportTemplates;
const FOR_SEVERAL_UNITS = templatesForOwnersOf(
	creationOptionsOf(
		answers.options.data.reportCreationOptions as unknown as Parameters<
			typeof creationOptionsOf
		>[0],
	),
);

/** The answered report as the app reads it, a copy of its own for each test. */
const theReport = (): IReport =>
	reportOf(
		structuredClone(
			answers.report.data.unit.report.report,
		) as unknown as Parameters<typeof reportOf>[0],
		CHECKOUT,
	);

/** The answered report with its sections saved in another order. */
const theReportInTheOrder = (...ids: string[]): IReport => {
	const report = theReport();
	return {
		...report,
		sections: ids.flatMap((id) =>
			report.sections.filter((section) => section.id === id),
		),
	};
};

const readingOf = (element: Element | null): string =>
	(element?.textContent ?? "").replaceAll(/\s+/g, " ").trim();

/** The step as the wizard holds it; answers with the draft as it stands. */
const renderTheStep = (
	start: ThenAndNowDraft = thenAndNow.newDraft(),
	templates: IReportTemplates = FOR_ONE_UNIT,
) => {
	let latest = start;
	const Step = sectionsStep.component;
	const Wizard = () => {
		const [draft, setDraft] = useState(start);
		latest = draft;
		return (
			<Step
				owner={CHECKOUT}
				templates={templates}
				draft={draft}
				onChange={setDraft}
				disabled={false}
			/>
		);
	};
	render(<Wizard />);
	return () => latest;
};

const SECTION_NAMES = [
	"Lead Time",
	"Throughput",
	"WIP",
	"Work Item Age",
	"Arrivals",
];

/** The sections as the step lists them, from top to bottom. */
const theRows = (): string[] =>
	screen
		.getAllByRole<HTMLInputElement>("checkbox")
		.map((box) => readingOf(box.labels?.[0] ?? null))
		.filter((label) => SECTION_NAMES.includes(label));

const theButton = (name: string) => screen.getByRole("button", { name });

const press = (name: string) => fireEvent.click(theButton(name));

const tick = (box: string) =>
	fireEvent.click(screen.getByRole("checkbox", { name: box }));

const theSpokenPlace = () => readingOf(screen.getByRole("status"));

/** The move buttons that cannot be pressed. */
const theDeadEnds = (): (string | null)[] =>
	screen
		.getAllByRole<HTMLButtonElement>("button", { name: /^Move / })
		.filter((button) => button.disabled)
		.map((button) => button.getAttribute("aria-label"));

/** The sections a creation or an edit sends: "wip: median max", in the order sent, or that it names none. */
const theSectionsSentBy = (request: object): string[] | string =>
	(
		request as {
			sections?: {
				id: string;
				metricSettings?: { numbers: string[] } | null;
			}[];
		}
	).sections?.map(
		({ id, metricSettings }) =>
			`${id}: ${metricSettings?.numbers.join(" ") ?? "no numbers"}`,
	) ?? "no sections";

const A_NEW_REPORT_WITH_WIP_MOVED_UP = [
	"cycle-time: p85 p50",
	"wip: median max",
	"throughput: total perDay",
	"work-item-age: median max",
	"arrivals: total perDay",
];

describe("the order of the sections in the wizard", () => {
	it("moves a section past its neighbour, a hidden one included, and says its new place", () => {
		const theDraft = renderTheStep();
		expect(theRows()).toEqual(SECTION_NAMES);
		tick("Throughput");
		expect(theSpokenPlace()).toBe("");
		expect(theDeadEnds()).toEqual(["Move Lead Time up", "Move Arrivals down"]);

		press("Move WIP up");

		expect({ rows: theRows(), said: theSpokenPlace() }).toEqual({
			rows: ["Lead Time", "WIP", "Throughput", "Work Item Age", "Arrivals"],
			said: "WIP is now 2 of 5",
		});

		press("Move WIP up");

		expect(theSpokenPlace()).toBe("WIP is now 1 of 5");
		expect(
			theSectionsSentBy(thenAndNow.toNewReport(theDraft(), FOR_ONE_UNIT)),
		).toEqual([
			"wip: median max",
			"cycle-time: p85 p50",
			"throughput: total perDay",
			"work-item-age: median max",
			"arrivals: total perDay",
		]);
		tick("Throughput");
		expect(theRows()).toEqual([
			"WIP",
			"Lead Time",
			"Throughput",
			"Work Item Age",
			"Arrivals",
		]);
		expect(theDeadEnds()).toEqual(["Move WIP up", "Move Arrivals down"]);
	});

	it("keeps the keyboard on the pressed button, or hands it to the other one at either end", async () => {
		const user = userEvent.setup();
		renderTheStep();
		act(() => theButton("Move WIP up").focus());

		await user.keyboard("{Enter}");
		expect(theButton("Move WIP up")).toHaveFocus();

		await user.keyboard(" ");
		expect(theButton("Move WIP down")).toHaveFocus();

		await user.keyboard("{Enter}{Enter}{Enter}");
		expect(theButton("Move WIP down")).toHaveFocus();

		await user.keyboard("{Enter}");
		expect(theButton("Move WIP up")).toHaveFocus();
		expect(theSpokenPlace()).toBe("WIP is now 5 of 5");
	});

	it.each([
		["a new report", FOR_ONE_UNIT],
		["several units", FOR_SEVERAL_UNITS],
	])("sends every section in the new order for %s", (_, templates) => {
		const theDraft = renderTheStep(thenAndNow.newDraft(), templates);

		press("Move WIP up");

		expect(
			theSectionsSentBy(thenAndNow.toNewReport(theDraft(), templates)),
		).toEqual(A_NEW_REPORT_WITH_WIP_MOVED_UP);
	});

	it("sends every section of an edited report in the new order, with the numbers it had", () => {
		const theDraft = renderTheStep(thenAndNow.draftOf(theReport()));

		press("Move WIP up");

		expect(
			theSectionsSentBy(thenAndNow.toChange(theDraft(), FOR_ONE_UNIT)),
		).toEqual([
			"cycle-time: p85 p50",
			"wip: median max",
			"throughput: total",
			"work-item-age: median max",
			"arrivals: total perDay",
		]);
	});

	it("lists the sections of an edited report in the order it was saved with", () => {
		renderTheStep(
			thenAndNow.draftOf(
				theReportInTheOrder(
					"arrivals",
					"wip",
					"work-item-age",
					"throughput",
					"cycle-time",
				),
			),
		);

		expect(theRows()).toEqual([
			"Arrivals",
			"WIP",
			"Work Item Age",
			"Throughput",
			"Lead Time",
		]);
	});
});

describe("the PDF of a report whose sections were moved", () => {
	it("draws the panels in that order, and names metrics in it within each group and in the warning", () => {
		render(
			<ReportPrintDocument
				report={theReportInTheOrder(
					"arrivals",
					"wip",
					"throughput",
					"cycle-time",
					"work-item-age",
				)}
				ownerLine="Team Checkout"
				producedAt={new Date(2026, 9, 2, 9, 0).getTime()}
			/>,
		);

		expect(
			screen.getAllByRole("region").map((panel) => panel.textContent),
		).toEqual([
			expect.stringMatching(/^Arrivals/),
			expect.stringMatching(/^WIP/),
			expect.stringMatching(/^Throughput/),
			expect.stringMatching(/^Lead Time/),
		]);
		expect(
			readingOf(document.querySelector('[data-summary-side="change"]')),
		).toBe(
			"Change Improved: Lead Time Got worse: Arrivals, Throughput Mixed: WIP",
		);
		expect(readingOf(document.querySelector("[data-report-summary]"))).toMatch(
			/Not shown, but got worse: WIP \(Average, Min\), Throughput \(Per day\)$/,
		);
	});
});
