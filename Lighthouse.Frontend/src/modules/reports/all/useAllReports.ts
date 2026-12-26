import { useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { ALL_REPORTS_QUERY_KEY } from "../unit/reportOwner";

export const useAllReports = () => {
	const { reportsApi } = useContext(ApiServiceContext);
	return useQuery({
		queryKey: ALL_REPORTS_QUERY_KEY,
		queryFn: () => reportsApi.getAllReports(),
		// Other users change them unseen, so every visit reads them again.
		staleTime: 0,
	});
};
