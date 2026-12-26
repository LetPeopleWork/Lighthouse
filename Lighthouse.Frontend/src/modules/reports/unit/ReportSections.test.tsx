import { fireEvent, render, screen, within } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type {
	IReport,
	IReportOwner,
	IReportTemplates,
	ReportMetricKey,
	ReportMetricSide,
} from "../models/Report";
import { creationOptionsOf, reportOf } from "../reportAnswers";
import answers from "../samples/report-sections-answers.json";
import ReportPrintDocument from "./print/ReportPrintDocument";
import ThenAndNowSummary from "./ThenAndNowSummary";
import { reportTypes, templatesForOwnersOf } from "./wizard/reportTypes";
import type { ThenAndNowDraft } from "./wizard/thenAndNow/thenAndNowDraft";

/**
 * A report shows the numbers its creator chose for each of its sections: the wizard's step offers them, the panels and
 * the PDF draw them and no others, and the header judges by them and names a hidden number that got worse. The answers
 * are the server's own; a backend test fails when it stops giving them.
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

interface Section {
	id: string;
	metricSettings?: { numbers: string[] } | null;
}

type AnsweredReport = Omit<IReport, "sections"> & { sections: Section[] };

/** The answered report as the app reads it, a copy of its own for each test. */
const theReport = (answer: "report" | "reportFromBefore" = "report"): IReport =>
	reportOf(
		structuredClone(
			answers[answer].data.unit.report.report,
		) as unknown as Parameters<typeof reportOf>[0],
		CHECKOUT,
	);

/** The answered report showing these metrics, each with the numbers named; another section keeps its numbers. */
const aReportShowing = (
	shown: Partial<Record<ReportMetricKey, string[] | null>>,
	others: Partial<Record<ReportMetricKey, string[]>> = {},
): IReport => {
	const report = theReport() as unknown as AnsweredReport;
	const chosen = { ...others, ...shown };
	return {
		...report,
		shownMetricKeys: Object.keys(shown) as ReportMetricKey[],
		sections: report.sections.map((section) => {
			const numbers = chosen[section.id as ReportMetricKey];
			return numbers ? { ...section, metricSettings: { numbers } } : section;
		}),
	} as unknown as IReport;
};

const readingOf = (element: Element | null): string =>
	(element?.textContent ?? "").replaceAll(/\s+/g, " ").trim();

const theHeader = () => document.querySelector("[data-report-summary]");

const theChange = () =>
	readingOf(document.querySelector('[data-summary-side="change"]'));

/** The whole warning, to the end of the header, so a metric too many shows as well as one too few. */
const theWarning = (): string =>
	/Not shown, but got worse.*$/.exec(readingOf(theHeader()))?.[0] ??
	"no warning";

describe("the header of a report with hidden numbers", () => {
	it.each<[string, () => IReport, string, string]>([
		[
			"judges by the shown numbers and does not mention a hidden one that improved, nor Arrivals",
			() => aReportShowing({ "cycle-time": ["p50"], arrivals: null }),
			"Change Got worse: Arrivals Unchanged: Lead Time",
			"no warning",
		],
		[
			"does not mention a hidden number that is unchanged",
			() => aReportShowing({ "cycle-time": ["p85"] }),
			"Change Improved: Lead Time",
			"no warning",
		],
		[
			"names a hidden number that got worse",
			() => aReportShowing({ wip: ["median", "min", "max"] }),
			"Change Mixed: WIP",
			"Not shown, but got worse: WIP (Average)",
		],
		[
			"names every hidden number of a metric that got worse beside the shown one that improved",
			() => aReportShowing({ wip: ["median"] }),
			"Change Improved: WIP",
			"Not shown, but got worse: WIP (Average, Min, Max)",
		],
		[
			"still warns where no shown number compares, and leaves out a hidden one without a Then",
			() => {
				const report = aReportShowing({ wip: ["median"] });
				const then: ReportMetricSide | undefined =
					report.thenAndNow.metrics.wip?.atThen;
				delete then?.median;
				delete then?.average;
				return report;
			},
			"Change —",
			"Not shown, but got worse: WIP (Min, Max)",
		],
		[
			"does not mention a metric that is switched off as a whole",
			() =>
				aReportShowing(
					{ "cycle-time": ["p50"] },
					{ wip: ["median"], throughput: ["total"] },
				),
			"Change Unchanged: Lead Time",
			"no warning",
		],
	])("%s", (_, report, change, warning) => {
		render(<ThenAndNowSummary report={report()} />);

		expect({ change: theChange(), warning: theWarning() }).toEqual({
			change,
			warning,
		});
	});

	it("carries the warning as a line of its own under the three columns, with a drawn icon a screen reader skips", () => {
		render(<ThenAndNowSummary report={theReport()} />);

		expect(theWarning()).toBe(
			"Not shown, but got worse: Throughput (Per day), WIP (Average, Min)",
		);
		expect(theChange()).toBe(
			"Change Improved: Lead Time Got worse: Throughput, Arrivals Mixed: WIP",
		);
		const drawnInTheRow = Array.from(
			theHeader()?.querySelectorAll("svg") ?? [],
		).filter((icon) => icon.closest("[data-summary-side]") === null);
		expect(drawnInTheRow).toHaveLength(1);
		expect(drawnInTheRow[0].closest('[aria-hidden="true"]')).not.toBeNull();
	});

	it("still says how many Work Items closed when Throughput is hidden", () => {
		render(
			<ThenAndNowSummary
				report={aReportShowing({ wip: ["median"] }, { throughput: ["perDay"] })}
			/>,
		);

		expect(theHeader()).toHaveTextContent("6 Work Items closed");
		expect(theHeader()).toHaveTextContent("4 Work Items closed");
		expect(theWarning()).toBe(
			"Not shown, but got worse: WIP (Average, Min, Max)",
		);
	});
});

