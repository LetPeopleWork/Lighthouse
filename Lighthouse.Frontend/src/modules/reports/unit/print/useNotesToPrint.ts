import { useQuery } from "@tanstack/react-query";
import type { IReportOwner, OpenedReport } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import { printedNotesQueryKeyOf } from "../reportOwner";
import { useRetryUnlessFinal } from "../useRetryUnlessFinal";
import { askAgainIfMissing, fetchedAtOf, freshAnswerOf } from "./printedRead";
import type { PrintNotesRead } from "./printPageInputs";
import type { PrintReadPort } from "./printReadPort";

const NO_NOTES: readonly IReportNote[] = [];

interface NotesToPrint {
	/** Where the read stands, for the page to decide whether it can print. */
	readonly read: PrintNotesRead;
	/** The notes to draw, none when the report does not print them; undefined until fresh ones are in. */
	readonly notes: readonly IReportNote[] | undefined;
	readonly askAgainIfMissing: () => void;
}

/**
 * The notes of a report that prints them, asked for once the report itself is in, and apart from the notes on screen.
 * What an earlier PDF read may still be in hand, so they are read again for each and an older answer is never printed.
 */
export const useNotesToPrint = (
	owner: IReportOwner,
	reportId: number,
	report: Pick<OpenedReport, "notesInPdf"> | undefined,
	reads: PrintReadPort,
	mountedAt: number,
): NotesToPrint => {
	const reportPrintsThem = report !== undefined && report.notesInPdf !== "NONE";
	const notes = useQuery({
		queryKey: printedNotesQueryKeyOf(owner, reportId),
		queryFn: () => reads.getNotes(owner, reportId),
		enabled: reportPrintsThem,
		staleTime: 0,
		retry: useRetryUnlessFinal(),
	});

	return {
		read: {
			wanted: reportPrintsThem,
			fetchedAt: fetchedAtOf(notes),
			error: notes.error,
			fetching: notes.isFetching,
		},
		notes: reportPrintsThem ? freshAnswerOf(notes, mountedAt) : NO_NOTES,
		askAgainIfMissing: () => {
			if (reportPrintsThem) askAgainIfMissing(notes, mountedAt);
		},
	};
};
