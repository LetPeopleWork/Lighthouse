import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import type { ISaveAdditionalFields } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";

const keyOf = (connectionId: number) =>
	["connectionAdditionalFields", connectionId] as const;

/** A connection's Additional Fields as they are stored now, with the version a save has to name. */
export const useConnectionAdditionalFields = (connectionId: number) => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const query = useQuery({
		queryKey: keyOf(connectionId),
		queryFn: () => connectionsApi.getAdditionalFields(connectionId),
		refetchOnWindowFocus: false,
		// An open dialog must not get another list under it without the admin asking.
		refetchOnReconnect: false,
	});
	const readAgain = useCallback(() => {
		queryClient
			.invalidateQueries({ queryKey: keyOf(connectionId) })
			.catch(() => undefined);
	}, [queryClient, connectionId]);

	const save = useMutation({
		// The connection travels with the change, so an answer lands where it was asked from.
		mutationFn: (asked: { of: number; change: ISaveAdditionalFields }) =>
			connectionsApi.saveAdditionalFields(asked.of, asked.change),
		onSuccess: async (stored, { of }) => {
			// A read still on its way holds the list from before this save.
			await queryClient.cancelQueries({ queryKey: keyOf(of) });
			queryClient.setQueryData(keyOf(of), stored);
		},
	});
	const { mutateAsync } = save;

	return {
		...query,
		readAgain,
		save: (change: ISaveAdditionalFields) =>
			mutateAsync({ of: connectionId, change }),
	};
};
