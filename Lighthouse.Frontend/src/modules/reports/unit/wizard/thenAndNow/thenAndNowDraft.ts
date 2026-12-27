import { format, isValid, subDays } from "date-fns";
import {
	formatLocalDate,
	parseLocalDate,
} from "../../../../../utils/date/localDate";
import type {
	INewReport,
	IReport,
	IReportTemplates,
	ReportChange,
	ReportNotesInPdf,
} from "../../../models/Report";
import { LONG_DAY } from "../longDay";
import {
	type EnteredReportWindow,
	type ReportWindowRefusal,
	reportWindowCheck,
} from "../reportWindowCheck";
import {
	changedSectionsOf,
	type SectionsDraft,
	sectionsDraftOf,
	shownMetricsOf,
} from "./sectionsDraft";

const DEFAULT_LENGTH_DAYS = 90;

/** What the user has entered so far; a null field still follows its default, which comes from the server's day. */
export interface ThenAndNowDraft extends SectionsDraft {
	thenEnd: string | null;
	thenLength: string;
	name: string | null;
	/** What the user chose for the notes in the PDF; null until then, and then not sent. */
	notesInPdf: ReportNotesInPdf | null;
	/** The choice of a report being edited as it was read; a new report prints no notes. */
	readNotesInPdf?: ReportNotesInPdf;
}

export const newThenAndNowDraft = (): ThenAndNowDraft => ({
	thenEnd: null,
	thenLength: String(DEFAULT_LENGTH_DAYS),
	name: null,
	shownMetricKeys: null,
	sections: null,
	notesInPdf: null,
});

/** The report as it was read, with every field entered, so nothing follows a default that the server's today would move. */
export const thenAndNowDraftOf = (report: IReport): ThenAndNowDraft => ({
	thenEnd: report.thenAndNow.thenWindow.end,
	thenLength: String(report.thenAndNow.thenWindow.lengthDays),
	name: report.name,
	notesInPdf: null,
	readNotesInPdf: report.notesInPdf,
	...sectionsDraftOf(report),
});

// Now is as long as Then and ends today, so the day before it starts lies Then's length before today.
const dayBeforeNowStarts = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): string => {
	const today = parseLocalDate(templates.today);
	const lengthDays = lengthOf(draft.thenLength);
	if (today === null || lengthDays === null) return templates.today;
	const day = subDays(today, lengthDays);
	return isValid(day) ? formatLocalDate(day) : templates.today;
};

/** The day Then ends: the one entered, or until then the day before Now starts, so the windows sit back to back. */
export const thenEndOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): string => draft.thenEnd ?? dayBeforeNowStarts(draft, templates);

const wholeDaysOf = (text: string): number | null => {
	const days = Number(text);
	return text.trim() !== "" && Number.isInteger(days) ? days : null;
};

export const lengthOf = (text: string): number | null => {
	const days = wholeDaysOf(text);
	return days !== null && days > 0 ? days : null;
};

const refusalOnceWhole = (
	lengthText: string,
	windowOf: (lengthDays: number) => EnteredReportWindow,
	templates: IReportTemplates,
): ReportWindowRefusal | null => {
	const lengthDays = wholeDaysOf(lengthText);
	return lengthDays === null
		? null
		: reportWindowCheck(windowOf(lengthDays), templates);
};

/** Why the server would refuse the Then entered, or null while it has no whole number of days yet or would be accepted. */
export const thenRefusalOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): ReportWindowRefusal | null =>
	refusalOnceWhole(
		draft.thenLength,
		(lengthDays) => ({
			side: "then",
			end: thenEndOf(draft, templates),
			lengthDays,
		}),
		templates,
	);

/** A window by its first and last day, as yyyy-MM-dd, and its length. */
export interface ReportWindow {
	start: string;
	end: string;
	lengthDays: number;
}

const windowEndingOn = (
	endDay: Date,
	lengthDays: number,
): ReportWindow | null => {
	const startDay = subDays(endDay, lengthDays - 1);
	return isValid(startDay)
		? {
				start: formatLocalDate(startDay),
				end: formatLocalDate(endDay),
				lengthDays,
			}
		: null;
};

/**
 * Then as entered, and Now as long as Then ending on the server's today; null while Then's end or length is no
 * day or whole number of days, or a window would start before the calendar does.
 */
export const windowsOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): { thenWindow: ReportWindow; nowWindow: ReportWindow } | null => {
	const lengthDays = lengthOf(draft.thenLength);
	const thenEnd = parseLocalDate(thenEndOf(draft, templates));
	const today = parseLocalDate(templates.today);
	if (lengthDays === null || thenEnd === null || today === null) return null;

	const then = windowEndingOn(thenEnd, lengthDays);
	const now = windowEndingOn(today, lengthDays);
	return then === null || now === null
		? null
		: { thenWindow: then, nowWindow: now };
};