/** Each side of a panel as it reads. */
const thePanel = (title: string): string[] =>
	Array.from(
		screen
			.getByRole("region", { name: title })
			.querySelectorAll("[data-segment]"),
		readingOf,
	);

const renderThePdfOf = (report: IReport) =>
	render(
		<ReportPrintDocument
			report={report}
			ownerLine="Team Checkout"
			producedAt={new Date(2026, 9, 2, 9, 0).getTime()}
		/>,
	);

describe("the PDF of a report", () => {
	it("draws the chosen numbers and no others, and the header's warning", () => {
		renderThePdfOf(theReport());

		expect({
			"Lead Time": thePanel("Lead Time"),
			Throughput: thePanel("Throughput"),
			WIP: thePanel("WIP"),
		}).toEqual({
			"Lead Time": [
				"Then 85th 9 days 50th 4 days",
				"Now 85th 6 days 50th 4 days",
				"Change 85th: 3 days (−33 %) 50th: No change",
			],
			Throughput: [
				"Then Total 6 Work Items",
				"Now Total 4 Work Items",
				"Change total: 2 (−33 %)",
			],
			WIP: [
				"Then Median 4 Max 6",
				"Now Median 3 Max 7",
				"Change Median: 1 (−25 %) Max: 1 (+17 %)",
			],
		});
		// Arrivals reads as a whole, so it keeps the Throughput per day that the Throughput panel hides.
		expect(thePanel("Arrivals")[0]).toMatch(/Throughput.*0\.2/);
		expect(theWarning()).toBe(
			"Not shown, but got worse: Throughput (Per day), WIP (Average, Min)",
		);
	});

	it("draws every number of a report made before the choice, in the usual order and without a warning", () => {
		renderThePdfOf(theReport("reportFromBefore"));

		expect(
			screen.getAllByRole("region").map((panel) => panel.textContent),
		).toEqual([
			expect.stringMatching(/^Lead Time.*95th.*85th.*70th.*50th/),
			expect.stringMatching(/^Throughput.*Total.*per day/),
			expect.stringMatching(/^WIP.*Average.*Median.*Min.*Max/),
			expect.stringMatching(/^Arrivals/),
		]);
		expect(theWarning()).toBe("no warning");
	});
});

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

const theNumbersOf = (metric: string) =>
	screen.queryByRole("group", { name: metric });

/** The boxes of a metric as the step draws them: "[x] Total [ ] Per day". */
const theChoiceOf = (metric: string): string => {
	const group = theNumbersOf(metric);
	if (group === null) return "no choice";
	return within(group)
		.getAllByRole<HTMLInputElement>("checkbox")
		.map(
			(box) =>
				`${box.checked ? "[x]" : "[ ]"} ${readingOf(box.labels?.[0] ?? null)}`,
		)
		.join(" ");
};

const everyChoice = () =>
	["Lead Time", "Throughput", "WIP", "Work Item Age", "Arrivals"].map(
		(metric) => `${metric}: ${theChoiceOf(metric)}`,
	);

const tick = (box: string) =>
	fireEvent.click(screen.getByRole("checkbox", { name: box }));

const tickNumber = (metric: string, number: string) =>
	fireEvent.click(
		within(theNumbersOf(metric) as HTMLElement).getByRole("checkbox", {
			name: number,
		}),
	);

