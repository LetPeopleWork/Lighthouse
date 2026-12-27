import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { IReport, IReportOwner } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import { reportNotesQueryKeyOf } from "../reportOwner";
import { retriesUnlessFinal } from "../reportReadFailures";
import { isAFreshAnswer, type PrintNotesRead } from "./printPageState";
import type { PrintReadPort } from "./printReadPort";

const NO_NOTES: readonly IReportNote[] = [];

interface NotesToPrint {
	readonly read: PrintNotesRead;
	/** The notes to draw, none when the report does not print them; undefined until the ones of now are in. */
	readonly notes: readonly IReportNote[] | undefined;
	readonly askAgainIfMissing: () => void;
}

/**
 * The notes of a report that prints them, asked for once the report itself is in. They share the cache entry of the
 * notes on screen, which may be older than the PDF, so an answer from before the page opened is never handed on.
 */
export const useNotesToPrint = (
	owner: IReportOwner,
	reportId: number,
	report: IReport | undefined,
	reads: PrintReadPort,
	mountedAt: number,
): NotesToPrint => {
	const usualRetry = useQueryClient().getDefaultOptions().queries?.retry;
	const wanted = report !== undefined && report.notesInPdf !== "NONE";
	const answer = useQuery({
		queryKey: reportNotesQueryKeyOf(owner, reportId),
		queryFn: () => reads.getNotes(owner, reportId),
		enabled: wanted,
		staleTime: 0,
		retry: retriesUnlessFinal(usualRetry),
	});

	const fetchedAt = answer.data === undefined ? null : answer.dataUpdatedAt;
	const ofNow = isAFreshAnswer(fetchedAt, mountedAt) ? answer.data : undefined;

	return {
		read: {
			wanted,
			fetchedAt,
			error: answer.error,
			fetching: answer.isFetching,
		},
		notes: wanted ? ofNow : NO_NOTES,
		askAgainIfMissing: () => {
			if (wanted && (answer.isError || ofNow === undefined)) {
				answer.refetch().catch(() => undefined);
			}
		},
	};
};
