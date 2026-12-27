import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { unitAddress } from "../../../models/Units/unitAddress";
import type {
	IReportListItem,
	IReportOwner,
	ReportOwnerRole,
} from "../models/Report";

/** The owner a listed report, or a bulk run's answer about one, is on. */
export const ownerOfReport = (
	report: Pick<IReportListItem, "ownerLevel" | "ownerId">,
): IReportOwner => ({
	level: report.ownerLevel,
	id: report.ownerId,
});

export const roleOfOwner = (owner: IReportOwner): ReportOwnerRole =>
	owner.level === TEAM_LEVEL ? "leaf" : "upper";

/** Where an owner's own pages live; its Reports tab and its settings sit beneath it. */
export const ownerPathOf = (owner: IReportOwner): string =>
	unitAddress(owner.level, owner.id);

export const reportsPathOf = (owner: IReportOwner): string =>
	`${ownerPathOf(owner)}/reports`;

export const reportPathOf = (owner: IReportOwner, reportId: number): string =>
	`${reportsPathOf(owner)}/${reportId}`;

/** Every report list, each owner's and the page listing them all, so a change to many reports refreshes them at once. */
export const EVERY_REPORT_LIST_QUERY_KEY = ["reports"] as const;

/** The one cache entry for an owner's report list, so every reader and every change agree on it. */
export const reportsQueryKeyOf = (owner: IReportOwner) =>
	[...EVERY_REPORT_LIST_QUERY_KEY, owner.level, owner.id] as const;

/** The one cache entry for the page listing every owner's reports, which any change to a report must refresh. */
export const ALL_REPORTS_QUERY_KEY = [
	...EVERY_REPORT_LIST_QUERY_KEY,
	"all",
] as const;

/** Every cache entry holding one of an owner's reports, so all of them can be dropped at once. */
export const ownerReportQueryKeysOf = (owner: IReportOwner) =>
	["report", owner.level, owner.id] as const;

/** The one cache entry for a single report, so its page and its deletion agree on it. */
export const reportQueryKeyOf = (owner: IReportOwner, reportId: number) =>
	[...ownerReportQueryKeysOf(owner), reportId] as const;

/** The one cache entry for a report's notes, below its report's entry, so it is dropped with it. */
export const reportNotesQueryKeyOf = (owner: IReportOwner, reportId: number) =>
	[...reportQueryKeyOf(owner, reportId), "notes"] as const;

/**
 * The entry the PDF reads a report's notes into, apart from the one on screen: a note added there marks the list on
 * screen as new, which must not pass for what the PDF read, and a PDF's failed read must not hide the notes on screen.
 */
export const printedNotesQueryKeyOf = (owner: IReportOwner, reportId: number) =>
	["reportPrintNotes", owner.level, owner.id, reportId] as const;