/** The sections a creation or an edit sends: "wip: median max", in the order sent, or that it names none. */
const theSectionsSentBy = (request: object): string[] | string =>
	(request as { sections?: Section[] }).sections?.map(
		({ id, metricSettings }) =>
			`${id}: ${metricSettings?.numbers.join(" ") ?? "no numbers"}`,
	) ?? "no sections";

describe("the wizard's step for the sections of a report", () => {
	it.each([
		["one unit", FOR_ONE_UNIT],
		["several units", FOR_SEVERAL_UNITS],
	])(
		"starts a new report for %s with two numbers per metric and offers none for Arrivals",
		(_, templates) => {
			renderTheStep(thenAndNow.newDraft(), templates);

			expect(everyChoice()).toEqual([
				"Lead Time: [ ] 95th [x] 85th [ ] 70th [x] 50th",
				"Throughput: [x] Total [x] Per day",
				"WIP: [ ] Average [x] Median [ ] Min [x] Max",
				"Work Item Age: [ ] Average [x] Median [ ] Min [x] Max",
				"Arrivals: no choice",
			]);
			expect(sectionsStep.label).toBe("Sections");
			expect(screen.getByRole("checkbox", { name: "Arrivals" })).toBeChecked();
		},
	);

	it.each([
		["the ones it shows", "report", "[x] Total [ ] Per day"],
		["every one it showed", "reportFromBefore", "[x] Total [x] Per day"],
	] as const)(
		"opens an edit with the numbers of the report, %s",
		(_, answer, throughput) => {
			renderTheStep(thenAndNow.draftOf(theReport(answer)));

			expect(theChoiceOf("Throughput")).toBe(throughput);
		},
	);

	it("asks for a number while a shown metric has none, and sends what was chosen", () => {
		const theDraft = renderTheStep();
		expect(theChoiceOf("WIP")).toBe("[ ] Average [x] Median [ ] Min [x] Max");

		tickNumber("WIP", "Median");
		tick("WIP");
		expect(theChoiceOf("WIP")).toBe("no choice");
		tick("WIP");
		expect(theChoiceOf("WIP")).toBe("[ ] Average [ ] Median [ ] Min [x] Max");
		expect(theNumbersOf("WIP")).not.toHaveAccessibleDescription();

		tickNumber("WIP", "Max");
		expect(theNumbersOf("WIP")).toHaveAccessibleDescription(
			"Choose at least one number",
		);
		expect(sectionsStep.isComplete(theDraft(), FOR_ONE_UNIT)).toBe(false);
		tick("WIP");
		expect(sectionsStep.isComplete(theDraft(), FOR_ONE_UNIT)).toBe(true);
		tick("WIP");

		tickNumber("WIP", "Average");
		expect(theNumbersOf("WIP")).not.toHaveAccessibleDescription();
		expect(sectionsStep.isComplete(theDraft(), FOR_ONE_UNIT)).toBe(true);
		expect(
			theSectionsSentBy(thenAndNow.toNewReport(theDraft(), FOR_ONE_UNIT)),
		).toEqual([
			"cycle-time: p85 p50",
			"throughput: total perDay",
			"wip: average",
			"work-item-age: median max",
			"arrivals: no numbers",
		]);
	});

	it("sends no sections when an edit changes only the name", () => {
		const renamed = {
			...thenAndNow.draftOf(theReport("reportFromBefore")),
			name: "Renamed",
		};

		const change = thenAndNow.toChange(renamed, FOR_ONE_UNIT);

		expect(change.name).toBe("Renamed");
		expect(theSectionsSentBy(change)).toBe("no sections");
	});

	it("sends every section of an edited report in order, hidden ones too, once a number is changed", () => {
		const theDraft = renderTheStep(
			thenAndNow.draftOf(theReport("reportFromBefore")),
		);
		expect(theChoiceOf("WIP")).toBe("[x] Average [x] Median [x] Min [x] Max");

		tickNumber("WIP", "Average");

		expect(
			theSectionsSentBy(thenAndNow.toChange(theDraft(), FOR_ONE_UNIT)),
		).toEqual([
			"cycle-time: p95 p85 p70 p50",
			"throughput: total perDay",
			"wip: median min max",
			"work-item-age: average median min max",
			"arrivals: no numbers",
		]);
	});

	it("asks for a section while none is ticked", () => {
		renderTheStep({ ...thenAndNow.newDraft(), shownMetricKeys: [] });

		expect(
			screen.getByText(/^Choose at least one/, { selector: "p" }),
		).toHaveTextContent(/^Choose at least one section$/);
	});
});
