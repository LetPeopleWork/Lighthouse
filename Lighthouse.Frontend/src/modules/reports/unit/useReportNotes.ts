import { type UseQueryResult, useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IReportOwner } from "../models/Report";
import type { IReportNote } from "../models/ReportNote";
import { reportNotesQueryKeyOf } from "./reportOwner";
import { useRetryUnlessFinal } from "./useRetryUnlessFinal";

export const useReportNotes = (
	owner: IReportOwner,
	reportId: number,
): UseQueryResult<IReportNote[]> => {
	const { reportsApi } = useContext(ApiServiceContext);
	return useQuery({
		queryKey: reportNotesQueryKeyOf(owner, reportId),
		queryFn: () => reportsApi.getNotes(owner, reportId),
		retry: useRetryUnlessFinal(),
	});
};
