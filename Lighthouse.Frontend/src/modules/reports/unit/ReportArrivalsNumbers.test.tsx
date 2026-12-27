import { fireEvent, render, screen, within } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IReport, IReportOwner, IReportTemplates } from "../models/Report";
import { reportOf } from "../reportAnswers";
import answers from "../samples/report-sections-answers.json";
import ReportPrintDocument from "./print/ReportPrintDocument";
import { reportTypes } from "./wizard/reportTypes";

/**
 * The creator of a report chooses what Arrivals shows: the total, the two rates per day, or both. The sentence about
 * the gap between them always stays, the header keeps judging it, and the last of the two cannot be given up.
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

/** The answered report with Arrivals showing these numbers. */
const aReportWithArrivalsShowing = (...numbers: string[]): IReport => {
	const report = reportOf(
		structuredClone(
			answers.report.data.unit.report.report,
		) as unknown as Parameters<typeof reportOf>[0],
		CHECKOUT,
	);
	return {
		...report,
		sections: report.sections.map((section) =>
			section.id === "arrivals"
				? { ...section, metricSettings: { numbers } }
				: section,
		),
	} as IReport;
};

const renderThePdfOf = (report: IReport) =>
	render(
		<ReportPrintDocument
			report={report}
			ownerLine="Team Checkout"
			producedAt={new Date(2026, 9, 2, 9, 0).getTime()}
		/>,
	);

const readingOf = (element: Element | null): string =>
	(element?.textContent ?? "").replaceAll(/\s+/g, " ").trim();

/** The heading and the lines of a side of the Arrivals panel, from top to bottom. */
const theLinesOf = (side: "then" | "now" | "change"): string[] =>
	Array.from(
		screen
			.getByRole("region", { name: "Arrivals" })
			.querySelector(`[data-segment="${side}"]`)?.children ?? [],
		readingOf,
	);

/** What a side says, without its heading: every line it draws and nothing else. */
const whatASideSays = (side: "then" | "now"): string =>
	theLinesOf(side).slice(1).join(" | ");

/** The change mark belongs to the gap, so it stands on the row of the sentence about the gap. */
const theRowsOfTheGapAndItsChange = () => ({
	gap: theLinesOf("then").findIndex((line) => line.includes("than finished")),
	change: theLinesOf("change").findIndex((line) => line.startsWith("gap")),
});

const THEN_GAP = "0.10 fewer started than finished per day";
const NOW_GAP = "as many started as finished per day";

describe("the numbers of Arrivals on a report and in its PDF", () => {
	it.each([
		{
			chosen: "Total alone",
			numbers: ["total"],
			thenSays: `Total started 3 Work Items | ${THEN_GAP}`,
			nowSays: `Total started 4 Work Items | ${NOW_GAP}`,
			gapRow: 2,
		},
		{
			chosen: "Per day alone",
			numbers: ["perDay"],
			thenSays: `Arrivals 0.10 per day | Throughput 0.20 per day | ${THEN_GAP}`,
			nowSays: `Arrivals 0.13 per day | Throughput 0.13 per day | ${NOW_GAP}`,
			gapRow: 3,
		},
		{
			chosen: "both",
			numbers: ["total", "perDay"],
			thenSays: `Total started 3 Work Items | Arrivals 0.10 per day | Throughput 0.20 per day | ${THEN_GAP}`,
			nowSays: `Total started 4 Work Items | Arrivals 0.13 per day | Throughput 0.13 per day | ${NOW_GAP}`,
			gapRow: 4,
		},
	])(
		"draws $chosen, keeps the gap and judges it, and warns of nothing in Arrivals",
		({ numbers, thenSays, nowSays, gapRow }) => {
			renderThePdfOf(aReportWithArrivalsShowing(...numbers));

			expect({
				thenSays: whatASideSays("then"),
				nowSays: whatASideSays("now"),
				rows: theRowsOfTheGapAndItsChange(),
				change: readingOf(
					document.querySelector('[data-summary-side="change"]'),
				),
				warning: /Not shown, but got worse.*$/.exec(
					readingOf(document.querySelector("[data-report-summary]")),
				)?.[0],
			}).toEqual({
				thenSays,
				nowSays,
				rows: { gap: gapRow, change: gapRow },
				change:
					"Change Improved: Lead Time Got worse: Throughput, Arrivals Mixed: WIP",
				warning:
					"Not shown, but got worse: Throughput (Per day), WIP (Average, Min)",
			});
		},
	);

	it("says nothing about a missing total that was not chosen", () => {
		const report = aReportWithArrivalsShowing("perDay");
		delete report.thenAndNow.metrics.arrivals?.atThen.total;

		renderThePdfOf(report);

		expect(whatASideSays("then")).toBe(
			`Arrivals 0.10 per day | Throughput 0.20 per day | ${THEN_GAP}`,
		);
	});
});

const thenAndNow = reportTypes["then-and-now"];
const sectionsStep = thenAndNow.steps[1];

const FOR_ONE_UNIT = answers.templates.data.unit
	.reportTemplates as unknown as IReportTemplates;

/** The step as the wizard holds it; answers with the draft as it stands. */
const renderTheStep = () => {
	const start = thenAndNow.newDraft();
	let latest = start;
	const Step = sectionsStep.component;
	const Wizard = () => {
		const [draft, setDraft] = useState(start);
		latest = draft;
		return (
			<Step
				owner={CHECKOUT}
				templates={FOR_ONE_UNIT}
				draft={draft}
				onChange={setDraft}
				disabled={false}
			/>
		);
	};
	render(<Wizard />);
	return () => latest;
};

const theNumbersOfArrivals = () =>
	screen.queryByRole("group", { name: "Arrivals" });

const tickForArrivals = (number: string) =>
	fireEvent.click(
		within(theNumbersOfArrivals() as HTMLElement).getByRole("checkbox", {
			name: number,
		}),
	);

const theArrivalsSentBy = (request: object) =>
	(
		request as {
			sections?: { id: string; metricSettings?: { numbers: string[] } }[];
		}
	).sections?.find((section) => section.id === "arrivals")?.metricSettings
		?.numbers;

describe("the numbers of Arrivals in the wizard", () => {
	it("sends the chosen number, and asks for one once neither is ticked", () => {
		const theDraft = renderTheStep();
		expect(theNumbersOfArrivals()).not.toBeNull();

		tickForArrivals("Per day");

		expect(
			theArrivalsSentBy(thenAndNow.toNewReport(theDraft(), FOR_ONE_UNIT)),
		).toEqual(["total"]);

		tickForArrivals("Total");

		expect(theNumbersOfArrivals()).toHaveAccessibleDescription(
			"Choose at least one number",
		);
		expect(sectionsStep.isComplete(theDraft(), FOR_ONE_UNIT)).toBe(false);
	});
});
