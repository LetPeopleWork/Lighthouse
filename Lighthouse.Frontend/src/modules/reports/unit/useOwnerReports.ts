import { useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IReportOwner } from "../models/Report";
import { reportsQueryKeyOf } from "./reportOwner";

export const useOwnerReports = (owner: IReportOwner) => {
	const { reportService } = useContext(ApiServiceContext);
	return useQuery({
		queryKey: reportsQueryKeyOf(owner),
		queryFn: () => reportService.getReports(owner),
		// Other users and other tabs change them unseen, and deleting an owner must count what is there now.
		staleTime: 0,
	});
};
