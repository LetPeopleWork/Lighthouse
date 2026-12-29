import type { IReportListItem } from "../models/Report";

/** What somebody who may change the reports can do from a row. */
export interface ReportListEditorActions {
	onEdit: (report: IReportListItem) => void;
	onDelete: (report: IReportListItem) => void;
	/** The report being read before its edit opens, whose Edit waits meanwhile. */
	readingId: number | undefined;
}

/** What every reader can do from a row, and, for somebody who may change the reports, what else. */
export interface ReportListActions {
	onExportPdf: (report: IReportListItem) => void;
	/** The report whose PDF is being prepared, whose icon waits while every other PDF icon is held back. */
	preparingId: number | undefined;
	/** Holds back every PDF icon while some other PDF on the page is prepared, such as one of several reports. */
	exportHeldBack?: boolean;
	editor?: ReportListEditorActions;
	/** Narrows the editor's icons to the rows it may change, when the rows have different owners. */
	mayEditRow?: (report: IReportListItem) => boolean;
}
