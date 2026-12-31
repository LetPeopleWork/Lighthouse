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
	const { workTrackingSystemService } = useContext(ApiServiceContext);
	const queryClient = useQueryClient();
	const query = useQuery({
		queryKey: keyOf(connectionId),
		queryFn: () => workTrackingSystemService.getWriteBackMappings(connectionId),
		refetchOnWindowFocus: false,
		// An open dialog must not get another list under it without the admin asking.
		refetchOnReconnect: false,
	});
	const save = useMutation({
		mutationKey: keyOf(connectionId),
		mutationFn: (change: {
			appliesTo: WriteBackAppliesTo;
			save: ISaveWriteBackMappings;
		}) =>
			workTrackingSystemService.saveWriteBackMappings(
				connectionId,
				change.appliesTo,
				change.save,
			),
		onSuccess: (stored) =>
			queryClient.setQueryData(keyOf(connectionId), stored),
	});

	return {
		...query,
		readAgain: useReadWriteBackAgain(connectionId),
		save: save.mutateAsync,
		isSaving: useIsMutating({ mutationKey: keyOf(connectionId) }) > 0,
	};
};
