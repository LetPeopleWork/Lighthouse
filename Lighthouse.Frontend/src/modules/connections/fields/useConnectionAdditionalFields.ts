import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";

const keyOf = (connectionId: number) =>
	["connectionAdditionalFields", connectionId] as const;

/** A connection's Additional Fields as they are stored now, with the version a save has to name. */
export const useConnectionAdditionalFields = (connectionId: number) => {
	const { workTrackingSystemService } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const query = useQuery({
		queryKey: keyOf(connectionId),
		queryFn: () => workTrackingSystemService.getAdditionalFields(connectionId),
		refetchOnWindowFocus: false,
		// An open dialog must not get another list under it without the admin asking.
		refetchOnReconnect: false,
	});
	const readAgain = useCallback(() => {
		queryClient
			.invalidateQueries({ queryKey: keyOf(connectionId) })
			.catch(() => undefined);
	}, [queryClient, connectionId]);

	return { ...query, readAgain };
};
