import { type UseQueryOptions, useQuery } from "@tanstack/react-query";
import type { IReportOwner, OpenedReport } from "../models/Report";
import { reportQueryKeyOf } from "./reportOwner";
import { useRetryUnlessFinal } from "./useRetryUnlessFinal";

/**
 * Reads a report under the one key the report view and the printed report share, so the fresh read a PDF is made from
 * also brings the view the reader is looking at up to date.
 */
export const useReportRead = <TReport extends OpenedReport>(
	owner: IReportOwner,
	reportId: number,
	read: () => Promise<TReport>,
	options: Pick<UseQueryOptions<TReport>, "refetchOnMount"> = {},
) =>
	useQuery({
		...options,
		queryKey: reportQueryKeyOf(owner, reportId),
		queryFn: read,
		retry: useRetryUnlessFinal(),
	});
