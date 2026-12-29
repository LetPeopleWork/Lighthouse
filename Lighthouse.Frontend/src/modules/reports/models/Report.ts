import type {
	IMetricsReportChange,
	IMetricsReportContent,
} from "./metricsReport";
import type { IThenAndNow } from "./thenAndNowReport";

/** A leaf unit sits on the Teams level; an upper unit on any level above it. */
export type ReportOwnerRole = "leaf" | "upper";

/** Whose report it is: one unit, named by its level and its number on that level. A report is deleted with its unit. */
export interface IReportOwner {
	readonly level: number;
	readonly id: number;
}

/** The type of a report, as the server names it. Users read it as the report's Type. */
export type ReportTemplateKey = "then-and-now" | "metrics";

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
	/** The charts a report of the type can hold on the unit, by name; missing when they are not asked for one unit. */
	charts?: { key: string }[];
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
	/** Whether the unit has its one free report of every type. */
	creationBlockedByCap: boolean;
	/** The types the unit has its one free report of, as the server names them. */
	fullTypes: string[];
	communityCap: number;
}

/** What a report has whatever its type. */
interface IReportOfSomeType {
	id: number;
	name: string;
	ownerLevel: number;
	ownerId: number;
	createdOn: string;
	concurrencyToken: string;
	notesInPdf: ReportNotesInPdf;
}

/** A Then & Now report. */
export interface IReport extends IReportOfSomeType {
	/** As the server names it: a later version may know a type this one does not. */
	templateKey: string;
	shownMetricKeys: ReportMetricKey[];
	/** Every section, hidden ones too, in the report's order. */
	sections: IReportSection[];
	thenAndNow: IThenAndNow;
}

export interface IMetricsReport extends IReportOfSomeType {
	templateKey: "metrics";
	metrics: IMetricsReportContent;
}

/** A report as it is opened, told apart by what it holds. */
export type OpenedReport = IReport | IMetricsReport;

/** The report where it is a Then & Now report, the only one that can be printed so far. */
export const thenAndNowReportIn = (
	report: OpenedReport | undefined,
): IReport | undefined =>
	report !== undefined && "thenAndNow" in report ? report : undefined;

/** A new Then & Now report. */
export interface INewReport {
	templateKey: "then-and-now";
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

export interface INewMetricsReport {
	templateKey: "metrics";
	name: string;
	/** Always empty: its sections are charts, and say which themselves. */
	shownMetricKeys: [];
	/** Only a Then & Now report has these; the charts are named under metrics. */
	sections?: never;
	/** Left out while nobody chose; the server then prints none. */
	notesInPdf?: ReportNotesInPdf;
	metrics: { daysBack: number; sections: { chart: string }[] };
}

/** A report of any type to be created. */
export type NewReport = INewReport | INewMetricsReport;

/** An edit of a Then & Now report. Then is never part of it: it stays as it was frozen. */
export interface IReportEdit {
	name: string;
	shownMetricKeys: ReportMetricKey[];
	/** Left out while nobody changed them; the server then keeps those it has. */
	sections?: IReportSection[];
	/** Left out while nobody changed it; the server then keeps the one it has. */
	notesInPdf?: ReportNotesInPdf;
	concurrencyToken: string;
}

export interface IMetricsReportEdit {
	name: string;
	/** Always empty: its sections are charts, and say which themselves. */
	shownMetricKeys: [];
	/** Only a Then & Now report has these; the charts are named under metrics. */
	sections?: never;
	/** Left out while neither the days nor the charts changed. */
	metrics?: IMetricsReportChange;
	/** Left out while nobody changed it; the server then keeps the one it has. */
	notesInPdf?: ReportNotesInPdf;
	concurrencyToken: string;
}

/** An edit of a report of any type. */
export type ReportEdit = IReportEdit | IMetricsReportEdit;

/** An edit as the wizard makes it; the token comes from the report as it was read. */
export type WithoutToken<TEdit> = TEdit extends unknown
	? Omit<TEdit, "concurrencyToken">
	: never;
export type ReportChange = WithoutToken<ReportEdit>;
