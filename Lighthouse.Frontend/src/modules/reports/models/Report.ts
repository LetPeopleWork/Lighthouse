import type { IThenAndNow } from "./thenAndNowReport";

/** A leaf unit sits on the Teams level; an upper unit on any level above it. */
export type ReportOwnerRole = "leaf" | "upper";

/** Whose report it is: one unit, named by its level and its number on that level. A report is deleted with its unit. */
export interface IReportOwner {
	readonly level: number;
	readonly id: number;
}

/** The type of a report, as the server names it. Users read it as the report's Type. */
export type ReportTemplateKey = "then-and-now";

export type ReportMetricKey =
	"cycle-time" | "throughput" | "wip" | "work-item-age" | "arrivals";

/** What the server offers for a metric: the numbers its section can show and those a new report starts with. */
export interface IReportTemplateMetric {
	key: ReportMetricKey;
	/** Empty for a metric the server knows no numbers for. */
	numbers: string[];
	startingNumbers: string[];
}

/** One section of a report: which it is, and the numbers it shows. Its place in the list is its place in the report. */
export interface IReportSection {
	id: string;
	/** Null reads as every number. */
	metricSettings: { numbers: string[] } | null;
}

/** Whether the PDF of a report prints its notes, and with the names of those who wrote them. */
export type ReportNotesInPdf = "NONE" | "WITH_NAMES" | "WITHOUT_NAMES";

export interface IReportTemplate {
	templateKey: ReportTemplateKey;
	metrics: IReportTemplateMetric[];
}

/**
 * What can be created today, and the bounds every window entered in the wizard is held to. The days are the
 * instance's calendar days as yyyy-MM-dd; `earliestStart` is null when the owner keeps every finished item.
 * The server answers them so the browser never holds a copy of the rule.
 */
export interface IReportTemplates {
	today: string;
	earliestStart: string | null;
	minimumLengthDays: number;
	templates: IReportTemplate[];
}

export interface IReportListItem {
	id: number;
	name: string;
	templateKey: string;
	ownerLevel: number;
	ownerId: number;
	createdOn: string;
	/** Missing on a report of a type this version cannot read. */
	thenAndNow?: {
		/** False once Then reaches back past the oldest finished Work Item the owner still keeps. */
		thenRebuildable: boolean;
	};
}

export interface IReportList {
	reports: IReportListItem[];
	creationBlockedByCap: boolean;
	communityCap: number;
}

export interface IReport {
	id: number;
	name: string;
	templateKey: string;
	ownerLevel: number;
	ownerId: number;
	createdOn: string;
	concurrencyToken: string;
	shownMetricKeys: ReportMetricKey[];
	/** Every section, hidden ones too, in the report's order. */
	sections: IReportSection[];
	notesInPdf: ReportNotesInPdf;
	thenAndNow: IThenAndNow;
}

export interface INewReport {
	templateKey: ReportTemplateKey;
	name: string;
	shownMetricKeys: ReportMetricKey[];
	/** Left out while nobody changed them; the server then starts with its own. */
	sections?: IReportSection[];
	/** Left out while nobody chose; the server then prints none. */
	notesInPdf?: ReportNotesInPdf;
	thenAndNow: {
		thenEndDate: string;
		thenLengthDays: number;
	};
}

/** Then is never part of an edit: it stays as it was frozen. */
export interface IReportEdit {
	name: string;
	shownMetricKeys: ReportMetricKey[];
	/** Left out while nobody changed them; the server then keeps those it has. */
	sections?: IReportSection[];
	/** Left out while nobody changed it; the server then keeps the one it has. */
	notesInPdf?: ReportNotesInPdf;
	concurrencyToken: string;
}

/** An edit as the wizard makes it; the token comes from the report as it was read. */
export type ReportChange = Omit<IReportEdit, "concurrencyToken">;
