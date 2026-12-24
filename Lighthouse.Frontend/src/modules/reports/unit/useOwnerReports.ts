import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IReportOwner } from "../models/Report";
import { reportsQueryKeyOf } from "./reportOwner";
import { retriesUnlessFinal } from "./reportReadFailures";

export const useOwnerReports = (owner: IReportOwner) => {
	const { reportsApi } = useContext(ApiServiceContext);
	const usualRetry = useQueryClient().getDefaultOptions().queries?.retry;
	return useQuery({
		queryKey: reportsQueryKeyOf(owner),
		queryFn: () => reportsApi.getReports(owner),
		retry: retriesUnlessFinal(usualRetry),
		// Other users and other tabs change them unseen, and deleting an owner must count what is there now.
		staleTime: 0,
	});
};
