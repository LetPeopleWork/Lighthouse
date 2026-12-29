import type React from "react";
import type { OpenedReport } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import type { PrintLoadState } from "./printLoadState";
import type { PrintTerms } from "./printTerms";

/** A section that loads something of its own, by its id in the report. */
export interface NamedSection {
	readonly id: string;
	/** What the reader knows the section by. */
	readonly title: string;
}

export type TellSection = (id: string, state: PrintLoadState) => void;

/** What the pages of a report of any type are drawn from. */
export interface PrintedDocumentProps<TReport extends OpenedReport> {
	readonly report: TReport;
	/** The notes to print after the report; none when the report does not print them. */
	readonly notes?: readonly IReportNote[];
	readonly ownerLine: string;
	/** When the report was read, in the reader's local time. */
	readonly producedAt: number;
	/** Hears how far each section is that loads something of its own. */
	readonly tellSection: TellSection;
}

/** What a report type puts on paper. */
export interface PrintedReportType<TReport extends OpenedReport> {
	/** The sections that load something of their own, in the report's order. */
	readonly sectionsOf: (
		report: TReport,
		terms: Pick<PrintTerms, "getTerm" | "itemWordsOf">,
	) => readonly NamedSection[];
	readonly Document: React.ComponentType<PrintedDocumentProps<TReport>>;
}