/** How Then sits beside Now: on the same days, sharing days up to Then's last one, or apart. */
export type WindowsRelation =
	| { kind: "apart" }
	| { kind: "sameDays" }
	| { kind: "overlapUntil"; until: string };

export const windowsRelationOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): WindowsRelation | null => {
	const windows = windowsOf(draft, templates);
	if (windows === null) return null;

	// yyyy-MM-dd days compare as text in the order of the days they name.
	const { thenWindow: then, nowWindow: now } = windows;
	if (then.end === now.end) return { kind: "sameDays" };
	return then.end >= now.start
		? { kind: "overlapUntil", until: then.end }
		: { kind: "apart" };
};

const SAME_DAYS =
	"Now and Then are the same days today. Now moves forward from tomorrow; the comparison becomes meaningful as days pass.";

/** What the Then step says about days both windows share; null while they share none or cannot be told. */
export const windowsRelationLineOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): string | null => {
	const relation = windowsRelationOf(draft, templates);
	if (relation === null || relation.kind === "apart") return null;
	if (relation.kind === "sameDays") return SAME_DAYS;
	const until = parseLocalDate(relation.until);
	return until === null
		? null
		: `Now overlaps Then until ${format(until, LONG_DAY)}`;
};

const daysFromTo = (startDay: Date, endDay: Date): string => {
	const startFormat =
		startDay.getFullYear() === endDay.getFullYear() ? "d MMM" : LONG_DAY;
	return `${format(startDay, startFormat)} – ${format(endDay, LONG_DAY)}`;
};

/** "5 Jul – 2 Oct 2026", or with both years when the days fall in different years; null when no date can name the first day. */
export const resolvedThenDays = (
	end: string,
	lengthDays: number | null,
): string | null => {
	const endDay = parseLocalDate(end);
	if (endDay === null || lengthDays === null) return null;

	const startDay = subDays(endDay, lengthDays - 1);
	if (!isValid(startDay)) return null;

	return daysFromTo(startDay, endDay);
};

/** A window's days as resolvedThenDays writes them, from its first and last day; null when either is not a day. */
export const windowDaysOf = (start: string, end: string): string | null => {
	const startDay = parseLocalDate(start);
	const endDay = parseLocalDate(end);
	return startDay === null || endDay === null
		? null
		: daysFromTo(startDay, endDay);
};

export const defaultNameOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): string => {
	const endDay = parseLocalDate(thenEndOf(draft, templates));
	const lengthDays = lengthOf(draft.thenLength);
	if (endDay === null || lengthDays === null) return "Then & Now";
	return `Then & Now — ${lengthDays} days to ${format(endDay, LONG_DAY)}`;
};

export const nameOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): string => draft.name ?? defaultNameOf(draft, templates);

/** The choice for the notes in the PDF as it stands: made by the user, read with the report, or none for a new one. */
export const notesInPdfOf = (draft: ThenAndNowDraft): ReportNotesInPdf =>
	draft.notesInPdf ?? draft.readNotesInPdf ?? "NONE";

/** The draft with the notes in the PDF or not; turning them on includes the names, also when they were off before. */
export const withNotesIncluded = (
	draft: ThenAndNowDraft,
	included: boolean,
): ThenAndNowDraft => ({
	...draft,
	notesInPdf: included ? "WITH_NAMES" : "NONE",
});

/** The draft with the names of the notes' authors printed or left out. */
export const withAuthorNames = (
	draft: ThenAndNowDraft,
	named: boolean,
): ThenAndNowDraft => ({
	...draft,
	notesInPdf: named ? "WITH_NAMES" : "WITHOUT_NAMES",
});

/** Nothing while nobody changed the choice, so the server keeps its own. */
const changedNotesOf = ({
	notesInPdf,
}: ThenAndNowDraft): { notesInPdf?: ReportNotesInPdf } =>
	notesInPdf === null ? {} : { notesInPdf };

/** The report as the server is asked to create it; only called once every step is complete. */
export const newReportOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): INewReport => ({
	templateKey: "then-and-now",
	name: nameOf(draft, templates),
	shownMetricKeys: shownMetricsOf(draft, templates),
	...changedSectionsOf(draft),
	...changedNotesOf(draft),
	thenAndNow: {
		thenEndDate: thenEndOf(draft, templates),
		thenLengthDays: lengthOf(draft.thenLength) ?? 0,
	},
});

/** The report as several owners get it: each owner's Now is as long as its Then, as for one owner. */
export const newReportForOwnersOf = newReportOf;

/**
 * What saving an edit changes: the name, the shown metrics, the sections and the notes in the PDF. Then stays as it was
 * frozen and Now is always as long as Then, so neither is sent. Only called once every step is complete.
 */
export const reportChangeOf = (
	draft: ThenAndNowDraft,
	templates: IReportTemplates,
): ReportChange => ({
	name: nameOf(draft, templates),
	shownMetricKeys: shownMetricsOf(draft, templates),
	...changedSectionsOf(draft),
	...changedNotesOf(draft),
});
