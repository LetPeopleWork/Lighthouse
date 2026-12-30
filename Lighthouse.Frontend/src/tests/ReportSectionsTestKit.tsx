import { fireEvent, render, screen, within } from "@testing-library/react";
import type React from "react";
import { useState } from "react";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import type {
	IReport,
	IReportOwner,
	IReportTemplates,
	ReportNotesInPdf,
} from "../modules/reports/models/Report";
import { creationOptionsOf, reportOf } from "../modules/reports/reportAnswers";
import answers from "../modules/reports/samples/report-sections-answers.json";
import ReportPrintDocument from "../modules/reports/unit/print/ReportPrintDocument";
import {
	reportTypes,
	templatesForOwnersOf,
} from "../modules/reports/unit/wizard/reportTypes";
import type { ThenAndNowDraft } from "../modules/reports/unit/wizard/thenAndNow/thenAndNowDraft";
import { useNotesInPdf } from "../modules/reports/unit/wizard/useNotesInPdf";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	levelsFollowingTheTerms,
} from "./MockApiServiceProvider";
import { renderWithQueryClient } from "./renderWithQueryClient";

/** What the tests of a report's sections share: the words, the server's answers, and the wizard's step. */

const WORDS: Record<string, string> = {
	[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
	[TERMINOLOGY_KEYS.THROUGHPUT]: "Throughput",
	[TERMINOLOGY_KEYS.WIP]: "WIP",
	[TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Work Item Age",
	[TERMINOLOGY_KEYS.WORK_ITEM]: "Work Item",
	[TERMINOLOGY_KEYS.WORK_ITEMS]: "Work Items",
};

/** For the mock of the terminology, which each test file declares for itself. */
export const theSectionsTerminology = () => ({
	getTerm: (key: string) => WORDS[key] ?? key,
});

export const CHECKOUT: IReportOwner = { level: 1, id: 7 };

export interface Section {
	id: string;
	metricSettings?: { numbers: string[] } | null;
}

export const thenAndNow = reportTypes["then-and-now"];
export const sectionsStep = thenAndNow.steps[1];

export const FOR_ONE_UNIT = answers.templates.data.unit
	.reportTemplates as unknown as IReportTemplates;
export const FOR_SEVERAL_UNITS = templatesForOwnersOf(
	creationOptionsOf(
		answers.options.data.reportCreationOptions as unknown as Parameters<
			typeof creationOptionsOf
		>[0],
	),
);

/** The answered report as the app reads it, a copy of its own for each test. */
export const theReport = (
	answer: "report" | "reportFromBefore" = "report",
): IReport =>
	reportOf(
		structuredClone(
			answers[answer].data.unit.report.report,
		) as unknown as Parameters<typeof reportOf>[0],
		CHECKOUT,
	);

export const readingOf = (element: Element | null): string =>
	(element?.textContent ?? "").replaceAll(/\s+/g, " ").trim();

export const theChange = () =>
	readingOf(document.querySelector('[data-summary-side="change"]'));

/** The whole warning, to the end of the header, so a metric too many shows as well as one too few. */
export const theWarning = (): string =>
	/Not shown, but got worse.*$/.exec(
		readingOf(document.querySelector("[data-report-summary]")),
	)?.[0] ?? "no warning";

/** Renders where no level names items of its own, so a unit's items go by the instance's terms. */
export const renderWithLevelsFollowingTheTerms = (ui: React.ReactElement) =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				levelService: levelsFollowingTheTerms(),
			})}
		>
			{ui}
		</ApiServiceContext.Provider>,
	);

export const renderThePdfOf = (report: IReport): void => {
	renderWithLevelsFollowingTheTerms(
		<ReportPrintDocument
			report={report}
			ownerLine="Team Checkout"
			producedAt={new Date(2026, 9, 2, 9, 0).getTime()}
		/>,
	);
};

/** The step as the wizard holds it; answers with the draft as it stands, and with the choice for the notes once touched. */
export const renderTheStep = (
	start: ThenAndNowDraft = thenAndNow.newDraft(),
	templates: IReportTemplates = FOR_ONE_UNIT,
	notesOfTheReport?: ReportNotesInPdf,
) => {
	let latest = start;
	let touchedNotes: ReportNotesInPdf | null = null;
	const Step = sectionsStep.component;
	const Wizard = () => {
		const [draft, setDraft] = useState(start);
		const { notesInPdf, touched, onNotesInPdfChange } =
			useNotesInPdf(notesOfTheReport);
		latest = draft;
		touchedNotes = touched;
		return (
			<Step
				owner={CHECKOUT}
				templates={templates}
				draft={draft}
				onChange={setDraft}
				notesInPdf={notesInPdf}
				onNotesInPdfChange={onNotesInPdfChange}
				disabled={false}
			/>
		);
	};
	render(<Wizard />);
	return Object.assign(() => latest, { touchedNotes: () => touchedNotes });
};

export const tick = (box: string) =>
	fireEvent.click(screen.getByRole("checkbox", { name: box }));

export const theNumbersOf = (metric: string) =>
	screen.queryByRole("group", { name: metric });

export const tickNumber = (metric: string, number: string) =>
	fireEvent.click(
		within(theNumbersOf(metric) as HTMLElement).getByRole("checkbox", {
			name: number,
		}),
	);

/** The sections a creation or an edit sends: "wip: median max", in the order sent, or that it names none. */
export const theSectionsSentBy = (request: object): string[] | string =>
	(request as { sections?: Section[] }).sections?.map(
		({ id, metricSettings }) =>
			`${id}: ${metricSettings?.numbers.join(" ") ?? "no numbers"}`,
	) ?? "no sections";
