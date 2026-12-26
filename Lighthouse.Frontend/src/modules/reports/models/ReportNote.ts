/** A note on a report. The days are the instance's calendar days as yyyy-MM-dd. */
export interface IReportNote {
	id: number;
	text: string;
	createdOn: string;
	lastEditedOn?: string | null;
	authorDisplayName?: string | null;
	canModify?: boolean;
}
