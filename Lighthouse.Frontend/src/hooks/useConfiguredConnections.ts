import {
	type UseQueryResult,
	useQuery,
	useQueryClient,
} from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import type { IWorkTrackingSystemConnection } from "../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../services/Api/ApiError";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";

const CONFIGURED_CONNECTIONS_KEY = ["configuredConnections"] as const;

/** Under this key the connections module remembers its own list. */
export const CONNECTIONS_QUERY_KEY = ["connections"] as const;

// The screens read the same connections over two addresses, so a change makes both remembered lists old.
const EVERY_REMEMBERED_LIST = [
	CONFIGURED_CONNECTIONS_KEY,
	CONNECTIONS_QUERY_KEY,
];

/** A list of connections, as far as it can truthfully be told. */
export type ConnectionListState<TConnection> =
	| { status: "loading" }
	| { status: "refused" }
	| { status: "failed" }
	| { status: "ready"; connections: TConnection[] };

export type ConfiguredConnectionsState =
	ConnectionListState<IWorkTrackingSystemConnection>;

export const CONNECTIONS_REFUSED_MESSAGE =
	"You don't have access to the connections list. Ask a Lighthouse administrator to check your roles.";

const isRefusal = (error: unknown): boolean =>
	error instanceof ApiError && error.code === 403;

export const listStateOf = <TConnection>(
	list: UseQueryResult<TConnection[]>,
): ConnectionListState<TConnection> => {
	if (list.isError) {
		return { status: isRefusal(list.error) ? "refused" : "failed" };
	}
	if (list.data === undefined) {
		return { status: "loading" };
	}
	return { status: "ready", connections: list.data };
};

/**
 * Drops the remembered lists after a connection was added, changed or removed, so the next reader asks the
 * server again instead of showing the list from before as if it were current. A list on screen asks again at once,
 * showing its spinner meanwhile.
 */
export const useForgetConfiguredConnections = (): (() => void) => {
	const queryClient = useQueryClient();
	return useCallback(() => {
		for (const queryKey of EVERY_REMEMBERED_LIST) {
			queryClient.resetQueries({ queryKey }).catch(() => undefined);
		}
	}, [queryClient]);
};

/** Reads the list again while what is on screen stays, for a change that leaves the list's shape as it was. */
export const useRefreshConfiguredConnections = (): (() => void) => {
	const queryClient = useQueryClient();
	return useCallback(() => {
		for (const queryKey of EVERY_REMEMBERED_LIST) {
			queryClient.invalidateQueries({ queryKey }).catch(() => undefined);
		}
	}, [queryClient]);
};

export const useConfiguredConnections = (): ConfiguredConnectionsState => {
	const { workTrackingSystemService } = useContext(ApiServiceContext);
	return listStateOf(
		useQuery({
			queryKey: CONFIGURED_CONNECTIONS_KEY,
			queryFn: () =>
				workTrackingSystemService.getConfiguredWorkTrackingSystems(),
			refetchOnWindowFocus: false,
		}),
	);
};
