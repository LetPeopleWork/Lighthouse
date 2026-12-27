import { useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IReportOwner } from "../models/Report";
import { reportsQueryKeyOf } from "./reportOwner";
import { useRetryUnlessFinal } from "./useRetryUnlessFinal";

export const useOwnerReports = (owner: IReportOwner) => {
	const { reportsApi } = useContext(ApiServiceContext);
	return useQuery({
		queryKey: reportsQueryKeyOf(owner),
		queryFn: () => reportsApi.getReports(owner),
		retry: useRetryUnlessFinal(),
		// Other users and other tabs change them unseen, and deleting an owner must count what is there now.
		staleTime: 0,
	});
};
