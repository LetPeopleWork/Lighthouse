import { useQuery } from "@tanstack/react-query";
import { useContext } from "react";
import type { TrackersState } from "../../../models/WorkTracking/TrackerTemplate";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";

export const useTrackers = (): TrackersState => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const { data, isError, isFetching, refetch } = useQuery({
		queryKey: ["trackers"],
		queryFn: () => connectionsApi.getTrackers(),
		refetchOnWindowFocus: false,
	});
	if (data !== undefined) {
		return { status: "ready", trackers: data };
	}
	return isError && !isFetching
		? {
				status: "failed",
				askAgain: () => {
					refetch().catch(() => undefined);
				},
			}
		: { status: "loading" };
};
