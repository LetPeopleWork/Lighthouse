import type { IReportNote } from "../models/ReportNote";

/** The line under a note's text: the day it was written, then who wrote it when somebody signed it and the name is wanted. */
export const bylineOf = (note: IReportNote, withName = true): string => {
	const written =
		withName && note.authorDisplayName
			? `${note.createdOn} · ${note.authorDisplayName}`
			: note.createdOn;
	return note.lastEditedOn
		? `${written} · edited ${note.lastEditedOn}`
		: written;
};
