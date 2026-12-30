import { screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	FOR_ONE_UNIT,
	readingOf,
	renderThePdfOf,
	renderTheStep,
	renderWithLevelsFollowingTheTerms,
	sectionsStep,
	theChange,
	theNumbersOf,
	thenAndNow,
	theReport,
	theSectionsTerminology,
	theWarning,
	tickNumber,
} from "../../../tests/ReportSectionsTestKit";
import type { IReport } from "../models/Report";
import ReportPanels from "./panels/ReportPanels";
import ThenAndNowSummary from "./ThenAndNowSummary";

/**
 * The creator of a report chooses what Arrivals shows: the total, the two rates per day, or both. The sentence about
 * the gap between them always stays, the header keeps judging it, and the last of the two cannot be given up.
 */

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => theSectionsTerminology(),
}));

/** The answered report with Arrivals showing these numbers. */
const aReportWithArrivalsShowing = (...numbers: string[]): IReport => {
	const report = theReport();
	return {
		...report,
		sections: report.sections.map((section) =>
			section.id === "arrivals"
				? { ...section, metricSettings: { numbers } }
				: section,
		),
	} as IReport;
};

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

/** The header and the panels as the report page draws them. */
const renderTheReportPageOf = (report: IReport): void => {
	renderWithLevelsFollowingTheTerms(
		<>
			<ThenAndNowSummary report={report} />
			<ReportPanels report={report} />
		</>,
	);
};

describe("the numbers of Arrivals on a report and in its PDF", () => {
	it.each([
		{
			chosen: "Total alone",
			draw: renderThePdfOf,
			numbers: ["total"],
			thenSays: `Total started 3 Work Items | ${THEN_GAP}`,
			nowSays: `Total started 4 Work Items | ${NOW_GAP}`,
			gapRow: 2,
		},
		{
			chosen: "Per day alone",
			draw: renderTheReportPageOf,
			numbers: ["perDay"],
			thenSays: `Arrivals 0.10 per day | Throughput 0.20 per day | ${THEN_GAP}`,
			nowSays: `Arrivals 0.13 per day | Throughput 0.13 per day | ${NOW_GAP}`,
			gapRow: 3,
		},
		{
			chosen: "both",
			draw: renderThePdfOf,
			numbers: ["total", "perDay"],
			thenSays: `Total started 3 Work Items | Arrivals 0.10 per day | Throughput 0.20 per day | ${THEN_GAP}`,
			nowSays: `Total started 4 Work Items | Arrivals 0.13 per day | Throughput 0.13 per day | ${NOW_GAP}`,
			gapRow: 4,
		},
	])(
		"draws $chosen, keeps the gap and judges it, and warns of nothing in Arrivals",
		({ draw, numbers, thenSays, nowSays, gapRow }) => {
			draw(aReportWithArrivalsShowing(...numbers));

			expect({
				thenSays: whatASideSays("then"),
				nowSays: whatASideSays("now"),
				rows: theRowsOfTheGapAndItsChange(),
				change: theChange(),
				warning: theWarning(),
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

const tickForArrivals = (number: string) => tickNumber("Arrivals", number);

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
		expect(theNumbersOf("Arrivals")).not.toBeNull();

		tickForArrivals("Per day");

		expect(
			theArrivalsSentBy(thenAndNow.toNewReport(theDraft(), FOR_ONE_UNIT)),
		).toEqual(["total"]);

		tickForArrivals("Total");

		expect(theNumbersOf("Arrivals")).toHaveAccessibleDescription(
			"Choose at least one number",
		);
		expect(sectionsStep.isComplete(theDraft(), FOR_ONE_UNIT)).toBe(false);
	});
});
