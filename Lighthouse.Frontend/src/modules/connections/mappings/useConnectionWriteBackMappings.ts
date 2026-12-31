import {
	useIsMutating,
	useMutation,
	useQuery,
	useQueryClient,
} from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import type { ISaveWriteBackMappings } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import type { WriteBackAppliesTo } from "../../../models/WorkTracking/WriteBackMappingDefinition";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";

const keyOf = (connectionId: number) =>
	["writeBackMappings", connectionId] as const;

/** For whoever else saves the connection: the version a write-back save names has moved. */
export const useReadWriteBackAgain = (connectionId: number): (() => void) => {
	const queryClient = useQueryClient();
	return useCallback(() => {
		queryClient
			.invalidateQueries({ queryKey: keyOf(connectionId) })
			.catch(() => undefined);
	}, [queryClient, connectionId]);
};

/**
 * A connection's write-back mappings with the version a save has to name, shared by the levels that write back:
 * they share one version, so one of them saving holds the others.
 */
export const useConnectionWriteBackMappings = (connectionId: number) => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const query = useQuery({
		queryKey: keyOf(connectionId),
		queryFn: () => connectionsApi.getWriteBackMappings(connectionId),
		refetchOnWindowFocus: false,
		// An open dialog must not get another list under it without the admin asking.
		refetchOnReconnect: false,
	});
	const save = useMutation({
		mutationKey: keyOf(connectionId),
		// The connection travels with the change, so an answer lands where it was asked from.
		mutationFn: (change: {
			of: number;
			appliesTo: WriteBackAppliesTo;
			save: ISaveWriteBackMappings;
		}) =>
			connectionsApi.saveWriteBackMappings(
				change.of,
				change.appliesTo,
				change.save,
			),
		onSuccess: async (stored, { of }) => {
			// A read still on its way holds the list from before this save.
			await queryClient.cancelQueries({ queryKey: keyOf(of) });
			queryClient.setQueryData(keyOf(of), stored);
		},
	});
	const { mutateAsync } = save;

	return {
		...query,
		readAgain: useReadWriteBackAgain(connectionId),
		save: (change: {
			appliesTo: WriteBackAppliesTo;
			save: ISaveWriteBackMappings;
		}) => mutateAsync({ of: connectionId, ...change }),
		isSaving: useIsMutating({ mutationKey: keyOf(connectionId) }) > 0,
	};
};
